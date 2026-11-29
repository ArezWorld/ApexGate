$ErrorActionPreference = "Stop"

Add-Type -AssemblyName System.Drawing

$root = Split-Path -Parent $PSScriptRoot
$outDir = Join-Path $root "docs"
New-Item -ItemType Directory -Force $outDir | Out-Null
$out = Join-Path $outDir "tray.png"

$w = 1000
$h = 240

$bmp = New-Object System.Drawing.Bitmap($w, $h)
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
$g.TextRenderingHint = [System.Drawing.Text.TextRenderingHint]::ClearTypeGridFit
$g.Clear([System.Drawing.Color]::FromArgb(14, 16, 22))

function Brush($r, $gg, $b) {
    New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb($r, $gg, $b))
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

$titleFont = FontPx 22 $true
$subFont = FontPx 14 $false
$captionFont = FontPx 12 $false

$g.DrawString("Где найти приложение", $titleFont, (Brush 235 238 245), 40, 28)
$g.DrawString("Иконка VPN / Запрет — в трее Windows, рядом с часами", $subFont, (Brush 138 144 158), 40, 64)

$bar = RoundRect 40 130 920 72 14
$g.FillPath((Brush 27 30 38), $bar)
$barPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(45, 50, 62), 1.2)
$g.DrawPath($barPen, $bar)

for ($i = 0; $i -lt 5; $i++) {
    $x = 64 + $i * 44
    $r = RoundRect $x 152 28 28 7
    $g.FillPath((Brush 42 47 58), $r)
    $g.DrawPath((New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(60, 66, 82), 1)), $r)
    $g.FillEllipse((Brush 70 76 90), ($x + 9), 161, 10, 10)
}

$hl = RoundRect 720 140 72 72 16
$g.FillPath((New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(35, 77, 141, 255))), $hl)
$g.DrawPath((New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(140, 77, 141, 255), 1.6)), $hl)

$tile = RoundRect 732 152 48 48 10
$g.FillPath((Brush 21 24 32), $tile)

$shield = New-Object System.Drawing.Drawing2D.GraphicsPath
$shield.AddPolygon([System.Drawing.PointF[]]@(
    [System.Drawing.PointF]::new(756, 157),
    [System.Drawing.PointF]::new(774, 164),
    [System.Drawing.PointF]::new(774, 176),
    [System.Drawing.PointF]::new(756, 195),
    [System.Drawing.PointF]::new(738, 176),
    [System.Drawing.PointF]::new(738, 164)
))
$gradient = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
    [System.Drawing.PointF]::new(0, 157),
    [System.Drawing.PointF]::new(0, 195),
    [System.Drawing.Color]::FromArgb(104, 170, 255),
    [System.Drawing.Color]::FromArgb(47, 98, 214))
$g.FillPath($gradient, $shield)

$bolt = New-Object System.Drawing.Drawing2D.GraphicsPath
$bolt.AddPolygon([System.Drawing.PointF[]]@(
    [System.Drawing.PointF]::new(759, 163),
    [System.Drawing.PointF]::new(748, 176),
    [System.Drawing.PointF]::new(755, 176),
    [System.Drawing.PointF]::new(752, 186),
    [System.Drawing.PointF]::new(766, 171),
    [System.Drawing.PointF]::new(759, 171)
))
$g.FillPath((New-Object System.Drawing.SolidBrush([System.Drawing.Color]::White)), $bolt)

$labelFont = FontPx 13 $true
$g.DrawString("VPN / Запрет", $labelFont, (Brush 120 170 255), 692, 98)

$arrowPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(120, 170, 255), 2)
$arrowPen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
$arrowPen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
$g.DrawLine($arrowPen, 770, 120, 760, 138)
$g.DrawLine($arrowPen, 760, 138, 753, 132)
$g.DrawLine($arrowPen, 760, 138, 766, 131)

$clockFont = FontPx 14 $true
$dateFont = FontPx 9 $false
$g.DrawString("12:00", $clockFont, (Brush 225 229 237), 862, 146)
$g.DrawString("01.01.2026", $dateFont, (Brush 138 144 158), 862, 166)

$g.DrawString("Клик по иконке → «Настройки»", $captionFont, (Brush 138 144 158), 40, 216)

$bmp.Save($out, [System.Drawing.Imaging.ImageFormat]::Png)
$g.Dispose()
$bmp.Dispose()

Write-Host "Tray image written: $out"
