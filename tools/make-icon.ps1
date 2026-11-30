param(
    [string]$OutputFile = ""
)

Add-Type -AssemblyName System.Drawing

$root = Split-Path -Parent $PSScriptRoot
if ([string]::IsNullOrWhiteSpace($OutputFile)) {
    $OutputFile = Join-Path $root "icon.ico"
}

function New-IconBitmap([int]$size) {
    $bmp = New-Object System.Drawing.Bitmap($size, $size, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.Clear([System.Drawing.Color]::Transparent)

    $margin = [Math]::Max(1, [int]($size * 0.03))
    $radius = [Math]::Max(2, [int]($size * 0.2))
    $d = $radius * 2
    $path = New-Object System.Drawing.Drawing2D.GraphicsPath
    $path.AddArc($margin, $margin, $d, $d, 180, 90)
    $path.AddArc($size - $margin - $d, $margin, $d, $d, 270, 90)
    $path.AddArc($size - $margin - $d, $size - $margin - $d, $d, $d, 0, 90)
    $path.AddArc($margin, $size - $margin - $d, $d, $d, 90, 90)
    $path.CloseFigure()

    $bg = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 28, 36, 50))
    $g.FillPath($bg, $path)

    $white = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::White)
    $dark = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 28, 36, 50))
    $accent = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 0, 174, 255))

    $unit = [Math]::Max(1, [int](($size * 0.72) / 12))
    $finder = $unit * 7
    $offset = [int](($size - ($finder * 2 + $unit)) / 2)

    function Draw-Finder([int]$x, [int]$y) {
        $g.FillRectangle($white, $x, $y, $finder, $finder)
        $g.FillRectangle($dark, $x + $unit, $y + $unit, $unit * 5, $unit * 5)
        $g.FillRectangle($white, $x + $unit * 2, $y + $unit * 2, $unit * 3, $unit * 3)
    }

    Draw-Finder $offset $offset
    Draw-Finder ($offset + $finder + $unit) $offset
    Draw-Finder $offset ($offset + $finder + $unit)

    $g.FillRectangle($accent, $offset + $finder + $unit, $offset + $finder + $unit, $unit * 3, $unit * 3)
    $g.FillRectangle($white, $offset + $finder + $unit, $offset + $finder + $unit + $unit * 4, $unit * 2, $unit * 2)
    $g.FillRectangle($white, $offset + $finder + $unit + $unit * 4, $offset + $finder + $unit + $unit * 2, $unit * 2, $unit * 2)

    $g.Dispose()
    $bg.Dispose()
    $white.Dispose()
    $dark.Dispose()
    $accent.Dispose()
    $path.Dispose()
    return $bmp
}

$sizes = @(16, 24, 32, 48, 64, 128, 256)
$images = @()

foreach ($size in $sizes) {
    $bmp = New-IconBitmap $size
    $stream = New-Object System.IO.MemoryStream
    $bmp.Save($stream, [System.Drawing.Imaging.ImageFormat]::Png)
    $images += , @($size, $stream.ToArray())
    $stream.Dispose()
    $bmp.Dispose()
}

$out = New-Object System.IO.MemoryStream
$writer = New-Object System.IO.BinaryWriter($out)

$writer.Write([UInt16]0)
$writer.Write([UInt16]1)
$writer.Write([UInt16]$images.Count)

$offset = 6 + 16 * $images.Count
foreach ($image in $images) {
    $size = $image[0]
    $data = $image[1]
    $dimension = if ($size -ge 256) { 0 } else { $size }
    $writer.Write([byte]$dimension)
    $writer.Write([byte]$dimension)
    $writer.Write([byte]0)
    $writer.Write([byte]0)
    $writer.Write([UInt16]1)
    $writer.Write([UInt16]32)
    $writer.Write([UInt32]$data.Length)
    $writer.Write([UInt32]$offset)
    $offset += $data.Length
}

foreach ($image in $images) {
    $writer.Write([byte[]]$image[1])
}

$writer.Flush()
[System.IO.File]::WriteAllBytes($OutputFile, $out.ToArray())
$writer.Dispose()
$out.Dispose()

Write-Output "Icon written: $OutputFile"
