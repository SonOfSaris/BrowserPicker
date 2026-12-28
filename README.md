# Browser Picker

Acts as the default browser on Windows 10 and 11. Each time you click a link, it asks which browser and user to open it with.

<img src="docs/picker.png" width="400" alt="The picker window: the link at the top, then Google Chrome twice with different users, Microsoft Edge and Mozilla Firefox">

## Install

1. Download `BrowserPicker.exe` from the [latest release](https://github.com/SonOfSaris/BrowserPicker/releases/latest), or [build it yourself](#build).
2. Run it and press **Install**. It copies itself to `%LOCALAPPDATA%\Programs\Browser Picker` and adds a Start menu shortcut. No admin rights needed.
3. A Windows settings page opens. On Windows 10, set **Web browser** to **Browser Picker**. On Windows 11, press **Set default**. Windows only lets you do this step yourself.

The exe is not code-signed, so Windows may warn about an unknown publisher the first time you run it. It has been tested on Windows 10. Windows 11 should work the same way but is untested.

To update, run the newer exe and press **Update**.

To remove it, use **Uninstall** in its settings window or in Windows "Apps & features".

## Use

| Action | How |
| --- | --- |
| Open the link | Click a row, press 1 to 9, or use the arrow keys and Enter |
| Copy the link instead | **Copy link** or Ctrl+C |
| Cancel | Esc |
| Hide or reorder browsers | **Settings**, or open Browser Picker from the Start menu |

New browsers and users show up by themselves, at the end of the list.

## What it detects

- Every browser registered with Windows, except Internet Explorer. Some browsers from the Microsoft Store do not register this way and will not show up.
- Users in Chromium browsers (Chrome, Edge, Brave, Vivaldi and others), read from the browser's `Local State` file.
- Users in Firefox and browsers built on it, read from `profiles.ini` and from the newer `Profile Groups` database.

It only reads these files. Its own settings are in `%APPDATA%\Browser Picker\browsers.txt`. It never connects to the internet.

## Build

Needs the .NET SDK and the .NET Framework 4.7.1 targeting pack. The result is a single exe that needs nothing else installed.

```powershell
dotnet build -c Release
```

The exe ends up in `bin\Release\net471`.

## License

[MIT](LICENSE)
