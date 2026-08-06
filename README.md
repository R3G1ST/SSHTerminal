# SSH Terminal

Modern SSH terminal for Windows with cyber-themed dark UI.

## Features

- **Tabbed sessions** - Multiple SSH connections in tabs
- **Quick Connect** - Connect directly from the toolbar
- **Connection profiles** - Save and manage your servers
- **SFTP browser** - Upload/download files with GUI
- **Dark cyber theme** - Green-on-black terminal aesthetic
- **Custom title bar** - Frameless window with custom controls
- **Command history** - Up/Down arrows navigate history
- **Keyboard shortcuts** - Ctrl+C, Ctrl+V, Ctrl+L, etc.
- **Settings** - Font, shell, terminal size configuration

## Requirements

- Windows 10/11 (x64)
- .NET 8 Runtime (included in self-contained build)

## Build

```bash
dotnet publish -c Release -r win-x64 --self-contained true /p:PublishSingleFile=true
```

## Installer

NSIS installer available in releases.

## Tech Stack

- C# / WPF (.NET 8)
- SSH.NET
- NSIS Installer

## License

MIT
