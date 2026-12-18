# Publish ordinary ZIPs with disjoint paths. The complete local builds stay intact.
param([switch]$WindowsOnly)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.IO.Compression.FileSystem
$root=(Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
. "$PSScriptRoot/../WindowsProduct.ps1"
$out=Join-Path $root "Distribution/$($gameInfo.version)"
$stage=Join-Path $root ('Builds/Verification/V05C/Dist-'+[guid]::NewGuid().ToString('N'))
[IO.Directory]::CreateDirectory($stage) | Out-Null
[IO.Directory]::CreateDirectory($out) | Out-Null
$prefix=$gameArchive
function Split-PlayerArchive([string]$build) {
    $src=[IO.Compression.ZipFile]::OpenRead((Join-Path $root "Builds/$prefix-$build.zip"))
    $expected=@{}
    try {
        foreach($part in 'Engine','Data'){
            $path=Join-Path $stage "$prefix-$build-$part.zip"
            $z=[IO.Compression.ZipFile]::Open($path,'Create')
            try {
                foreach($entry in $src.Entries){
                    $name=$entry.FullName
                    # The entire _Data folder can exceed the limit on its own. Group the
                    # packed resources together, keeping all original paths in both ZIPs.
                    $dataFile=if($build -eq 'Windows'){$name.StartsWith("$gameData/resources.")}else{$name.StartsWith("$gameData/")}
                    if($name -match '\.pdb$' -or ($dataFile -ne ($part -eq 'Data'))){continue}
                    $stream=$entry.Open()
                    try {
                        $target=$z.CreateEntry($name).Open()
                        try {$stream.CopyTo($target)} finally {$target.Dispose()}
                    } finally {$stream.Dispose()}
                    $stream=$entry.Open()
                    try {$expected.Add($name,(Get-FileHash -InputStream $stream).Hash)} finally {$stream.Dispose()}
                }
            } finally {$z.Dispose()}
        }
    } finally {$src.Dispose()}
    $count=$expected.Count
    foreach($zip in Get-ChildItem -LiteralPath $stage -Filter "$prefix-$build-*.zip"){
        $z=[IO.Compression.ZipFile]::OpenRead($zip.FullName)
        try {
            foreach($entry in $z.Entries){
                $stream=$entry.Open()
                try {
                    if((Get-FileHash -InputStream $stream).Hash -ne $expected[$entry.FullName]){throw "Bad entry $($entry.FullName)"}
                    $expected.Remove($entry.FullName)
                } finally {$stream.Dispose()}
            }
        } finally {$z.Dispose()}
    }
    if($expected.Count -or !$count){throw "Missing $build files"}
    Write-Output "PASS $count non-PDB $build files in two archives"
}

$windows=Get-Item -LiteralPath (Join-Path $root "Builds/$prefix-Windows.zip")
$required=1
if($windows.Length -ge 100MB){
    Split-PlayerArchive Windows
    $required=2
}else{
    Copy-Item -LiteralPath $windows.FullName -Destination $stage
}
if(!$WindowsOnly){
    Split-PlayerArchive Development
    $required+=2
}
$files=@(Get-ChildItem -LiteralPath $stage -Filter '*.zip' | Sort-Object Name)
if($files.Count -ne $required -or ($files | Where-Object Length -ge 100MB)){throw 'Distribution archive size or count'}
$files | ForEach-Object {
    "$((Get-FileHash -LiteralPath $_.FullName).Hash.ToLowerInvariant())  $($_.Name)"
} | Set-Content -LiteralPath (Join-Path $stage 'SHA256SUMS.txt') -Encoding ascii
Get-ChildItem -LiteralPath $stage -File | Copy-Item -Destination $out
Get-Content -LiteralPath (Join-Path $out 'SHA256SUMS.txt')
