# LayoutFixer

LayoutFixer is a small Windows tray app that fixes text typed in the wrong keyboard layout.

It is designed for everyday cases like typing a word in the wrong language, quickly converting selected text, and using custom transliteration rules without leaving your current app.

## Features

- Fixes mistyped text entered with the wrong keyboard layout
- Runs in the system tray
- Supports hotkeys for quick conversion
- Includes a transliterator window
- Supports custom transliteration mappings
- Can start automatically with Windows through Task Scheduler

## Requirements

- Windows
- PowerShell 5.1+
- .NET 8 SDK for building
- .NET 8 Desktop Runtime for running the published app

## Run

Build, install autostart, and launch:

```powershell
.\install.ps1
```

Start an existing published build:

```powershell
.\start.ps1
```

Stop the app:

```powershell
.\stop.ps1
```

Uninstall scheduled autostart and optionally remove build output:

```powershell
.\uninstall.ps1
```

If PowerShell blocks local scripts, unblock them once:

```powershell
Get-ChildItem .\*.ps1 | Unblock-File
```

## Build Manually

```powershell
dotnet publish -c Release -p:PublishSingleFile=true -p:DebugType=none -r win-x64 --self-contained false -o .\publish_single
```

## Configuration

- `settings.json` stores app settings
- `transliteration.json` stores transliteration layouts and mappings

Published builds use files from the `publish_single` folder.

## Icon

You can generate a multi-size `.ico` file from any PNG with:

```powershell
.\make-icon.ps1 .\LF2.png .\app.ico
```

Default icon sizes:

- `16x16`
- `32x32`
- `48x48`
- `256x256`
