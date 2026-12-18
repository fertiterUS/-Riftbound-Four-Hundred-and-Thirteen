# Exercise the real Windows canvas with independent, temporary save shelves.
param([ValidateSet('First','Review','Final')][string]$Pass='Final',
      [ValidateSet('merit','testimony','copy')][string[]]$Routes=@('merit','testimony','copy'),
      [switch]$Wide,[switch]$Extra)
$ErrorActionPreference='Stop'
$root=(Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '../..')).Path
. "$PSScriptRoot/../WindowsProduct.ps1"
$player=Join-Path $root "Builds/Checks/$gameExe"
$jobs=@()
foreach($route in $Routes){
    $width=1280
    $height=720
    $flags="-v04-test "+[guid]::NewGuid().ToString('N')+" -$route -desk-review -force-d3d11 -offscreen-shots"
    if($Pass -eq 'Review'){$flags+=' -desk-second'}
    if($Pass -eq 'Final'){$flags+=' -desk-final'}
    if($route -eq 'merit'){$flags+=' -desk-standard'}
    if($Pass -eq 'Final'){
        if($route -eq 'merit'){$width=1920;$height=1080}
        if($route -eq 'copy'){$width=1440;$height=900}
    }
    if($Wide){
        $width=2560;$height=1080
        if($route -eq 'testimony'){$flags+=' -evan-home'}
    }
    if($Extra){
        $width=1920;$height=1080
        if($route -eq 'testimony'){$flags+=' -evan-family'}
        if($route -eq 'copy'){$flags+=' -evan-home'}
    }
    $folder=Join-Path $root "Builds/Verification/V070/$Pass/${width}x$height/$route"
    if(Test-Path -LiteralPath $folder){
        Rename-Item -LiteralPath $folder -NewName "$route-$(Get-Date -Format yyyyMMdd-HHmmss-fff)"
    }
    [IO.Directory]::CreateDirectory($folder) | Out-Null
    $log=Join-Path $folder 'Windows.log'
    $argsText="-screen-fullscreen 0 -screen-width $width -screen-height $height $flags -logFile `"$log`""
    $proc=Start-Process -FilePath $player -WorkingDirectory (Split-Path -Parent $player) -ArgumentList $argsText -PassThru -WindowStyle Hidden
    $jobs+=@{process=$proc;report=(Join-Path $folder "$route.txt");log=$log;route=$route;size="$width x $height"}
}
$bad=0
foreach($job in $jobs){
    $job.process.WaitForExit()
    $ok= $job.process.ExitCode -eq 0 -and (Test-Path -LiteralPath $job.report) -and
        (Select-String -LiteralPath $job.report -Pattern '^PASS ' -Quiet) -and
        (Select-String -LiteralPath $job.report -SimpleMatch "Screen $($job.size)" -Quiet) -and
        (Select-String -LiteralPath $job.log -SimpleMatch '[QA] PASS' -Quiet)
    Write-Output "$($job.route) $($job.size) exit=$($job.process.ExitCode)"
    if(Test-Path -LiteralPath $job.report){Get-Content -LiteralPath $job.report -Tail 6 -Encoding UTF8}
    if(!$ok){$bad++; Get-Content -LiteralPath $job.log -Tail 22 -Encoding UTF8}
}
if($bad -gt 0){throw "$bad Windows desk checks failed"}
