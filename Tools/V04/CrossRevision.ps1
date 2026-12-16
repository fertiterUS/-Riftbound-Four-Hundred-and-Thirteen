# Run the exact two acceptance players in sequence under a fresh temporary profile.
param([Parameter(Mandatory)][string]$OldProject)
$ErrorActionPreference='Stop'
. "$PSScriptRoot/../WindowsProduct.ps1"
$root=(Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '../..')).ProviderPath
$old=(Resolve-Path -LiteralPath $OldProject).ProviderPath
$id=[guid]::NewGuid().ToString('N')
$work=Join-Path $root "Builds/Verification/V041/Isolation-$id"
$temp=Join-Path ([IO.Path]::GetTempPath()) "FracturedRealm/Gatekeeper/GatekeeperTests/$id/FourHundred"
if(Test-Path -LiteralPath $temp){throw 'Expected an empty QA profile'}
function Invoke-IsolatedCheck([string]$source,[string]$version,[string]$route) {
    $box=Join-Path $work $version
    $folder=Join-Path $box 'Builds/Checks'
    $original=Join-Path $source 'Builds/Checks'
    $product=if($version -eq 'V04'){'Gatekeeper'}else{$gameStem}
    $file=Join-Path $original "$product.exe"
    if(!(Test-Path -LiteralPath $file -PathType Leaf)){throw 'No acceptance EXE'}
    $runtime=Join-Path $original "${product}_Data/StreamingAssets/campaign.json"
    $design=Join-Path $source 'Assets/StreamingAssets/campaign.json'
    if((Get-FileHash -LiteralPath $runtime).Hash -ne (Get-FileHash -LiteralPath $design).Hash){throw 'Stale acceptance build'}
    New-Item -Path (Join-Path $box 'Builds') -ItemType Directory -Force | Out-Null
    Copy-Item -LiteralPath $original -Destination $folder -Recurse
    $exe=Join-Path $folder "$product.exe"
    if((Get-FileHash -LiteralPath $exe).Hash -ne (Get-FileHash -LiteralPath $file).Hash){throw 'EXE mismatch'}
    $log=Join-Path $box 'test.log'
    $argLine="-screen-fullscreen 0 -screen-width 1920 -screen-height 1080 -force-d3d11 -offscreen-shots -v04-test $id -$route -logFile " + [char]34 + $log + [char]34
    $p=Start-Process -FilePath $exe -WorkingDirectory $folder -ArgumentList $argLine -WindowStyle Hidden -Wait -PassThru
    $result=Select-String -LiteralPath $log -Pattern '^\[QA\]'
    if($p.ExitCode -or !($result.Line -match 'PASS')){throw "Failure $version $log"}
    Write-Output "$version $route $($result.Line)"
}
function Get-ShelfDigest([string]$shelf){
    Get-ChildItem -LiteralPath $shelf -File -Recurse | Sort-Object FullName | ForEach-Object {
        $_.Name+' '+(Get-FileHash -LiteralPath $_.FullName).Hash
    }
}
$previous=Join-Path $temp 'StoryV1'
$current=Join-Path $temp 'StoryV1_1'
Invoke-IsolatedCheck $old 'V04' 'merit'
if(!(Test-Path -LiteralPath (Join-Path $previous 'auto.json')) -or (Test-Path -LiteralPath $current)){throw 'Old player isolation'}
$before=@(Get-ShelfDigest $previous)
Invoke-IsolatedCheck $root 'V041' 'copy'
$after=@(Get-ShelfDigest $previous)
if(Compare-Object -ReferenceObject $before -DifferenceObject $after){throw 'StoryV1 changed'}
$prev=Get-Content -LiteralPath (Join-Path $previous 'auto.json') -Raw -Encoding UTF8 | ConvertFrom-Json
$next=Get-Content -LiteralPath (Join-Path $current 'auto.json') -Raw -Encoding UTF8 | ConvertFrom-Json
if($prev.edition -eq $next.edition -or !$next.edition.StartsWith('StoryV1_1.v041-4-')){throw 'Edition collision'}
if($prev.endings.Count -ne 1 -or $next.endings.Count -ne 1 -or $prev.endings[0] -eq $next.endings[0]){throw 'Leaked unlocks'}
$prefs=Get-Content -LiteralPath (Join-Path $previous 'settings.json') -Raw -Encoding UTF8 | ConvertFrom-Json
$fresh=Get-Content -LiteralPath (Join-Path $temp 'settings.json') -Raw -Encoding UTF8 | ConvertFrom-Json
if(!$prefs.large -or $fresh.large -or $fresh.speed -ne $prefs.speed){throw 'Preferences did not carry over before QA toggled size'}
Write-Output "PASS separate profiles and endings, settings inherited then updated, $($before.Count) old files unchanged. Session $id"
