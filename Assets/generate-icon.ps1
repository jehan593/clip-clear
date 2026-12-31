Add-Type -AssemblyName System.Drawing

# Desktop icon: Nord0 rounded square with a Nord9 (primary accent) clipboard glyph when populated, Nord3 when empty.
$bgColor = [System.Drawing.Color]::FromArgb(255, 0x2E, 0x34, 0x40)   # nord0

function New-RoundedRectPath([single]$x, [single]$y, [single]$w, [single]$h, [single]$radius) {
    $path = New-Object System.Drawing.Drawing2D.GraphicsPath
    $d = $radius * 2
    $path.AddArc($x, $y, $d, $d, 180, 90)
    $path.AddArc($x + $w - $d, $y, $d, $d, 270, 90)
    $path.AddArc($x + $w - $d, $y + $h - $d, $d, $d, 0, 90)
    $path.AddArc($x, $y + $h - $d, $d, $d, 90, 90)
    $path.CloseFigure()
    return $path
}

function New-IconBitmap([int]$size, [System.Drawing.Color]$fgColor, [string]$state) {
    $bmp = New-Object System.Drawing.Bitmap $size, $size, ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.Clear([System.Drawing.Color]::Transparent)

    # Rounded-square background (~22% corner radius), matching dnsw's squircle look — the canvas
    # outside it stays fully transparent so the tray/taskbar's own background shows through.
    $bgBrush = New-Object System.Drawing.SolidBrush $bgColor
    $bgPath = New-RoundedRectPath 0 0 $size $size ($size * 0.22)
    $g.FillPath($bgBrush, $bgPath)
    $bgPath.Dispose()

    $g.ScaleTransform($size / 108.0, $size / 108.0)
    $brush = New-Object System.Drawing.SolidBrush $fgColor
    $body = New-RoundedRectPath 22 20 64 74 9
    $inside = New-RoundedRectPath 31 29 46 56 3
    $clip = New-RoundedRectPath 39 13 30 22 5
    $g.FillPath($brush, $body)
    $g.FillPath($bgBrush, $inside)
    $g.FillPath($brush, $clip)
    if ($state -eq "full") {
        $g.FillRectangle($brush, 39, 47, 30, 8)
        $g.FillRectangle($brush, 39, 63, 21, 8)
    } elseif ($state -eq "cleared") {
        $pen = New-Object Drawing.Pen $fgColor, 8
        $g.DrawLines($pen, [Drawing.Point[]]@([Drawing.Point]::new(38,57),[Drawing.Point]::new(50,69),[Drawing.Point]::new(70,46)))
        $pen.Dispose()
    }
    $body.Dispose()
    $inside.Dispose()
    $clip.Dispose()
    $bgBrush.Dispose()
    $brush.Dispose()
    $g.Dispose()
    return $bmp
}

function Write-Ico([string]$path, [System.Drawing.Color]$fgColor, [string]$state) {
    $sizes = @(16, 32, 48, 256)
    $pngBytesBySize = @{}
    foreach ($s in $sizes) {
        $bmp = New-IconBitmap $s $fgColor $state
        $ms = New-Object System.IO.MemoryStream
        $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
        $pngBytesBySize[$s] = $ms.ToArray()
        $bmp.Dispose()
    }

    $out = New-Object System.IO.MemoryStream
    $bw = New-Object System.IO.BinaryWriter $out
    $bw.Write([UInt16]0)
    $bw.Write([UInt16]1)
    $bw.Write([UInt16]$sizes.Count)

    $headerSize = 6 + (16 * $sizes.Count)
    $offset = $headerSize
    foreach ($s in $sizes) {
        $data = $pngBytesBySize[$s]
        $dim = if ($s -ge 256) { 0 } else { $s }
        $bw.Write([Byte]$dim)
        $bw.Write([Byte]$dim)
        $bw.Write([Byte]0)
        $bw.Write([Byte]0)
        $bw.Write([UInt16]1)
        $bw.Write([UInt16]32)
        $bw.Write([UInt32]$data.Length)
        $bw.Write([UInt32]$offset)
        $offset += $data.Length
    }
    foreach ($s in $sizes) {
        $bw.Write($pngBytesBySize[$s])
    }
    $bw.Flush()
    [System.IO.File]::WriteAllBytes($path, $out.ToArray())
    Write-Output "Wrote $path"
}

Write-Ico "$PSScriptRoot\app.ico" ([System.Drawing.Color]::FromArgb(255, 0x81, 0xA1, 0xC1)) "full"   # nord9
Write-Ico "$PSScriptRoot\app-off.ico" ([System.Drawing.Color]::FromArgb(255, 0x4C, 0x56, 0x6A)) "empty"  # nord3
Write-Ico "$PSScriptRoot\cleared.ico" ([System.Drawing.Color]::FromArgb(255, 0xA3, 0xBE, 0x8C)) "cleared"
