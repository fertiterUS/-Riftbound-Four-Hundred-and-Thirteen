param(
    [ValidateSet("merit","testimony","copy","formal","sample","save","load","display")][string]$Route,
    [int]$Width=1280,[int]$Height=720,[guid]$Session=[guid]::NewGuid(),[switch]$NativeTiming,
    [switch]$PreviewOnly,[switch]$ScreenCapture
)
$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
. "$PSScriptRoot/../WindowsProduct.ps1"
$exe=Join-Path $root "Builds/Checks/$gameExe"
$folder=Join-Path $root 'Builds/Verification/V041'
$log=Join-Path $folder "$Route-$Width-$Height.log"
$flags="-v04-test $Session -$Route"
if ($NativeTiming) { $flags+=" -native-timing" }
if ($PreviewOnly) { $flags+=" -art-only" }
if (!$ScreenCapture) { $flags+=" -offscreen-shots" }
if ($Route -in @("sample","formal","save","load","display")) {
    $flags="-gatekeeper-test $Session -offscreen-shots"
    if ($Route -ne "sample") { $flags+=" -test-$Route" }
}
$player=Start-Process -FilePath $exe -WorkingDirectory (Split-Path -Parent $exe) -PassThru -WindowStyle Hidden -ArgumentList "-screen-fullscreen 0 -screen-width $Width -screen-height $Height -force-d3d11 $flags -logFile `"$log`"" -Wait
$results=Select-String -LiteralPath $log -Pattern '\[QA\]|Exception:|Failed:|Overflow |Error: ' | Select-Object -Last 8
$results | ForEach-Object {$_.Line.Substring(0,[Math]::Min(300,$_.Line.Length))}
if($player.ExitCode -ne 0 -or -not (Select-String -LiteralPath $log -Pattern '\[QA\] PASS' -Quiet)){throw "Test failed $Route $Session"}
Write-Output "$Route $Session PASS"
