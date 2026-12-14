# Run after Gatekeeper > Build Windows. Publish only a verified, non-development player.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem
$project = Split-Path -Parent $PSScriptRoot
$builds = Join-Path $project 'Builds'
$folder = Get-Item -LiteralPath (Join-Path $builds 'Windows')
$data = Join-Path $folder.FullName 'Gatekeeper_Data'
$exe = Get-Item -LiteralPath (Join-Path $folder.FullName 'Gatekeeper.exe')
$assembly = Join-Path $data 'Managed/Assembly-CSharp.dll'
$code = [Text.Encoding]::ASCII.GetString([IO.File]::ReadAllBytes($assembly))
if (!$code.Contains('GatekeeperGame') -or !$code.Contains('NarrativeManager')) {throw 'Missing runtime entry points'}
foreach ($name in 'GameAcceptance','BuildWorkshop','TickWorkshop','DebugJump','DebugSet','SkipCue','JumpForPreview','StoryEditorWindow') {
    if ($code.Contains($name)) { throw "Development entry point detected in release assembly: $name" }
}
if (Select-String -LiteralPath (Join-Path $data 'RuntimeInitializeOnLoads.json') -Pattern 'GameAcceptance|Gatekeeper.Tests' -Quiet) {
    throw 'Test runner present in release'
}
Write-Output 'PASS Game entry present, editor, acceptance and workshop methods excluded.'
foreach ($name in 'story.json','formal.json','ui.json','FONT-LICENSE.txt') {
    $src = Join-Path $project "Assets/StreamingAssets/$name"
    $copy = Join-Path $data "StreamingAssets/$name"
    if ((Get-FileHash -LiteralPath $src).Hash -ne (Get-FileHash -LiteralPath $copy).Hash) {throw "Rebuild required for $name"}
    Write-Output "PASS Matched $name"
}

if (Test-Path -Path 'C:/Program Files (x86)/Windows Kits/10/bin/*/x64/rc.exe') {
    & (Join-Path $PSScriptRoot 'SetWindowsVersion.ps1') -Build Windows
}
$files = @(Get-ChildItem -LiteralPath $folder.FullName -Recurse -File |
    Where-Object {$_.FullName -notmatch '_BackUpThisFolder_ButDontShipItWithYourGame|_BurstDebugInformation_DoNotShip'})
$final = Join-Path $builds 'Gatekeeper-Windows.zip'
$pending = Join-Path $builds ("Gatekeeper-" + [guid]::NewGuid().ToString('N') + '.pending.zip')
$zip = [IO.Compression.ZipFile]::Open($pending,[IO.Compression.ZipArchiveMode]::Create)
try {
    foreach ($file in $files) {
        $entryName = $file.FullName.Substring($folder.FullName.Length+1).Replace('\','/')
        [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip,$file.FullName,$entryName,[IO.Compression.CompressionLevel]::Fastest) | Out-Null
    }
} finally { $zip.Dispose() }
$zip = [IO.Compression.ZipFile]::OpenRead($pending)
try {
    if (!$zip.GetEntry('Gatekeeper.exe') -or $zip.Entries.Count -ne $files.Count) {throw 'Archive incomplete'}
    foreach ($entry in $zip.Entries) {
        $stream = $entry.Open()
        try { $digest = (Get-FileHash -InputStream $stream -Algorithm SHA256).Hash }
        finally { $stream.Dispose() }
        if ($digest -ne (Get-FileHash -LiteralPath (Join-Path $folder.FullName $entry.FullName)).Hash) {
            throw "Checksum mismatch in archive: $($entry.FullName)"
        }
    }
} finally { $zip.Dispose() }
if ([IO.File]::Exists($final)) {
    $archive = Join-Path $builds 'Archive'
    [IO.Directory]::CreateDirectory($archive) | Out-Null
    $oldFile = Join-Path $archive ("Windows-" + (Get-Date -Format 'yyyyMMdd-HHmmss-fff') + '.zip')
    [IO.File]::Replace($pending,$final,$oldFile)
} else { [IO.File]::Move($pending,$final) }
Write-Output "PASS Verified SHA256 of all $($files.Count) files in the Windows ZIP."
foreach ($path in $exe.FullName,$assembly,$final) {
    $hash = Get-FileHash -LiteralPath $path -Algorithm SHA256
    Write-Output "$($hash.Hash)  $($hash.Path)"
}
