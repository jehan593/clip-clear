# clip-clear

A tiny Windows tray app that clears the current clipboard in one click.

- **Left-click** the clipboard icon to clear copied text, images or files. A green check briefly confirms success.
- **Right-click** to see the current status, clear the clipboard, configure history clearing or startup, or exit.
- **Blue** means the clipboard has content. **Gray** means it is empty. Hover or right-click for a one-line preview of up to 50 characters, the first file name and file count, or an image label. Sensitive copied text can appear here. Previews stay in memory and are never saved to disk by clip-clear.

**Also clear history (including pinned)** is off by default. Enable it in the right-click menu to include Windows clipboard history on each clear. The choice persists across launches. Toggling it never clears anything or enables Windows history.

With the option on, clip-clear requests a history clear, tries to delete remaining entries individually and checks the list again. If history is disabled or removal cannot be verified, the tooltip briefly indicates that history is unavailable. It does not inspect history item contents, manage third-party clipboard tools or guarantee removal on other devices.

## Build

On Windows 10 version 1809 or later, with the .NET SDK and .NET Framework 4.8 Developer Pack installed, run

```powershell
dotnet publish -c Release -o publish
.\publish\clip-clear.exe
```

The executable runs without installation. To build the per-user installer, compile `installer/clip-clear.iss` with Inno Setup 6 after publishing. The manual Release workflow also builds and uploads the installer to GitHub Releases.
