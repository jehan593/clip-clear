# clip-clear

A tiny Windows tray app that clears the current clipboard in one click.

- **Left-click** the clipboard icon to clear copied text, images or files. A green check briefly confirms success.
- **Right-click** to see the current status, clear the clipboard, configure history clearing or startup, or exit.
- **Blue** means the clipboard has content. **Gray** means it is empty. Hover or right-click for a labeled preview of quoted text, a web link, the first file name and file count, or image dimensions when available. Previews are limited to 50 characters. Sensitive copied text can appear here. Previews stay in memory and are never saved to disk by clip-clear.

**Also clear history** uses the Windows history clear operation, which preserves pinned items. Enable **Include pinned items** to also remove remaining entries individually and verify that the list is empty.

Both options default to off. The pinned preference is remembered but inactive while history clearing is off. Changing a setting never clears anything or enables Windows history. If history is unavailable, the tooltip briefly indicates it. The app does not manage third-party clipboard tools or guarantee removal on other devices.

## Build

On Windows 10 version 1809 or later, with the .NET SDK and .NET Framework 4.8 Developer Pack installed, run

```powershell
dotnet publish -c Release -o publish
.\publish\clip-clear.exe
```

The executable runs without installation. To build the per-user installer, compile `installer/clip-clear.iss` with Inno Setup 6 after publishing. The manual Release workflow also builds and uploads the installer to GitHub Releases.
