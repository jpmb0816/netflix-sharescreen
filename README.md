# Netflix Share

A small Windows launcher that opens Netflix in its own app window so it shows up in Discord (and other) screenshares instead of a black screen.

## How it works

Netflix goes black in screenshares when the browser plays video through hardware acceleration. Netflix Share opens Netflix in a separate Chrome (or Edge) app window with hardware acceleration turned off, so the window can be captured normally. It uses its own browser profile, so your normal browser isn't affected.

## Requirements

- Windows 10/11
- Google Chrome (recommended) or Microsoft Edge

## Install

1. Download **`NetflixShare.zip`** from the latest [Release](../../releases/latest) and extract it.
2. Double-click **`install.bat`**.
3. Open **Netflix Share** from the Desktop or Start Menu and sign in to Netflix the first time.

**From source:** clone the repo and run `install.bat`. It builds the app with the C# compiler built into Windows, so nothing else needs to be installed.

## Use with Discord

- Share the **Netflix window**, not your whole screen. Discord only sends a window's audio when you share that window.
- Set the stream quality to the highest your Discord plan allows.

## Limitations

- Video is limited to about 720p. Netflix only streams HD/4K with hardware DRM, and that hardware DRM is what causes the black screen.
- If it's still black, open `chrome://settings/system` in the Netflix window, turn off **Use graphics acceleration when available**, and restart the app.

## Uninstall

Double-click **`uninstall.bat`**. To also sign out, delete `%LOCALAPPDATA%\NetflixShare`.

## Project files

| File | Purpose |
|---|---|
| `src/NetflixShare.cs` | Launcher source |
| `build.ps1` | Builds `NetflixShare.exe` and its icon |
| `install.ps1` | Installs/uninstalls the app and shortcuts |
| `install.bat` / `uninstall.bat` | Double-click wrappers |
