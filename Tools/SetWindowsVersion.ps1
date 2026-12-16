# Give this project's unsigned Unity launcher its own Explorer details while keeping Gatekeeper as the save identity.
param([ValidateSet('Windows','Development')][string]$Build = 'Windows')
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$dir = Join-Path $root "Builds/$Build"
$exe = Join-Path $dir 'Gatekeeper.exe'
$ui = Get-Content -LiteralPath (Join-Path $dir 'Gatekeeper_Data/StreamingAssets/ui.json') -Raw -Encoding UTF8 | ConvertFrom-Json
$title = $ui.title + [char]0xff1a + $ui.subtitle
$version = ($ui.version -split '\s+')[0]
$english = $ui.english
if ($version -notmatch '^V(\d+)\.(\d+)(?:\.(\d+))?(-[A-Z])?$') { throw 'Invalid UI version' }
$numeric = "$($Matches[1]),$($Matches[2]),$([int]$Matches[3]),0"
if ($version -eq 'V0.5-C') { $numeric = '0,5,2,0' }
if (($title+$english) -match '["\\\r\n]') { throw 'Invalid title in ui.json' }
$info = [Diagnostics.FileVersionInfo]::GetVersionInfo($exe)
if ($info.ProductName -eq $title -and $info.FileDescription -eq $english -and $info.ProductVersion -eq $version) { return }
$rc = Get-ChildItem -Path 'C:/Program Files (x86)/Windows Kits/10/bin/*/x64/rc.exe' | Sort-Object FullName -Descending | Select-Object -First 1
if (!$rc) { throw 'Windows SDK resource compiler (rc.exe) not found' }
$work = Join-Path $root "Library/WindowsVersion/$Build"
[IO.Directory]::CreateDirectory($work) | Out-Null
$copy = Join-Path $work 'Gatekeeper.exe'
$source = Join-Path $work 'version.rc'
$res = Join-Path $work 'version.res'
@"
LANGUAGE 9, 1
1 VERSIONINFO
FILEVERSION $numeric
PRODUCTVERSION $numeric
FILEOS 0x40004
FILETYPE 1
BEGIN
  BLOCK "StringFileInfo"
  BEGIN
    BLOCK "040904B0"
    BEGIN
      VALUE "CompanyName", "FracturedRealm"
      VALUE "FileDescription", "$english"
      VALUE "FileVersion", "$($numeric.Replace(',','.'))"
      VALUE "InternalName", "Gatekeeper"
      VALUE "OriginalFilename", "Gatekeeper.exe"
      VALUE "ProductName", "$title"
      VALUE "ProductVersion", "$version"
    END
  END
  BLOCK "VarFileInfo"
  BEGIN
    VALUE "Translation", 0x0409, 1200
  END
END
"@ | Set-Content -LiteralPath $source -Encoding Unicode
& $rc.FullName /nologo /fo $res $source
if ($LASTEXITCODE -ne 0) { throw 'Failed to compile VERSIONINFO' }

# A .res begins with a 32-byte null record. Require exactly one RT_VERSION (#16) with ID 1.
$data = [IO.File]::ReadAllBytes($res)
$size = [BitConverter]::ToInt32($data,32)
$offset = 32 + [BitConverter]::ToInt32($data,36)
if ([BitConverter]::ToUInt16($data,42) -ne 16 -or [BitConverter]::ToUInt16($data,46) -ne 1 -or
    $size -lt 40 -or $offset+$size -gt $data.Length -or $data.Length-$offset-$size -gt 3) { throw 'Invalid version resource' }
if (-not ('GatekeeperVersion' -as [type])) {
    Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
public static class GatekeeperVersion {
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode)] public static extern IntPtr BeginUpdateResource(string file,bool deleteExisting);
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode)] public static extern bool UpdateResource(IntPtr update,IntPtr type,IntPtr id,ushort lang,byte[] data,int size);
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode)] public static extern bool EndUpdateResource(IntPtr update,bool discard);
}
'@
}
Copy-Item -LiteralPath $exe -Destination $copy -Force
$handle = [GatekeeperVersion]::BeginUpdateResource($copy,$false)
if ($handle -eq [IntPtr]::Zero) { throw 'Cannot open staged launcher' }
$ok = $false
try {
    $ok = [GatekeeperVersion]::UpdateResource($handle,[IntPtr]16,[IntPtr]1,0x0409,[byte[]]$data[$offset..($offset+$size-1)],$size)
} finally {
    if (![GatekeeperVersion]::EndUpdateResource($handle,!$ok) -or !$ok) { throw 'VERSIONINFO update failed' }
}
$readback = [Diagnostics.FileVersionInfo]::GetVersionInfo($copy)
if ($readback.ProductName -ne $title -or $readback.FileDescription -ne $english -or $readback.ProductVersion -ne $version) { throw 'Launcher version mismatch' }
[IO.File]::Replace($copy,$exe,(Join-Path $work 'UnityLauncher.exe'))
Write-Output "PASS $Build/Gatekeeper.exe  $title  $version  $english"
