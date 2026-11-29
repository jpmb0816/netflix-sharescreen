# Netflix Share

Windows app that opens Netflix in its own window so it shows up in Discord screenshares instead of a black screen.

It works by opening Netflix in a separate Chrome (or Edge) window with hardware acceleration turned off. Your normal browser isn't affected.

**Requires:** Windows 10/11 and Google Chrome (recommended) or Microsoft Edge.

## Install

1. Download **`NetflixShare-Setup.exe`** from the latest [Release](../../releases/latest) and run it. No admin rights are needed.
2. Open **Netflix Share** from the Start Menu, click **Open Netflix**, and sign in.

If SmartScreen warns about the app, click **More info → Run anyway**. The installer isn't code-signed.

Running the installer again lets you **Repair**, **Update** or **Uninstall**.

## Uninstall

**Settings → Apps → Installed apps → Netflix Share → Uninstall**

## Using it with Discord

- Share the **Netflix Share window**, not your whole screen, so audio is included.
- Video is limited to about 720p. Higher quality requires hardware DRM, and that's what causes the black screen.
- Still black? Open `chrome://settings/system` in the Netflix window, turn off **Use graphics acceleration when available**, and restart the app.

## Build from source

```
powershell -ExecutionPolicy Bypass -File build.ps1
```

This creates `dist\NetflixShare-Setup.exe` using the C# compiler built into Windows. The version and release date are set in `src/AppInfo.cs`.
