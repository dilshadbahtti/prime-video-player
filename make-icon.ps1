# The app's own icon: a glossy lens with a play sign.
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
function Draw($size) {
  $b = New-Object System.Drawing.Bitmap $size,$size; $g = [System.Drawing.Graphics]::FromImage($b); $g.SmoothingMode='AntiAlias'; $g.PixelOffsetMode='HighQuality'; $g.ScaleTransform($size/256, $size/256)
  Ball $g 126 '#5A6273' '#0B0E14'              # dark rim
  Ball $g 118 '#FFF1B8' '#C2410C'              # golden ring
  Ball $g 108 '#FF9A1F' '#FFD46B'
  Ball $g 96  '#0A1A3F' '#1B4FB8'              # deep blue glass
  Glow $g (Rect 52 112 152 130) '#5FD0FF' 210  # light from below
  $play = [System.Drawing.PointF[]]@((New-Object System.Drawing.PointF 98,74),(New-Object System.Drawing.PointF 190,128),(New-Object System.Drawing.PointF 98,182))
  $shadow = [System.Drawing.PointF[]]($play | % { New-Object System.Drawing.PointF ($_.X+4), ($_.Y+6) })
  $br = New-Object System.Drawing.SolidBrush (Color '#000000' 100); $g.FillPolygon($br, $shadow); $br.Dispose()
  $br = New-Object System.Drawing.Drawing2D.LinearGradientBrush (Rect 98 72 94 112), (Color '#FFFFFF'), (Color '#C9DCFF'), 90; $g.FillPolygon($br, $play); $br.Dispose()
  # the shine: a glass cap over the top half
  $cap = Rect 46 36 164 100
  $br = New-Object System.Drawing.Drawing2D.LinearGradientBrush $cap, (Color '#FFFFFF' 205), (Color '#FFFFFF' 12), 90; $g.FillEllipse($br, $cap); $br.Dispose()
  Glow $g (Rect 56 40 62 40) '#FFFFFF' 255     # spark
  Glow $g (Rect 160 176 44 30) '#FFFFFF' 120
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
