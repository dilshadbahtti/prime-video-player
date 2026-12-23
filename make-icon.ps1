# The app's own icon: a camera lens with a play sign.
Add-Type -AssemblyName System.Drawing
function Draw($size) {
  $b = New-Object System.Drawing.Bitmap $size,$size; $g = [System.Drawing.Graphics]::FromImage($b); $g.SmoothingMode='AntiAlias'; $g.ScaleTransform($size/256, $size/256)
  function Disc($hex,$r) { $br = New-Object System.Drawing.SolidBrush ([System.Drawing.ColorTranslator]::FromHtml($hex)); $g.FillEllipse($br, (128-$r), (128-$r), (2*$r), (2*$r)); $br.Dispose() }
  Disc '#1C2430' 124; Disc '#E8862A' 110; Disc '#232C3C' 92; Disc '#2F6FD0' 74
  $pts = [System.Drawing.Point[]]@((New-Object System.Drawing.Point 104,80),(New-Object System.Drawing.Point 182,128),(New-Object System.Drawing.Point 104,176))
  $g.FillPolygon([System.Drawing.Brushes]::White, $pts); $g.Dispose()
  $ms = New-Object IO.MemoryStream; $b.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png); $b.Dispose(); return ,$ms.ToArray()
}
$sizes = 16,24,32,48,64,256
$images = foreach ($s in $sizes) { ,(Draw $s) }
$out = New-Object IO.MemoryStream; $w = New-Object IO.BinaryWriter $out
$w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]$sizes.Count); $offset = 6 + 16 * $sizes.Count
for ($i=0; $i -lt $sizes.Count; $i++) { $d=[byte]($sizes[$i] % 256); $w.Write($d); $w.Write($d); $w.Write([byte]0); $w.Write([byte]0); $w.Write([uint16]1); $w.Write([uint16]32); $w.Write([uint32]$images[$i].Length); $w.Write([uint32]$offset); $offset += $images[$i].Length }
foreach ($img in $images) { $w.Write($img) }
[IO.File]::WriteAllBytes("$PSScriptRoot\src\app.ico", $out.ToArray())
