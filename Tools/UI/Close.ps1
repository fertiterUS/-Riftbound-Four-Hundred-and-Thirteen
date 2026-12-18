# The acceptance player uses a fresh shelf and must exit through the game's Quit button.
param([ValidateSet('Menu','Room','Skip')][string]$Mode='Menu',[switch]$Film,[ValidateSet(1280,1920)][int]$Width=1920)
$ErrorActionPreference='Stop'
$project=(Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '../..')).Path
. "$PSScriptRoot/../WindowsProduct.ps1"
$player=Join-Path $project "Builds/Checks/$gameExe"
$folder=Join-Path $project "Builds/Verification/Close/$Mode"
if(Test-Path -LiteralPath $folder){
    Rename-Item -LiteralPath $folder -NewName "$Mode-$(Get-Date -Format yyyyMMdd-HHmmss-fff)"
}
[IO.Directory]::CreateDirectory($folder) | Out-Null
$id=[guid]::NewGuid().ToString('N')
$height=$Width*9/16
$flags="-screen-fullscreen 0 -screen-width $Width -screen-height $height -v04-test $id -merit -close-book -native-timing"
if($Film){$flags+=' -close-film -force-d3d11 -offscreen-shots'}
if($Mode -eq 'Room'){$flags+=' -close-room'}
if($Mode -eq 'Skip'){$flags+=' -close-skip -close-room'}
$log=Join-Path $folder 'Windows.log'
$proc=Start-Process -FilePath $player -WorkingDirectory (Split-Path -Parent $player) -ArgumentList "$flags -logFile `"$log`"" -WindowStyle Hidden -PassThru
$proc.WaitForExit()
$report=Join-Path $folder 'merit.txt'
if(Test-Path -LiteralPath $report){Get-Content -LiteralPath $report -Encoding UTF8 -Tail 10}
if($proc.ExitCode -ne 0 -or !(Select-String -LiteralPath $log -SimpleMatch '[QA] PASS' -Quiet)){
    Get-Content -LiteralPath $log -Tail 20
    throw "Exit check failed in $Mode"
}
"PASS $Mode exit=$($proc.ExitCode)"
