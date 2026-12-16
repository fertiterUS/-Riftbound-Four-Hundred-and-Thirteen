param([ValidateSet('merit','testimony','copy')][string[]]$Routes=@('merit','testimony','copy'),
      [string]$Editor='C:/Program Files/Unity/Hub/Editor/6000.7.0f1/Editor/Unity.exe')
$ErrorActionPreference='Stop'
$root=(Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '../..')).Path
foreach($route in $Routes){
    $id=[guid]::NewGuid().ToString('N')
    $log=Join-Path $root "Builds/Verification/V041/play-$route.log"
    $flags="-batchmode -projectPath `"$root`" -executeMethod Gatekeeper.Editor.PlayChecks.Run -v04-test $id -$route -logFile `"$log`""
    $p=Start-Process -FilePath $Editor -WorkingDirectory $root -ArgumentList $flags -WindowStyle Hidden -Wait -PassThru
    if($p.ExitCode -ne 0 -or !(Select-String -LiteralPath $log -Pattern '\[QA\] PASS' -Quiet)){
        throw "Play Mode failed $route, $log"
    }
    Select-String -LiteralPath $log -Pattern '\[QA\] PASS' | ForEach-Object { "$route $($_.Line)" }
}
