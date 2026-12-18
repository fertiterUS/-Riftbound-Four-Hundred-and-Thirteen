# Exercise the Unity canvas in a separate GK_ACCEPTANCE player with unique test shelves.
param(
    [ValidateSet("Round1","Round2","Final")][string]$Pass="Final",
    [string[]]$Cases=@("1920x1080-merit","1280x720-testimony","1440x900-copy","2560x1080-copy"),
    [switch]$Quick,
    [switch]$Workshop
)
$ErrorActionPreference="Stop"
$project=(Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '../..')).Path
. "$PSScriptRoot/../WindowsProduct.ps1"
$exe=Join-Path $project "Builds/Checks/$gameExe"
if($Workshop){
    $exe=Join-Path $project "Builds/WorkshopChecks/$gameExe"
    $Cases=@("1280x720-copy")
}
$tasks=@()
foreach ($case in $Cases){
    if($case -notmatch '^(\d+)x(\d+)-(merit|testimony|copy)$'){throw 'Invalid screen case'}
    $width=$Matches[1]; $height=$Matches[2]; $route=$Matches[3]
    $folder=Join-Path $project "Builds/Verification/Manuscript/$Pass/${width}x$height/$route"
    [IO.Directory]::CreateDirectory($folder) | Out-Null
    $log=Join-Path $folder 'Windows.log'
    $id=[guid]::NewGuid().ToString('N')
    $flags="-force-d3d11 -screen-fullscreen 0 -screen-width $width -screen-height $height -v04-test $id -$route -ui-review -offscreen-shots"
    if($Pass -eq 'Round2'){$flags+=' -ui-second'}
    if($Pass -eq 'Final'){$flags+=' -ui-final'}
    if($Workshop){$flags+=' -ui-workshop'}
    if($Quick){$flags+=' -ui-quick'}
    if($width -eq '2560'){$flags+=' -evan-home'}
    $player=Start-Process -FilePath $exe -WorkingDirectory (Split-Path -Parent $exe) -ArgumentList "$flags -logFile '$log'".Replace("'","""") -WindowStyle Hidden -PassThru
    $tasks+=@{Window=$player; Log=$log; Result=(Join-Path $folder "$route.txt"); Case=$case}
}
$failed=@()
foreach ($task in $tasks){
    $task.Window.WaitForExit()
    $line=if(Test-Path -LiteralPath $task.Result){Get-Content -LiteralPath $task.Result | Where-Object {$_ -match '^(PASS|FAIL) '} | Select-Object -Last 1}
    Write-Output "$($task.Case) exit=$($task.Window.ExitCode) $line"
    if($task.Window.ExitCode -ne 0 -or $line -notmatch '^PASS ' -or
       !(Select-String -LiteralPath $task.Log -SimpleMatch '[QA] PASS' -Quiet)){
        $failed+=$task.Log
    }
}
if($failed.Count){throw "UI review incomplete. See $failed"}
