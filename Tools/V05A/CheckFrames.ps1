# Read back real Unity player captures. Only verbatim PNG files are copied to the report.
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$root=(Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '../..')).Path
$out=Join-Path $root 'Design/V05A/Screens'
[IO.Directory]::CreateDirectory($out) | Out-Null
$rows=@()
foreach($route in 'merit','testimony','copy') {
    $w,$h=switch ($route) { 'merit' {1280;720} 'testimony' {1920;1080} 'copy' {1440;900} }
    $prefix="$($w)x$h"
    $source=Join-Path $root "Builds/Verification/V041/Windows-$route"
    if($route -eq 'merit' -and (Test-Path -LiteralPath "$source-1280")){$source="$source-1280"}
    $report=Get-Content -LiteralPath (Join-Path $source "$route.txt")
    if(!($report -contains "Screen $w x $h") -or !($report -match '^PASS \d+ checks') -or !($report -match 'OK Art preview preserves story and files')){throw "Missing QA $route"}
    $viewport=($report -match '^OK Viewport ')[0]
    $scale=$w/1920.0
    $top=[int](($h-1080*$scale)/2)
    $height=[int](720*$scale)
    $meters=@{}
    $selected=switch ($route) {
        'merit' { '01-Opening';'A3_05_L008';'A3_05_L009';'E_M02_L001';'07-Clock' }
        'testimony' { '00-Menu';'Art-01-Room';'Art-02-Room';'Art-03-Room';'Art-04-Room';'Art-07-Guides';'08-Attachments' }
        'copy' { 'Art-06-Night';'03-Orders';'A3_02_menu';'E_C02_L001' }
    }
    foreach($file in Get-ChildItem -LiteralPath $source -Filter '*.png' -File) {
        $key=$file.BaseName
        $image=[Drawing.Bitmap]::FromFile($file.FullName)
        try {
            if($image.Width -ne $w -or $image.Height -ne $h) { throw "Wrong frame size $key" }
            if($key -like 'Art-0?-Room' -or $key -match '^A3_05_L00[89]$'){
                $sum=0.0
                $samples=0
                for($y=$top;$y -lt $top+$height;$y+=11) {
                    for($x=0;$x -lt $w;$x+=11) {
                        $c=$image.GetPixel($x,$y)
                        $sum+=.2126*$c.R+.7152*$c.G+.0722*$c.B
                        $samples++
                    }
                }
                $meters[$key]=[Math]::Round($sum/$samples,2)
            }
        } finally { $image.Dispose() }
    }
    if($meters.Count -ne 6 -or $meters['Art-01-Room'] -le $meters['Art-02-Room'] -or
        $meters['Art-02-Room'] -le $meters['Art-03-Room'] -or $meters['Art-03-Room'] -lt 8 -or
        $meters['Art-04-Room'] -eq $meters['Art-01-Room'] -or $meters['A3_05_L009'] -le $meters['A3_05_L008']){
        throw "Lighting comparison failed $($meters | ConvertTo-Json -Compress)"
    }
    $screens=[ordered]@{}
    foreach($key in $selected) {
        $src=Join-Path $source "$key.png"
        $name="$prefix-$key.png"
        $dst=Join-Path $out $name
        Copy-Item -LiteralPath $src -Destination $dst
        $screens[$name]=(Get-FileHash -LiteralPath $src).Hash.ToLowerInvariant()
        if((Get-FileHash -LiteralPath $dst).Hash -ne $screens[$name]){throw "Frame copy failed $name"}
    }
    $rows+=[ordered]@{route=$route;resolution=$prefix;viewport=$viewport;top=$top;sceneHeight=$height;sampledLuma=$meters;files=$screens}
    "PASS $prefix, $viewport, $($meters | ConvertTo-Json -Compress)"
}
$rows | ConvertTo-Json -Depth 4 | Set-Content -LiteralPath (Join-Path $root 'Design/V05A/Frames.json') -Encoding utf8
