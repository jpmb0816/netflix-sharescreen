# Netflix Share installer: builds the app, installs it, adds Desktop + Start Menu shortcuts.
param([switch]$Uninstall)
$ErrorActionPreference = 'Stop'
$dest  = "$env:LOCALAPPDATA\Programs\NetflixShare"
$links = @("$env:USERPROFILE\Desktop\Netflix Share.lnk",
           "$env:APPDATA\Microsoft\Windows\Start Menu\Programs\Netflix Share.lnk")

if ($Uninstall) {
    $links | Where-Object { Test-Path $_ } | Remove-Item -Force
    if (Test-Path $dest) { Remove-Item $dest -Recurse -Force }
    "Netflix Share uninstalled. (Login profile kept at $env:LOCALAPPDATA\NetflixShare - delete it to sign out.)"
    return
}

if (Test-Path "$PSScriptRoot\build.ps1") { & "$PSScriptRoot\build.ps1" }
if (-not (Test-Path "$PSScriptRoot\NetflixShare.exe")) { throw "NetflixShare.exe not found." }
New-Item -ItemType Directory -Force $dest | Out-Null
Copy-Item "$PSScriptRoot\NetflixShare.exe" $dest -Force

$sh = New-Object -ComObject WScript.Shell
foreach ($l in $links) {
    $s = $sh.CreateShortcut($l)
    $s.TargetPath = "$dest\NetflixShare.exe"
    $s.IconLocation = "$dest\NetflixShare.exe,0"
    $s.Save()
}
"Installed to $dest. Launch 'Netflix Share' from the Desktop or Start Menu."
