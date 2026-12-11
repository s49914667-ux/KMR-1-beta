Add-Type -AssemblyName System.Drawing

function New-IconPng([int]$size) {
    $bmp = New-Object System.Drawing.Bitmap $size, $size
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.TextRenderingHint = [System.Drawing.Text.TextRenderingHint]::AntiAliasGridFit
    $g.Clear([System.Drawing.Color]::Transparent)

    $pad = [float]($size * 0.045)
    $rect = New-Object System.Drawing.RectangleF $pad, $pad, ($size - 2*$pad), ($size - 2*$pad)
    $rad = [float]($size * 0.22)

    $path = New-Object System.Drawing.Drawing2D.GraphicsPath
    $d = $rad * 2
    $path.AddArc($rect.X, $rect.Y, $d, $d, 180, 90)
    $path.AddArc(($rect.Right - $d), $rect.Y, $d, $d, 270, 90)
    $path.AddArc(($rect.Right - $d), ($rect.Bottom - $d), $d, $d, 0, 90)
    $path.AddArc($rect.X, ($rect.Bottom - $d), $d, $d, 90, 90)
    $path.CloseFigure()

    $lg = New-Object System.Drawing.Drawing2D.LinearGradientBrush $rect,
        ([System.Drawing.Color]::FromArgb(255, 32, 62, 104)),
        ([System.Drawing.Color]::FromArgb(255, 8, 15, 28)), 90
    $g.FillPath($lg, $path)

    $pen = New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(160, 110, 176, 246)), ([float]($size * 0.022))
    $g.DrawPath($pen, $path)

    # faint road dashes
    $dp = New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(70, 150, 210, 255)), ([float]($size * 0.02))
    $g.DrawLine($dp, ($size * 0.5), ($size * 0.80), ($size * 0.5), ($size * 0.93))

    # letter K
    $fontName = "Segoe UI Black"
    try { $fam = New-Object System.Drawing.FontFamily $fontName } catch { $fam = New-Object System.Drawing.FontFamily "Arial" }
    $fontSize = [float]($size * 0.60)
    $font = New-Object System.Drawing.Font $fam, $fontSize, ([System.Drawing.FontStyle]::Regular), ([System.Drawing.GraphicsUnit]::Pixel)

    $sf = New-Object System.Drawing.StringFormat
    $sf.Alignment = [System.Drawing.StringAlignment]::Center
    $sf.LineAlignment = [System.Drawing.StringAlignment]::Center
    $tr = New-Object System.Drawing.RectangleF 0, ([float]($size * 0.035)), $size, $size
    $tbr = New-Object System.Drawing.RectangleF 0, 0, $size, ($size * 0.82)
    $tb = New-Object System.Drawing.Drawing2D.LinearGradientBrush $tbr,
        ([System.Drawing.Color]::White), ([System.Drawing.Color]::FromArgb(255, 132, 208, 255)), 90
    $letter = [string][char]0x041A
    $g.DrawString($letter, $font, $tb, $tr, $sf)

    # orange 2D dot
    $ob = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(255, 250, 132, 48))
    $g.FillEllipse($ob, ($size * 0.735), ($size * 0.745), ($size * 0.165), ($size * 0.165))

    $bmp.Save("$env:TEMP\kmr_icon_$size.png", [System.Drawing.Imaging.ImageFormat]::Png)
    $g.Dispose(); $bmp.Dispose(); $path.Dispose()
    return "$env:TEMP\kmr_icon_$size.png"
}

$sizes = @(16, 24, 32, 48, 64, 128, 256)
$pngs = @()
foreach ($s in $sizes) { $pngs += (New-IconPng $s) }

$root = Split-Path -Parent $PSScriptRoot
$out = Join-Path $root "icon.ico"
$fs = [System.IO.File]::Create($out)
$bw = New-Object System.IO.BinaryWriter $fs
$bw.Write([UInt16]0); $bw.Write([UInt16]1); $bw.Write([UInt16]$sizes.Count)
$offset = 6 + 16 * $sizes.Count
$datas = @()
foreach ($s in $sizes) {
    $bytes = [System.IO.File]::ReadAllBytes("$env:TEMP\kmr_icon_$s.png")
    $datas += ,$bytes
    $w = if ($s -ge 256) { 0 } else { $s }
    $bw.Write([byte]$w); $bw.Write([byte]$w); $bw.Write([byte]0); $bw.Write([byte]0)
    $bw.Write([UInt16]1); $bw.Write([UInt16]32)
    $bw.Write([UInt32]$bytes.Length); $bw.Write([UInt32]$offset)
    $offset += $bytes.Length
}
foreach ($d in $datas) { $bw.Write($d) }
$bw.Flush(); $bw.Close(); $fs.Close()
"icon written: $out ($((Get-Item $out).Length) bytes)"