# Gera src/NoPeeking.App/Assets/app.ico (olho cortado, mesmo desenho do ícone da bandeja).
Add-Type -AssemblyName System.Drawing
$root = Split-Path $PSScriptRoot -Parent
$out = Join-Path $root 'src\NoPeeking.App\Assets\app.ico'
New-Item -ItemType Directory -Force (Split-Path $out) | Out-Null

$size = 256
$bmp = New-Object System.Drawing.Bitmap $size, $size
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.SmoothingMode = 'AntiAlias'
$g.Clear([System.Drawing.Color]::Transparent)

$bg = New-Object System.Drawing.Drawing2D.GraphicsPath
$r = 48
$bg.AddArc(0, 0, $r, $r, 180, 90); $bg.AddArc($size - $r, 0, $r, $r, 270, 90)
$bg.AddArc($size - $r, $size - $r, $r, $r, 0, 90); $bg.AddArc(0, $size - $r, $r, $r, 90, 90)
$bg.CloseFigure()
$g.FillPath((New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(0x20, 0x20, 0x20))), $bg)

$accent = [System.Drawing.Color]::FromArgb(0x9D, 0xB4, 0xFF)
$pen = New-Object System.Drawing.Pen $accent, 16
$g.DrawEllipse($pen, 36, 78, 184, 100)
$g.FillEllipse((New-Object System.Drawing.SolidBrush $accent), 98, 100, 60, 60)
$slash = New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(0xF3, 0xF3, 0xF3)), 16
$slash.StartCap = 'Round'; $slash.EndCap = 'Round'
$g.DrawLine($slash, 52, 212, 204, 44)
$g.Dispose()

$ms = New-Object System.IO.MemoryStream
$bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
$png = $ms.ToArray()

# ICO com uma única imagem PNG de 256x256
$fs = [System.IO.File]::Create($out)
$bw = New-Object System.IO.BinaryWriter $fs
$bw.Write([uint16]0); $bw.Write([uint16]1); $bw.Write([uint16]1)
$bw.Write([byte]0); $bw.Write([byte]0); $bw.Write([byte]0); $bw.Write([byte]0)
$bw.Write([uint16]1); $bw.Write([uint16]32)
$bw.Write([uint32]$png.Length); $bw.Write([uint32]22)
$bw.Write($png)
$bw.Close()
"Gerado: $out ($($png.Length) bytes de PNG)"
