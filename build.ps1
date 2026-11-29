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

# Original app icon: dark tile, red screen with play button, green screen-share badge.
# Drawn on a 256 grid, scaled to $size.
function New-Logo([int]$size) {
    $bmp = New-Object Drawing.Bitmap $size, $size
    $g = [Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = 'AntiAlias'; $g.PixelOffsetMode = 'HighQuality'
    $g.ScaleTransform($size / 256, $size / 256)
    function C($r, $gg, $b) { [Drawing.Color]::FromArgb($r, $gg, $b) }
    function Grad($c1, $c2, $x1, $y1, $x2, $y2) {
        New-Object Drawing.Drawing2D.LinearGradientBrush (New-Object Drawing.Point $x1, $y1), (New-Object Drawing.Point $x2, $y2), $c1, $c2
    }

    $tileColor = C 22 22 22
    $g.FillPath((Grad (C 44 44 44) (C 12 12 12) 0 0 0 256), (New-RoundRect 0 0 255 255 56))   # tile

    $g.FillPath((Grad (C 246 40 50) (C 160 6 16) 0 40 0 170), (New-RoundRect 32 46 168 118 18)) # screen
    $red = New-Object Drawing.SolidBrush (C 190 8 18)
    $g.FillPath($red, (New-RoundRect 104 162 24 20 3))                                          # neck
    $g.FillPath($red, (New-RoundRect 74 178 84 16 8))                                           # base
    $g.FillPolygon([Drawing.Brushes]::White, (Pts 98,76, 98,134, 146,105))                      # play

    # screen-share badge: green circle with an upward arrow
    $g.FillEllipse((New-Object Drawing.SolidBrush $tileColor), 136, 136, 116, 116)              # cut-out ring
    $g.FillEllipse((Grad (C 52 211 110) (C 20 150 70) 0 146 0 242), 146, 146, 96, 96)
    $w = [Drawing.Brushes]::White
    $g.FillPolygon($w, (Pts 194,160, 222,190, 166,190))                                         # arrow head
    $g.FillPath($w, (New-RoundRect 185 186 18 40 5))                                            # arrow shaft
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
