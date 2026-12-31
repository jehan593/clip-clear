# clip-clear

A tiny Windows tray app that clears the current clipboard in one click.

- **Left-click** the clipboard icon to clear copied text, images or files. A blue information icon briefly confirms success.
- **Right-click** for Clear clipboard, Start with Windows and Exit.

Clearing removes the current paste contents. It leaves Win+V history, pinned items and third-party clipboard managers alone. The app never reads or saves clipboard contents.

## Build

With the .NET SDK and .NET Framework 4.8 Developer Pack installed, run

```powershell
dotnet publish -c Release -o publish
.\publish\clip-clear.exe
```

The executable runs without installation. To build the per-user installer, compile `installer/clip-clear.iss` with Inno Setup 6 after publishing. The manual Release workflow also builds and uploads the installer to GitHub Releases.
