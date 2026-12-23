# The app's own icon: a glossy ruby hexagon with a gold play sign.
Add-Type -AssemblyName System.Drawing
function Color($hex, $alpha = 255) { $c = [System.Drawing.ColorTranslator]::FromHtml($hex); [System.Drawing.Color]::FromArgb($alpha, $c.R, $c.G, $c.B) }
function Rect($x,$y,$w,$h) { New-Object System.Drawing.RectangleF $x,$y,$w,$h }
# a ball of colour, lit from $angle
function Ball($g, $r, $top, $bottom, $angle = 90) {
  $box = Rect (128-$r) (128-$r) (2*$r) (2*$r)
  $br = New-Object System.Drawing.Drawing2D.LinearGradientBrush $box, (Color $top), (Color $bottom), $angle
  $g.FillEllipse($br, $box); $br.Dispose()
}
# light falling into a spot and fading away
function Glow($g, $box, $hex, $alpha) {
  $path = New-Object System.Drawing.Drawing2D.GraphicsPath; $path.AddEllipse($box)
  $br = New-Object System.Drawing.Drawing2D.PathGradientBrush $path
  $br.CenterColor = Color $hex $alpha; $br.SurroundColors = [System.Drawing.Color[]]@((Color $hex 0))
  $g.FillPath($br, $path); $br.Dispose(); $path.Dispose()
}
# a tall hexagon with rounded joints, $r from centre to point
function Hex($r) {
  $pts = 0..5 | % { $a = [Math]::PI / 3 * $_ - [Math]::PI / 2; New-Object System.Drawing.PointF ([single](128 + $r * [Math]::Cos($a))), ([single](128 + $r * [Math]::Sin($a))) }
  $path = New-Object System.Drawing.Drawing2D.GraphicsPath; $path.AddPolygon([System.Drawing.PointF[]]$pts); return $path
}
function Gem($g, $r, $top, $bottom, $angle = 90) {
  $path = Hex $r
  $br = New-Object System.Drawing.Drawing2D.LinearGradientBrush (Rect (127-$r) (127-$r) (2*$r+2) (2*$r+2)), (Color $top), (Color $bottom), $angle
  $pen = New-Object System.Drawing.Pen $br, 8; $pen.LineJoin = 'Round'
  $g.DrawPath($pen, $path); $g.FillPath($br, $path); $pen.Dispose(); $br.Dispose(); $path.Dispose()
}
function Draw($size) {
  $b = New-Object System.Drawing.Bitmap $size,$size; $g = [System.Drawing.Graphics]::FromImage($b); $g.SmoothingMode='AntiAlias'; $g.PixelOffsetMode='HighQuality'; $g.ScaleTransform($size/256, $size/256)
  Gem $g 122 '#FFF0B0' '#8A5A00' 60            # gold edge
  Gem $g 110 '#FF3D77' '#3B0764' 70            # ruby to violet
  $clip = Hex 110; $g.SetClip($clip)
  Glow $g (Rect 40 130 176 150) '#C084FC' 190  # light from below
  $br = New-Object System.Drawing.SolidBrush (Color '#FFFFFF' 40)   # facet
  $g.FillPolygon($br, [System.Drawing.PointF[]]@((New-Object System.Drawing.PointF 33,73),(New-Object System.Drawing.PointF 128,18),(New-Object System.Drawing.PointF 223,73),(New-Object System.Drawing.PointF 128,128))); $br.Dispose()
  $g.ResetClip()
  $play = [System.Drawing.PointF[]]@((New-Object System.Drawing.PointF 96,76),(New-Object System.Drawing.PointF 188,128),(New-Object System.Drawing.PointF 96,180))
  $shadow = [System.Drawing.PointF[]]($play | % { New-Object System.Drawing.PointF ($_.X+4), ($_.Y+7) })
  $br = New-Object System.Drawing.SolidBrush (Color '#1A0033' 130); $g.FillPolygon($br, $shadow); $br.Dispose()
  $br = New-Object System.Drawing.Drawing2D.LinearGradientBrush (Rect 96 74 94 108), (Color '#FFF8DC'), (Color '#FFC53D'), 90
  $pen = New-Object System.Drawing.Pen $br, 10; $pen.LineJoin = 'Round'; $g.DrawPolygon($pen, $play); $g.FillPolygon($br, $play); $pen.Dispose(); $br.Dispose()
  $g.SetClip($clip)                            # the shine
  $cap = Rect 20 -46 216 140
  $br = New-Object System.Drawing.Drawing2D.LinearGradientBrush $cap, (Color '#FFFFFF' 215), (Color '#FFFFFF' 20), 90; $g.FillEllipse($br, $cap); $br.Dispose()
  $g.ResetClip(); $clip.Dispose()
  Glow $g (Rect 62 48 60 38) '#FFFFFF' 255     # spark
  $g.Dispose()
  $ms = New-Object IO.MemoryStream; $b.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png); $b.Dispose(); return ,$ms.ToArray()
}
$sizes = 16,24,32,48,64,256
$images = foreach ($s in $sizes) { ,(Draw $s) }
$out = New-Object IO.MemoryStream; $w = New-Object IO.BinaryWriter $out
$w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]$sizes.Count); $offset = 6 + 16 * $sizes.Count
for ($i=0; $i -lt $sizes.Count; $i++) { $d=[byte]($sizes[$i] % 256); $w.Write($d); $w.Write($d); $w.Write([byte]0); $w.Write([byte]0); $w.Write([uint16]1); $w.Write([uint16]32); $w.Write([uint32]$images[$i].Length); $w.Write([uint32]$offset); $offset += $images[$i].Length }
foreach ($img in $images) { $w.Write($img) }
[IO.File]::WriteAllBytes("$PSScriptRoot\src\app.ico", $out.ToArray())

[IO.File]::WriteAllBytes("$PSScriptRoot\icon-preview.png", (Draw 512))
