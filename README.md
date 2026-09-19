# LayoutFixer

LayoutFixer is a small Windows tray app that fixes text typed in the wrong keyboard layout.

It is designed for everyday cases like typing a word in the wrong language, quickly converting selected text, and using custom transliteration rules without leaving your current app.

## Features

- Fixes mistyped text entered with the wrong keyboard layout
- Runs in the system tray
- Supports hotkeys for quick conversion
- Includes a transliterator window
- Supports custom transliteration mappings
- Can start automatically with Windows through the current user's `Run` registry key

## Requirements

- Windows
- PowerShell 5.1+
- .NET 8 Desktop Runtime x64 for running the published app
- .NET 8 SDK only for building from source; users running the release do not need the SDK

Each GitHub Release contains `LayoutFixer.exe` and `install-dotnet.ps1`. If the .NET 8 Desktop Runtime is missing, place the script next to the executable and run it. The script uses the official WinGet package when available and otherwise opens the official Microsoft download page. Install the Windows x64 **Desktop Runtime**, not the full SDK.

## Run

Build, enable per-user autostart, remove any legacy scheduled task, and launch:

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

Remove per-user autostart, clean up any legacy scheduled task, and optionally remove build output:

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

## Start with Windows

Use the checkable **Start with Windows** item in the tray menu (or Settings). LayoutFixer stores the quoted, full path to the current executable in:

```text
HKCU\Software\Microsoft\Windows\CurrentVersion\Run
```

The value name is `LayoutFixer`. This per-user registration does not require administrator rights, and Task Scheduler is no longer used. LayoutFixer considers autostart enabled only when the registered command matches its current executable path. If you move `LayoutFixer.exe`, enable **Start with Windows** again from the new location.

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
