# One isolated player per route. Keep original log paths for the three V0.4.1 verification cases.
param([ValidateRange(0,2)][int[]]$Rounds=@(0,1,2))
$ErrorActionPreference='Stop'
$root=(Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '../..')).Path
. "$PSScriptRoot/../WindowsProduct.ps1"
$exe=Join-Path $root "Builds/Checks/$gameExe"
$logs=Join-Path $root 'Builds/Verification'
$routes=@('merit','testimony','copy')
$widths=1280,1920,1440
$heights=720,1080,900
foreach($round in $Rounds) {
    $jobs=@()
    foreach($index in 0..2) {
        $route=$routes[$index]
        $size=($index+$round)%3
        $w=$widths[$size]
        $h=$heights[$size]
        $id=[guid]::NewGuid().ToString('N')
        $log=Join-Path $logs "V041/$route-$w-$h.log"
        $folder=Join-Path $logs "V041/Windows-$route"
        $flags="-screen-fullscreen 0 -screen-width $w -screen-height $h -force-d3d11 -v04-test $id -$route -offscreen-shots"
        if($round -eq 1 -and $route -in @('testimony','copy')){$flags+=' -evan-home'}
        if($round -eq 2 -and $route -eq 'testimony'){$flags+=' -evan-family'}
        if ($round -ne 0) {
            $folder=Join-Path $logs "V05C/Matrix/${w}x$h/$route"
            [IO.Directory]::CreateDirectory($folder) | Out-Null
            $log=Join-Path $folder 'Windows.log'
            $flags+=' -doc-matrix'
        } else {
            Set-Content -LiteralPath (Join-Path $logs "V05C/${route}Session.txt") -Value $id
        }
        $p=Start-Process -FilePath $exe -WorkingDirectory (Split-Path -Parent $exe) -WindowStyle Hidden -PassThru -ArgumentList "$flags -logFile `"$log`""
        $jobs+=@{Player=$p; Log=$log; Folder=$folder; Route=$route; Size="$w x $h"}
    }
    $failed=@()
    foreach($job in $jobs) {
        $job.Player.WaitForExit()
        $result=Join-Path $job.Folder ($job.Route+'.txt')
        $checks=if(Test-Path -LiteralPath $result) {Get-Content -LiteralPath $result -Tail 1}
        if ($job.Player.ExitCode -ne 0 -or $checks -notmatch '^PASS ' -or
            !(Select-String -LiteralPath $job.Log -Pattern '\[QA\] PASS' -Quiet) -or
            !(Select-String -LiteralPath $result -SimpleMatch "Screen $($job.Size)" -Quiet)) {
            $failed+=$job.Log
        }
        Write-Output "$($job.Route) $($job.Size) exit=$($job.Player.ExitCode) $checks"
    }
    if ($failed.Count) { throw "Matrix failed. Logs $($failed -join ', ')" }
}
