# Run either a 30 fps player recording or a full accelerated campaign on a disposable shelf.
param([switch]$Journey,[switch]$CoverReturn,[ValidateSet(1280,1920)][int]$Width=1280)
$ErrorActionPreference='Stop'
$project=(Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '../..')).Path
. "$PSScriptRoot/../WindowsProduct.ps1"
$player=Join-Path $project "Builds/Checks/$gameExe"
$mode=if($Journey){'Journey'}else{'Preview'}
$series=if($CoverReturn){'Return'}else{'Motion'}
$folder=Join-Path $project "Builds/Verification/$series/$mode"
if(Test-Path -LiteralPath $folder){
    Rename-Item -LiteralPath $folder -NewName "$mode-$(Get-Date -Format yyyyMMdd-HHmmss-fff)"
}
[IO.Directory]::CreateDirectory($folder) | Out-Null
$log=Join-Path $folder 'Windows.log'
$id=[guid]::NewGuid().ToString('N')
$height=$Width*9/16
$flags="-force-d3d11 -screen-fullscreen 0 -screen-width $Width -screen-height $height -v04-test $id -merit -offscreen-shots"
if($Journey){$flags+=' -motion-route -ui-review'}else{$flags+=' -motion -native-timing'}
if($CoverReturn){$flags+=' -cover-return'}
$proc=Start-Process -FilePath $player -WorkingDirectory (Split-Path -Parent $player) -ArgumentList "$flags -logFile `"$log`"" -WindowStyle Hidden -PassThru
$proc.WaitForExit()
$report=Join-Path $folder 'merit.txt'
if(Test-Path -LiteralPath $report){
    Get-Content -Encoding UTF8 -LiteralPath $report | Where-Object {$_ -match '^(PASS|FAIL|Turn |Click |Frames )'}
}
if($proc.ExitCode -ne 0 -or !(Select-String -LiteralPath $log -SimpleMatch '[QA] PASS' -Quiet)){
    Get-Content -LiteralPath $log -Tail 20
    throw "Motion capture failed in $mode"
}
