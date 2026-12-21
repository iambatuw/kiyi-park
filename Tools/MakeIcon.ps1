# Windows desktop icon. Original vector artwork uses the menu palette.
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$bitmap=[System.Drawing.Bitmap]::new(1024,1024)
$canvas=[System.Drawing.Graphics]::FromImage($bitmap)
$canvas.SmoothingMode=[Drawing.Drawing2D.SmoothingMode]::AntiAlias
$canvas.ScaleTransform(4,4)
function Get-InkColor($tone){[Drawing.ColorTranslator]::FromHtml("#$tone")}
function Get-InkBrush($tone){[Drawing.SolidBrush]::new((Get-InkColor $tone))}
function New-Gradient($a,$b,$y,$h) {
   [Drawing.Drawing2D.LinearGradientBrush]::new([Drawing.RectangleF]::new(0,$y,256,$h),(Get-InkColor $a),(Get-InkColor $b),90.0)
}
function Add-Panel($tone,[int[]]$coords) {
   $points=for($i=0;$i -lt $coords.Length;$i+=2){[Drawing.PointF]::new($coords[$i],$coords[$i+1])}
   $brush=if($tone -is [string]){Get-InkBrush $tone}else{$tone}
   $canvas.FillPolygon($brush,[Drawing.PointF[]]$points)
   $brush.Dispose()
}
function Add-Round($tone,$x,$y,$w,$h,$r) {
   $path=[Drawing.Drawing2D.GraphicsPath]::new()
   $d=2*$r
   $path.AddArc($x,$y,$d,$d,180,90)
   $path.AddArc($x+$w-$d,$y,$d,$d,270,90)
   $path.AddArc($x+$w-$d,$y+$h-$d,$d,$d,0,90)
   $path.AddArc($x,$y+$h-$d,$d,$d,90,90)
   $path.CloseFigure()
   $brush=if($tone -is [string]){Get-InkBrush $tone}else{$tone}
   $canvas.FillPath($brush,$path)
   $brush.Dispose()
   $path.Dispose()
}
$night='0A182C'
Add-Round $night 2 2 252 252 57
Add-Round (New-Gradient '16415B' '1ED7BB' 5 166) 7 7 242 209 53
$canvas.FillEllipse((New-Gradient 'FFF5BD' 'FF9837' 25 114),68,25,120,120)
foreach($y in 65,77,90){Add-Panel '187587' (55,$y,204,($y-9),204,($y-4),55,($y+4))}
Add-Panel $night (7,95,41,110,79,86,125,80,194,94,233,100,250,86,249,203,211,235,42,231,7,204)
Add-Panel $night (19,166,112,115,236,166,243,205,15,205)
Add-Panel '315371' (84,212,172,212,211,242,45,242)
Add-Panel 'FCF2D4' (123,220,133,220,138,242,118,242)
Add-Panel $night (21,147,36,124,21,119,20,107,51,104,71,81,87,75,166,75,185,81,205,104,236,108,235,120,217,128,237,147,240,199,223,215,33,215,16,199)
Add-Panel (New-Gradient 'FFF199' 'FFAF27' 77 52) (37,132,67,94,82,81,104,78,158,78,175,82,189,95,219,132)
Add-Panel $night (52,126,78,92,91,87,166,87,178,92,204,126)
Add-Panel '26739B' (65,118,87,92,165,92,171,95,189,117,135,109,102,109)
Add-Panel '154165' (64,118,121,92,136,92,87,117)
Add-Panel '75EAD3' (85,93,98,93,72,111)
Add-Panel 'FFC742' (26,112,45,111,55,122,27,118)
Add-Panel 'FFC742' (230,112,211,111,201,122,229,118)
Add-Panel (New-Gradient 'FFD349' 'ED5B16' 110 97) (26,155,38,131,83,118,126,115,174,118,218,131,230,155,232,188,219,204,37,204,24,188)
Add-Panel 'FFED87' (37,134,78,119,116,116,83,123,50,139)
Add-Panel 'FFE399' (219,134,178,119,145,116,173,123,206,139)
Add-Panel 'E97423' (63,124,91,155,165,155,193,124,156,146,100,146)
Add-Panel 'FFF3B5' (121,147,135,147,128,154)
Add-Panel $night (31,136,72,148,87,164,47,160,32,153)
Add-Panel $night (225,136,184,148,169,164,209,160,224,153)
Add-Panel 'F3FFFD' (35,142,69,151,76,158,46,153,36,149)
Add-Panel 'F3FFFD' (221,142,187,151,180,158,210,153,220,149)
Add-Panel $night (37,203,30,171,55,173,69,195,82,166,174,166,187,195,201,173,226,171,220,203,212,208,45,208)
Add-Panel 'FF9F32' (40,203,216,203,222,198,193,198,181,200,75,200,65,198,34,198)
Add-Panel '70F6DC' (109,192,116,174,124,174,117,192)
Add-Panel '70F6DC' (122,192,129,174,137,174,130,192)
Add-Panel '70F6DC' (135,192,142,174,150,174,143,192)
$canvas.Dispose()
$bitmap.Save((Join-Path $PSScriptRoot '../Assets/Kiyi/Icon.png'),[Drawing.Imaging.ImageFormat]::Png)
$bitmap.Dispose()
