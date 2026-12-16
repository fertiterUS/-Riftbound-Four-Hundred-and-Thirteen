# Keep the executable, Unity data folder and archives in sync with the title displayed by the game.
$gameInfo=Get-Content -LiteralPath (Join-Path $PSScriptRoot '../Assets/StreamingAssets/ui.json') -Raw -Encoding UTF8 | ConvertFrom-Json
$gameTitle=$gameInfo.title
if ($gameTitle -cne 'Worldsunder: Four Hundred and Thirteen') {throw 'Unexpected game title'}
$gameStem=$gameTitle.Replace(': ',' - ')
$gameExe=$gameStem+'.exe'
$gameData=$gameStem+'_Data'
$gameArchive=$gameTitle.Replace(':','').Replace(' ','-')+'-'+$gameInfo.version
