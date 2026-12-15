# Six original layered paper-cut stand-ins. No source images or external assets.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
function Draw-Piece([string]$color,[int[]]$a){
    $brush = [Drawing.SolidBrush]::new([Drawing.ColorTranslator]::FromHtml('#'+$color))
    $p = [Drawing.Point[]]::new($a.Length/2)
    for($j=0;$j -lt $a.Length;$j+=2){$p[$j/2]=[Drawing.Point]::new($a[$j],$a[$j+1])}
    $g.FillPolygon($brush,$p)
    $brush.Dispose()
}
function Draw-EllipsePiece($color,$x,$y,$w,$h){
    $brush = [Drawing.SolidBrush]::new([Drawing.ColorTranslator]::FromHtml('#'+$color))
    $g.FillEllipse($brush,$x,$y,$w,$h)
    $brush.Dispose()
}
$palette=@(
 'celine 4D6365 899588 343334 BBB6A0 967563',
 'mare 965438 C18C56 392E28 A97145 99634E',
 'noel 40546A 778CA0 47352C 8D6953 AC795F',
 'risa 436F67 73948B 2E2526 614942 885E4D',
 'dona 72414B 9B7069 312728 846457 9D6A56',
 'olen 545359 87868A 332C29 A8997F 94634D'
)
foreach($row in $palette){
    $name,$coat,$fold,$hair,$shine,$skin=$row.Split(' ')
    $bmp=[Drawing.Bitmap]::new(600,800)
    $g=[Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode='AntiAlias'
    if($name -eq 'celine'){Draw-EllipsePiece $hair 380 84 110 146; Draw-EllipsePiece $shine 398 96 75 80}
    if($name -in 'dona','risa'){Draw-Piece $hair @(222,94,375,78,438,168,448,360,485,431,303,517,143,407,185,301)}
    Draw-Piece '221F21' @(50,800,78,506,112,449,226,382,267,345,346,346,465,414,523,470,590,800)
    Draw-Piece $coat @(77,800,94,509,129,454,268,387,359,375,499,461,574,800)
    Draw-Piece $fold @(79,792,97,510,131,459,217,410,164,487,140,637)
    Draw-Piece '24272B' @(482,459,523,540,570,800,345,800,416,683,446,533,462,681)
    Draw-Piece '343236' @(108,799,180,573,185,714,287,613,251,759,327,722,340,799)
    Draw-Piece '633D36' @(239,274,378,234,369,371,317,457,223,389)
    Draw-Piece $skin @(197,153,298,92,406,172,391,268,342,326,271,366,210,346,205,310,186,303,195,285,170,273,195,224)
    Draw-Piece 'D2A182' @(198,167,264,157,221,209,212,249,192,267,172,273,195,226)
    Draw-Piece '70493D' @(251,221,351,204,368,272,277,344,219,343,246,323,270,269,219,261)
    Draw-Piece '352B2B' @(193,216,226,206,260,215,217,217,198,223)
    Draw-Piece '2F2727' @(196,230,236,226,221,234,199,234)
    Draw-EllipsePiece 'D7B682' 206 229 4 3
    Draw-Piece '502F2B' @(191,300,236,294,224,300,202,302)
    Draw-Piece $hair @(172,183,174,123,225,66,308,48,381,76,429,144,430,231,393,301,350,324,340,246,307,242,293,267,280,191,242,155,200,180)
    Draw-Piece $shine @(173,163,179,123,225,70,296,50,344,67,249,94,193,151,232,129,201,166)
    Draw-Piece $skin @(307,253,325,218,350,220,352,245,337,269,311,283)
    Draw-Piece '694537' @(318,247,338,228,345,239,327,265)
    if($name -in 'noel','mare'){
        Draw-Piece $hair @(141,176,174,112,253,49,319,66,292,125,251,195,256,154,208,201,216,169,151,210,165,175)
        Draw-Piece $shine @(158,171,204,93,268,60,308,68,220,101)
        Draw-Piece $hair @(378,168,416,145,449,260,427,238,427,304,407,282,395,343,362,291)
    }
    if($name -eq 'noel'){Draw-Piece $shine @(256,151,333,86,272,170,306,141,237,203)}
    if($name -eq 'olen'){
        Draw-Piece $hair @(194,312,239,313,300,246,311,274,272,365,219,371)
        Draw-Piece $shine @(224,364,274,332,262,353)
    }
    if($name -eq 'celine'){Draw-Piece $shine @(260,128,300,153,304,224,286,179);Draw-Piece '633D36' @(231,239,257,247,232,242)}
    if($name -eq 'dona'){
        Draw-Piece $fold @(151,189,200,79,304,34,393,66,455,163,461,344,421,317,388,158,328,124,221,147)
        Draw-Piece 'C29B78' @(161,179,225,129,315,111,384,147,311,128,223,148)
    }
    if($name -eq 'risa'){Draw-Piece $hair @(148,213,201,136,339,75,306,165,245,198,268,145,220,174,183,261,182,179)}
    Draw-Piece '23262A' @(216,370,252,403,378,331,423,389,254,555,151,440)
    Draw-Piece $fold @(252,410,379,338,418,379,247,482)
    Draw-Piece 'BE9F6D' @(249,475,412,375,418,384,249,489)
    Draw-Piece 'A98654' @(254,488,278,512,254,540,230,512)
    Draw-Piece '343033' @(254,494,270,512,254,532,237,512)
    if($name -in 'mare','risa'){Draw-Piece '573E32' @(87,778,422,401,460,417,147,800,87,800);Draw-Piece 'C2965D' @(254,627,310,560,341,587,286,651)}
    if($name -in 'olen','noel'){
        Draw-Piece '2D343B' @(337,533,449,422,519,460,550,564,482,621,372,613)
        Draw-Piece $fold @(344,531,446,427,514,463,409,481,381,588)
        Draw-Piece 'C4AE86' @(377,609,481,613,543,564,498,625)
    }
    if($name -eq 'dona'){Draw-Piece 'B19775' @(67,800,58,688,363,617,426,671,433,800);Draw-Piece '876D51' @(70,716,382,641,96,757)}
    $bmp.Save((Join-Path (Get-Location) "Assets/Resources/Art/por_$name.png"),[Drawing.Imaging.ImageFormat]::Png)
    $g.Dispose()
    $bmp.Dispose()
}
