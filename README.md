# Mouse Battery

A tiny Windows 10/11 tray app that shows your Bluetooth mouse's battery level.

- **Tray icon:** a mouse outline whose fill drains with the battery: green, then amber at 30% or less, red at 15% or less.
- **Hover:** device name, exact percentage and when it was last checked.
- **Left-click:** check again now.
- **Right-click:** refresh, low-battery alert level, choose device, start with Windows, exit.
- **Alerts:** one Windows notification when the battery drops to the alert level (20% by default) and a last one at 10%. Alerts re-arm once the battery is charged or replaced.
- Checks every 5 minutes. Uses .NET Framework 4.8, which ships with Windows, so there is nothing to install.

## Does my mouse work with it?

It reads the same battery value Windows shows in **Settings → Bluetooth & devices**. If a percentage appears there, this app can show it. If it doesn't, try removing and re-pairing the mouse.

## Install

1. Download `MouseBattery.exe` from the [latest release](../../releases/latest).
2. Put it somewhere permanent (e.g. `%LOCALAPPDATA%\MouseBattery\`) and run it.
3. Windows may show a SmartScreen warning because the file isn't code-signed: choose **More info → Run anyway**.

"Start with Windows" is on by default; turn it off from the right-click menu. Settings live in `HKCU\Software\MouseBattery`.

## Updates

From version 1.1.0 on, Mouse Battery updates itself. A little after it starts (and once a day), it checks GitHub
for a newer release; if there is one, a note pops up by the clock. Click the note, or **Update to …** in the tray
menu, and it swaps in the new version and restarts. **Check for updates** in the tray menu checks right away.

If the .exe is somewhere only administrators can change, such as `C:\Program Files`, Windows asks once for
administrator permission during each update.

## Uninstall

Right-click the tray icon, untick **Start with Windows**, choose **Exit**, then delete the .exe. Optionally delete the registry key `HKCU\Software\MouseBattery`.

## Build

```
dotnet build MouseBattery.csproj -c Release
```

Output: `bin/Release/net48/MouseBattery.exe`. A new `<Version>` in `MouseBattery.csproj` pushed to `main` is built on GitHub Actions and published as a release.
