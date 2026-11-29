# Builds dist\NetflixShare-Setup.exe. Uses only tools built into Windows.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$root = $PSScriptRoot
$gen = "$root\src\gen"; New-Item -ItemType Directory -Force $gen | Out-Null

function New-RoundRect($x, $y, $w, $h, $r) {
    $p = New-Object Drawing.Drawing2D.GraphicsPath; $d = $r * 2
    $p.AddArc($x, $y, $d, $d, 180, 90); $p.AddArc($x + $w - $d, $y, $d, $d, 270, 90)
    $p.AddArc($x + $w - $d, $y + $h - $d, $d, $d, 0, 90); $p.AddArc($x, $y + $h - $d, $d, $d, 90, 90)
    $p.CloseFigure(); $p
}
function Pts([float[]]$v) { [Drawing.PointF[]]$(for ($i = 0; $i -lt $v.Count; $i += 2) { New-Object Drawing.PointF $v[$i], $v[$i + 1] }) }

# Original app icon: red gradient tile with a screen and play symbol. Drawn on a 256 grid, scaled to $size.
function New-Logo([int]$size) {
    $bmp = New-Object Drawing.Bitmap $size, $size
    $g = [Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = 'AntiAlias'; $g.PixelOffsetMode = 'HighQuality'
    $g.ScaleTransform($size / 256, $size / 256)

    $tile = New-RoundRect 0 0 255 255 56
    $grad = New-Object Drawing.Drawing2D.LinearGradientBrush (New-Object Drawing.Point 0, 0), (New-Object Drawing.Point 256, 256), `
        ([Drawing.Color]::FromArgb(246, 38, 48)), ([Drawing.Color]::FromArgb(140, 4, 12))
    $g.FillPath($grad, $tile)

    $white = [Drawing.Color]::White
    $pen = New-Object Drawing.Pen $white, 16; $pen.LineJoin = 'Round'
    $g.DrawPath($pen, (New-RoundRect 44 58 168 116 20))                                     # screen
    $wb = New-Object Drawing.SolidBrush $white
    $g.FillPath($wb, (New-RoundRect 116 172 24 22 4))                                        # neck
    $g.FillPath($wb, (New-RoundRect 84 190 88 16 8))                                         # base
    $g.FillPolygon($wb, (Pts 112,92, 112,140, 152,116))                                      # play
    $g.Dispose(); $bmp
}

# logo.png for the in-app logo, icon.ico (multi-size) for the exe
$b = New-Logo 256; $b.Save("$gen\logo.png", [Drawing.Imaging.ImageFormat]::Png); $b.Dispose()
$sizes = 256, 64, 48, 32, 24, 16
$pngs = foreach ($s in $sizes) {
    $b = New-Logo $s; $ms = New-Object IO.MemoryStream
    $b.Save($ms, [Drawing.Imaging.ImageFormat]::Png); $b.Dispose(); , $ms.ToArray()
}
$fs = [IO.File]::Create("$gen\icon.ico"); $w = New-Object IO.BinaryWriter $fs
$w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]$sizes.Count)
$off = 6 + 16 * $sizes.Count
for ($i = 0; $i -lt $sizes.Count; $i++) {
    $w.Write([byte]($sizes[$i] % 256)); $w.Write([byte]($sizes[$i] % 256)); $w.Write([byte]0); $w.Write([byte]0)
    $w.Write([uint16]1); $w.Write([uint16]32); $w.Write([uint32]$pngs[$i].Length); $w.Write([uint32]$off)
    $off += $pngs[$i].Length
}
foreach ($p in $pngs) { $w.Write($p) }
$w.Close()

# Compile app, then the installer with the app embedded
$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$dist = "$root\dist"; New-Item -ItemType Directory -Force $dist | Out-Null
$app = "$env:TEMP\NetflixShare-app.exe"
$refs = '/r:System.Windows.Forms.dll', '/r:System.Drawing.dll', '/r:System.Core.dll', '/r:Microsoft.CSharp.dll'
$common = @("/win32icon:$gen\icon.ico", "/resource:$gen\logo.png,logo.png") + $refs
$shared = "$root\src\AppInfo.cs", "$root\src\Ui.cs"
& $csc /nologo /target:winexe /out:"$app" $common "$root\src\NetflixShare.cs" $shared
if ($LASTEXITCODE -ne 0) { throw "App build failed" }
& $csc /nologo /target:winexe /out:"$dist\NetflixShare-Setup.exe" "/resource:$app,app.exe" $common "$root\src\Setup.cs" $shared
if ($LASTEXITCODE -ne 0) { throw "Setup build failed" }
Remove-Item $app
"Built: $dist\NetflixShare-Setup.exe"
