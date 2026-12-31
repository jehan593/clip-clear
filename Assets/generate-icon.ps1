Add-Type -AssemblyName System.Drawing
$bitmap = New-Object System.Drawing.Bitmap 32,32
$graphics = [Drawing.Graphics]::FromImage($bitmap)
$graphics.SmoothingMode = 'AntiAlias'
$graphics.FillRectangle([Drawing.Brushes]::AliceBlue,4,5,24,26)
$graphics.FillRectangle([Drawing.Brushes]::MidnightBlue,7,8,18,20)
$graphics.FillRectangle([Drawing.Brushes]::SkyBlue,10,1,12,8)
$pen = New-Object Drawing.Pen ([Drawing.Color]::SkyBlue),3
$graphics.DrawLine($pen,11,13,21,23)
$graphics.DrawLine($pen,21,13,11,23)
$stream = [IO.File]::Create("$PSScriptRoot/app.ico")
[Drawing.Icon]::FromHandle($bitmap.GetHicon()).Save($stream)
$stream.Dispose()
$pen.Dispose()
$graphics.Dispose()
$bitmap.Dispose()
