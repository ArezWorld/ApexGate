$ErrorActionPreference = "Stop"

Add-Type -AssemblyName System.Drawing

$root = Split-Path -Parent $PSScriptRoot
$outDir = Join-Path $root "docs"
New-Item -ItemType Directory -Force $outDir | Out-Null
$out = Join-Path $outDir "tray-guide.png"

$w = 900
$h = 180

$bmp = New-Object System.Drawing.Bitmap($w, $h)
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
$g.TextRenderingHint = [System.Drawing.Text.TextRenderingHint]::ClearTypeGridFit
$g.Clear([System.Drawing.Color]::Transparent)

function Brush($r, $gg, $b, $a = 255) {
    New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb($a, $r, $gg, $b))
}

function FontPx($size, $bold) {
    $style = if ($bold) { [System.Drawing.FontStyle]::Bold } else { [System.Drawing.FontStyle]::Regular }
    New-Object System.Drawing.Font("Segoe UI", $size, $style, [System.Drawing.GraphicsUnit]::Pixel)
}

function RoundRect($x, $y, $ww, $hh, $rad) {
    $p = New-Object System.Drawing.Drawing2D.GraphicsPath
    $d = $rad * 2
    $p.AddArc($x, $y, $d, $d, 180, 90)
    $p.AddArc($x + $ww - $d, $y, $d, $d, 270, 90)
    $p.AddArc($x + $ww - $d, $y + $hh - $d, $d, $d, 0, 90)
    $p.AddArc($x, $y + $hh - $d, $d, $d, 90, 90)
    $p.CloseFigure()
    return $p
}

# Только панель трея: полоска, иконка и часы. Никаких подписей и лишних значков.
$shadow = RoundRect 4 40 892 104 22
$g.FillPath((Brush 0 0 0 70), $shadow)

$bar = RoundRect 0 36 900 104 22
$barGradient = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
    [System.Drawing.PointF]::new(0, 36),
    [System.Drawing.PointF]::new(0, 140),
    [System.Drawing.Color]::FromArgb(26, 30, 39),
    [System.Drawing.Color]::FromArgb(17, 20, 28))
$g.FillPath($barGradient, $bar)
$g.DrawPath((New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(44, 50, 66), 1.2)), $bar)

# Подсветка иконки
$g.FillEllipse((Brush 77 141 255 38), 594, 22, 132, 132)

$tile = RoundRect 616 54 68 68 16
$g.FillPath((Brush 14 17 24), $tile)
$g.DrawPath((New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(48, 56, 74), 1.2)), $tile)

$shield = New-Object System.Drawing.Drawing2D.GraphicsPath
$shield.AddPolygon([System.Drawing.PointF[]]@(
    [System.Drawing.PointF]::new(650, 60),
    [System.Drawing.PointF]::new(668, 68),
    [System.Drawing.PointF]::new(668, 84),
    [System.Drawing.PointF]::new(650, 116),
    [System.Drawing.PointF]::new(632, 84),
    [System.Drawing.PointF]::new(632, 68)
))
$shieldGradient = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
    [System.Drawing.PointF]::new(0, 60),
    [System.Drawing.PointF]::new(0, 116),
    [System.Drawing.Color]::FromArgb(104, 170, 255),
    [System.Drawing.Color]::FromArgb(47, 98, 214))
$g.FillPath($shieldGradient, $shield)

$bolt = New-Object System.Drawing.Drawing2D.GraphicsPath
$bolt.AddPolygon([System.Drawing.PointF[]]@(
    [System.Drawing.PointF]::new(656, 70),
    [System.Drawing.PointF]::new(638, 90),
    [System.Drawing.PointF]::new(648, 90),
    [System.Drawing.PointF]::new(644, 106),
    [System.Drawing.PointF]::new(664, 84),
    [System.Drawing.PointF]::new(654, 84)
))
$g.FillPath((Brush 255 255 255), $bolt)

$divider = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(40, 46, 60), 1)
$g.DrawLine($divider, 736, 52, 736, 126)

$clock = FontPx 20 $true
$date = FontPx 10 $false
$g.DrawString("12:00", $clock, (Brush 235 238 245), 762, 58)
$g.DrawString("01.01.2026", $date, (Brush 138 144 158), 762, 88)

$bmp.Save($out, [System.Drawing.Imaging.ImageFormat]::Png)
$g.Dispose()
$bmp.Dispose()

Write-Host "Tray guide written: $out"
