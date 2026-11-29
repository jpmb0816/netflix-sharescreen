# Builds NetflixShare.exe with a red "N" icon. No installs needed.
Add-Type -AssemblyName System.Drawing
$root = $PSScriptRoot
$ico = "$root\src\icon.ico"

# Draw 256x256 PNG icon
$bmp = New-Object System.Drawing.Bitmap 256, 256
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.SmoothingMode = 'AntiAlias'; $g.TextRenderingHint = 'AntiAliasGridFit'
$g.Clear([System.Drawing.Color]::FromArgb(20, 20, 20))
$font = New-Object System.Drawing.Font('Arial Black', 150, [System.Drawing.FontStyle]::Bold, 'Pixel')
$sf = New-Object System.Drawing.StringFormat; $sf.Alignment = 'Center'; $sf.LineAlignment = 'Center'
$brush = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(229, 9, 20))
$g.DrawString('N', $font, $brush, (New-Object System.Drawing.RectangleF 0, 8, 256, 256), $sf)
$ms = New-Object System.IO.MemoryStream
$bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png); $png = $ms.ToArray()
$g.Dispose(); $bmp.Dispose()

# Wrap PNG in ICO container
$fs = [System.IO.File]::Create($ico); $w = New-Object System.IO.BinaryWriter $fs
$w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]1)
$w.Write([byte]0); $w.Write([byte]0); $w.Write([byte]0); $w.Write([byte]0)
$w.Write([uint16]1); $w.Write([uint16]32); $w.Write([uint32]$png.Length); $w.Write([uint32]22)
$w.Write($png); $w.Close()

# Compile
$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$dist = "$root\dist"; New-Item -ItemType Directory -Force $dist | Out-Null
$app = "$env:TEMP\NetflixShare-app.exe"
$refs = '/r:System.Windows.Forms.dll', '/r:System.Drawing.dll', '/r:System.Core.dll', '/r:Microsoft.CSharp.dll'
$shared = "$root\src\AppInfo.cs", "$root\src\Ui.cs"
& $csc /nologo /target:winexe /win32icon:"$ico" /out:"$app" $refs "$root\src\NetflixShare.cs" $shared
if ($LASTEXITCODE -ne 0) { throw "App build failed" }
& $csc /nologo /target:winexe /win32icon:"$ico" /out:"$dist\NetflixShare-Setup.exe" /resource:"$app",app.exe `
    $refs "$root\src\Setup.cs" $shared
if ($LASTEXITCODE -ne 0) { throw "Setup build failed" }
Remove-Item $app
"Built: $dist\NetflixShare-Setup.exe"
