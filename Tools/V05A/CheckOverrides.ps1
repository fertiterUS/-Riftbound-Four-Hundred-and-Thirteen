# Use a fresh QA player copy. Never stage review images in the actual Builds/Windows or source tree.
$ErrorActionPreference='Stop'
$root=(Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '../..')).Path
$id=[guid]::NewGuid().ToString('N')
$work=Join-Path $root "Builds/Verification/V05A/Overrides-$id"
$builds=Join-Path $work 'Builds'
New-Item -ItemType Directory -Path $builds | Out-Null
$qa=Join-Path $builds 'Checks'
Copy-Item -LiteralPath (Join-Path $root 'Builds/Checks') -Destination $qa -Recurse
$art=Join-Path $qa 'RoomArt'
foreach($category in 'Backgrounds','Props','Portraits'){
    New-Item -ItemType Directory -Path (Join-Path $art $category) | Out-Null
}
$old=Join-Path $root 'Assets/Resources/Art'
Copy-Item -LiteralPath (Join-Path $old 'hall.png') -Destination (Join-Path $art 'Backgrounds/BG_ROOM.png')
Copy-Item -LiteralPath (Join-Path $old 'por_mare.png') -Destination (Join-Path $art 'Portraits/POR_CELINE.png')
Copy-Item -LiteralPath (Join-Path $old 'letter.png') -Destination (Join-Path $art 'Props/IT_DUTY.png')
Copy-Item -LiteralPath (Join-Path $old 'book.png') -Destination (Join-Path $art 'Portraits/POR_NOEL.png')
Set-Content -LiteralPath (Join-Path $art 'Props/IT_LETTER_OPEN.png') -Value 'deliberately invalid' -Encoding ascii
. "$PSScriptRoot/../WindowsProduct.ps1"
$exe=Join-Path $qa $gameExe
$log=Join-Path $work 'overrides.log'
$argsText="-screen-fullscreen 0 -screen-width 1280 -screen-height 720 -force-d3d11 -v04-test $id -copy -test-room-files -art-only -offscreen-shots -logFile `"$log`""
$process=Start-Process -FilePath $exe -WorkingDirectory $qa -PassThru -WindowStyle Hidden -ArgumentList $argsText -Wait
$expected=Join-Path $builds 'Verification/V041/Windows-copy/copy.txt'
if($process.ExitCode -or !(Select-String -LiteralPath $expected -Pattern 'OK External PNG overrides' -Quiet) -or
    !(Select-String -LiteralPath $log -Pattern '\[QA\] PASS' -Quiet)) { throw "Override test failed in $work" }
foreach ($slot in 'POR_NOEL','IT_LETTER_OPEN'){
    if(!(Select-String -LiteralPath $log -Pattern "RoomArt fallback $slot" -Quiet)) {throw "Fallback missing $slot"}
}
$hash=(Get-FileHash -LiteralPath (Join-Path $root 'Assets/StreamingAssets/campaign.json')).Hash
if($hash -ne (Get-FileHash -LiteralPath (Join-Path $qa "$gameData/StreamingAssets/campaign.json")).Hash){throw 'Story mismatch'}
"PASS Windows BG_ROOM, POR_CELINE, IT_DUTY overrides, POR_NOEL aspect rejection, broken IT_LETTER_OPEN fallback. SHA256 $hash" |
    Tee-Object -FilePath (Join-Path $root 'Builds/Verification/V05A/Overrides.txt')
