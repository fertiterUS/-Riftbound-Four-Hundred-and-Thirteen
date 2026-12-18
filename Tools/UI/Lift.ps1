# Each measurement uses a new temporary shelf. Timing leaves the default renderer in place.
param([ValidateSet('Timing','Film','Journey')][string]$Mode='Timing',[ValidateSet(1280,1920)][int]$Width=1920)
$ErrorActionPreference='Stop'
$project=(Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '../..')).Path
. "$PSScriptRoot/../WindowsProduct.ps1"
$player=Join-Path $project "Builds/Checks/$gameExe"
$folder=Join-Path $project "Builds/Verification/Lift/$Mode"
if(Test-Path -LiteralPath $folder){
    Rename-Item -LiteralPath $folder -NewName "$Mode-$(Get-Date -Format yyyyMMdd-HHmmss-fff)"
}
[IO.Directory]::CreateDirectory($folder) | Out-Null
$id=[guid]::NewGuid().ToString('N')
$height=$Width*9/16
$flags="-screen-fullscreen 0 -screen-width $Width -screen-height $height -v04-test $id -merit"
if($Mode -eq 'Timing'){$flags+=' -lift-timing -native-timing'}
if($Mode -eq 'Film'){$flags+=' -lift-film -native-timing -force-d3d11 -offscreen-shots'}
if($Mode -eq 'Journey'){$flags+=' -lift-journey -cover-return -motion-route -ui-review -force-d3d11 -offscreen-shots'}
$log=Join-Path $folder 'Windows.log'
$proc=Start-Process -FilePath $player -WorkingDirectory (Split-Path -Parent $player) -ArgumentList "$flags -logFile `"$log`"" -WindowStyle Hidden -PassThru
$proc.WaitForExit()
$report=Join-Path $folder 'merit.txt'
if(Test-Path -LiteralPath $report){
    Get-Content -Encoding UTF8 -LiteralPath $report | Where-Object {$_ -match '^(PASS|FAIL|Timing |Frames |OK Continuous|OK Stationary|OK Restored view|OK Fast-forward)'}
}
if($proc.ExitCode -ne 0 -or !(Select-String -LiteralPath $log -SimpleMatch '[QA] PASS' -Quiet)){
    Get-Content -LiteralPath $log -Tail 20
    throw "Player failed in $Mode"
}
