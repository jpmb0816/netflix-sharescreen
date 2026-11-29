# Netflix Share

A small Windows app that opens Netflix in its own window so it shows up in Discord (and other) screenshares instead of a black screen.

## How it works

Netflix goes black in screenshares when the browser plays video through hardware acceleration. Netflix Share opens Netflix in a standalone Chrome (or Edge) app window with hardware acceleration turned off, so the window can be captured normally. It uses its own browser profile, so your normal browser is not affected.

## Requirements

- Windows 10 or 11
- Google Chrome (recommended) or Microsoft Edge

## Install

1. Download **`NetflixShare-Setup.exe`** from the latest [Release](../../releases/latest).
2. Run it and click **Install**. No admin rights are needed.
3. Open **Netflix Share** from the Desktop or Start Menu. The launcher shows the version, release date and GitHub link. Click **Open Netflix** (or press Enter) and sign in to Netflix the first time.

Running the installer again when Netflix Share is already installed opens a maintenance page where you choose:
- **Repair**: reinstall the same version (fixes missing files or shortcuts)
- **Update**: when the installed version is older
- **Replace**: when the installed version is newer
- **Uninstall**

The same page opens from **Settings → Apps → Netflix Share → Modify**. Your Netflix login is kept when repairing or updating.

If Windows SmartScreen warns about an unrecognized app, click **More info → Run anyway**. This happens because the installer is not code-signed.

The installer:
- installs to `%LOCALAPPDATA%\Programs\NetflixShare`
- adds a Start Menu shortcut and an optional Desktop shortcut
- registers the app in **Settings → Apps → Installed apps**

## Uninstall

Use any of these:
- **Settings → Apps → Installed apps → Netflix Share → Uninstall**
- Run `NetflixShare-Setup.exe` again and choose **Uninstall**
- Run `Uninstall.exe` in `%LOCALAPPDATA%\Programs\NetflixShare`

You'll be asked whether to also delete your saved Netflix login.

## Use with Discord

- Share the **Netflix Share window**, not your whole screen. Discord only sends a window's audio when you share that window.
- Set the stream quality to the highest your Discord plan allows.

## Limitations

- Video is limited to about 720p. Netflix only streams HD/4K with hardware DRM, and that hardware DRM is what causes the black screen.
- If it's still black, open `chrome://settings/system` in the Netflix window, turn off **Use graphics acceleration when available**, and restart the app.
- If a shortcut or the installer still shows an old icon after updating, Windows is showing a cached icon. Sign out and back in, or run `ie4uinit.exe -show`.

## Silent install (optional)

```
NetflixShare-Setup.exe /quiet
"%LOCALAPPDATA%\Programs\NetflixShare\Uninstall.exe" /uninstall /quiet
```

## Build from source

Run in PowerShell:

```
powershell -ExecutionPolicy Bypass -File build.ps1
```

This creates `dist\NetflixShare-Setup.exe` using the C# compiler built into Windows, so nothing needs to be installed.

| File | Purpose |
|---|---|
| `src/AppInfo.cs` | App name, version, release date and GitHub link (update for each release) |
| `src/NetflixShare.cs` | The app: launcher window that opens Netflix |
| `src/Setup.cs` | Installer and uninstaller (the app is embedded inside it) |
| `src/Ui.cs` | Shared modern dark UI (window, buttons, toggles, progress bar) |
| `build.ps1` | Draws the app icon, builds the app and the installer |

## Version

Current version: **1.4.2**, released **November 30, 2026**.
