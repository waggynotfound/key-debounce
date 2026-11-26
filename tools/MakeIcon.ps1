# Regenerate assets/KeyDebounce.ico using Windows PowerShell and System.Drawing.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

function New-Frame([int]$size) {
    $bmp = [Drawing.Bitmap]::new($size, $size)
    $g = [Drawing.Graphics]::FromImage($bmp)
    $petrol = [Drawing.SolidBrush]::new([Drawing.ColorTranslator]::FromHtml('#194E68'))
    $paper = [Drawing.SolidBrush]::new([Drawing.ColorTranslator]::FromHtml('#EFF4F7'))
    $pulse = [Drawing.Pen]::new($paper, 1.5)
    $path = [Drawing.Drawing2D.GraphicsPath]::new()
    $stream = [IO.MemoryStream]::new()
    $out = [IO.BinaryWriter]::new($stream)
    try {
        $g.SmoothingMode = 'AntiAlias'
        $g.ScaleTransform($size / 16.0, $size / 16.0)
        # Slightly sloping sides and a bright lower bevel read as a key at 16px.
        $path.AddBezier(2.5,3.5, 2.6,2.7, 3,2.5, 4,2.5)
        $path.AddLine(4,2.5, 12,2.5)
        $path.AddBezier(12,2.5, 13,2.5, 13.4,2.7, 13.5,3.5)
        $path.AddLine(13.5,3.5, 15,12)
        $path.AddBezier(15,12, 15.2,13, 14.5,14, 13.5,14)
        $path.AddLine(13.5,14, 2.5,14)
        $path.AddBezier(2.5,14, 1.5,14, 0.8,13, 1,12)
        $path.CloseFigure()
        $g.FillPath($petrol, $path)
        $points = [Drawing.PointF[]]@([Drawing.PointF]::new(3.6,8.5), [Drawing.PointF]::new(6.5,8.5), [Drawing.PointF]::new(6.5,5.25), [Drawing.PointF]::new(9.5,5.25), [Drawing.PointF]::new(9.5,8.5), [Drawing.PointF]::new(12.4,8.5))
        $g.DrawLines($pulse, $points)
        $g.FillRectangle($paper, [single]3.5, [single]11.5, [single]9, [single]0.85)
        $g.Flush()
        # 32-bit bottom-up DIB plus a padded monochrome transparency mask.
        $maskStride = 4 * [int][Math]::Ceiling($size / 32.0)
        foreach ($v in @(40,$size,(2*$size))) { $out.Write([int]$v) }
        $out.Write([uint16]1); $out.Write([uint16]32)
        foreach ($v in @(0,($size*$size*4),0,0,0,0)) { $out.Write([int]$v) }
        $mask = [byte[]]::new($maskStride * $size)
        for ($row=0; $row -lt $size; $row++) {
            for ($x=0; $x -lt $size; $x++) {
                $c = $bmp.GetPixel($x, ($size-1-$row))
                $out.Write([int]$c.ToArgb())
                if ($c.A -eq 0) {
                    $i = $row*$maskStride + ($x -shr 3)
                    $mask[$i] = $mask[$i] -bor (128 -shr ($x % 8))
                }
            }
        }
        $out.Write($mask); $out.Flush()
        return ,$stream.ToArray()
    } finally {
        $out.Dispose(); $stream.Dispose(); $path.Dispose(); $pulse.Dispose()
        $paper.Dispose(); $petrol.Dispose(); $g.Dispose(); $bmp.Dispose()
    }
}

$sizes = @(16, 24, 32, 48, 64)
$frames = @{}
foreach ($s in $sizes) { $frames[$s] = New-Frame $s }
$assets = Join-Path (Split-Path $PSScriptRoot -Parent) 'assets'
[void][IO.Directory]::CreateDirectory($assets)
$file = Join-Path $assets 'KeyDebounce.ico'
$writer = [IO.BinaryWriter]::new([IO.File]::Create($file))
try {
    $writer.Write([uint16]0); $writer.Write([uint16]1); $writer.Write([uint16]$sizes.Count)
    $offset = 6 + 16*$sizes.Count
    foreach ($s in $sizes) {
        $writer.Write([byte]$s); $writer.Write([byte]$s); $writer.Write([uint16]0)
        $writer.Write([uint16]1); $writer.Write([uint16]32)
        $writer.Write([int]$frames[$s].Length); $writer.Write([int]$offset)
        $offset += $frames[$s].Length
    }
    foreach ($s in $sizes) { $writer.Write([byte[]]$frames[$s]) }
} finally { $writer.Dispose() }
Write-Output $file
