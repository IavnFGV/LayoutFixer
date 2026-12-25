<p align="center"><img src="docs/images/flower.png" alt="" height="200"></p>
<h1 align="center">Busy Iris</h1>
<p align="center"><a href="README.md">Русский</a> · <b>English</b></p>

Fixes text typed in the wrong keyboard layout: `ghbdtn` becomes “привет”. A program for Windows that lives as an icon near the clock. It was called LayoutFixer, then Pocket Iris; the file of the installer keeps that name.

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/images/en/hint-dark.png">
  <img src="docs/images/en/hint-light.png" alt="The selected word ghbdtn becomes “привет”, with a hint of Busy Iris beside it" width="792">
</picture>

## How to use it

Press `Ctrl+Alt+F8`. Busy Iris corrects the text and switches the layout, and a hint shows the result. This is what it corrects:

1. **The selected text**, right in its place. The clipboard is not changed.
2. **What you typed last**, if nothing is selected: everything since the layout was last switched. Another press turns it back. For this the program has to remember what you type, so it asks you first: the menu near the clock → “Remember what I type…”.
3. **The text in the clipboard**, if there is neither. The program asks first: `Enter` corrects it, `Esc` leaves it alone. Then paste the corrected text with `Ctrl+V`.

Capital letters and punctuation are corrected too: `Ghbdtn? rfr ltkf&` becomes “Привет, как дела?”. Signs inside numbers stay: 3,14 and 10:30.

Where it cannot correct in place:
- Not every program tells what is selected in it. In a terminal the selection cannot be replaced; the second way helps there.
- In programs that run as administrator Busy Iris may be unable to type.
- If a program adds text by itself, for example closes brackets, the second way may erase the wrong number of letters.

A click on the icon near the clock opens the menu, a double click the window of the program. The menu has a window **“Correct by hand”**: type on the left and see the corrected text on the right.

![The window for correcting by hand](docs/images/en/text.png)

## Installation

Download `PocketIris-…-win-x64-setup.exe` from [Releases](https://github.com/IavnFGV/pocket-iris/releases) and run it. It needs Windows 10 or 11 (x64), no administrator rights, and .NET is already inside.

If you have LayoutFixer 0.6, close it: only one program can own the key combination. If the old program started together with Windows, Busy Iris takes over its combination, table of letters and autostart. Otherwise put its files `settings.json` and `transliteration.json` into `%LOCALAPPDATA%\LayoutFixer` before the first start.

## Settings

![Settings](docs/images/en/settings.png)

- **Correction:** the key combination, the hint near the corrected word, starting with Windows.
- **Typed text:** remembering what you type and how much of it, from 50 to 500 letters.
- **Look:** light or dark, colors, language (English, Russian), animation. The language changes at once, in open windows too. At the bottom is **“Restore the settings”**: all settings become as after the first start, your table of letters stays.

Under the mouse the icon of a section gathers into an iris, a rainbow runs along its petals, and it becomes itself again.

In the **table of letters** a row holds the letters of one key in different layouts. The text is corrected by this table. Russian, English and Ukrainian are there from the start; you can change the letters or add a layout of your own. Busy Iris can switch Windows to the layouts `ru`, `en` and `uk`; for others it corrects the text and turns on the next layout.

![Table of letters](docs/images/en/table.png)

The settings and the table are in `%LOCALAPPDATA%\LayoutFixer`. They stay when the program is updated or removed. If the file of the settings or of the table gets spoiled, or the settings are of a newer version, Busy Iris opens with the usual ones and keeps the spoiled file beside: `settings.broken-1.json` or `transliteration.broken-1.json`. The section “Table of letters” tells about the table.

The cross only hides the window, and the text in “Correct by hand” stays while Busy Iris works. “Exit” in the menu near the clock ends the program.

## Updates, feedback and your texts

- **Update:** the program shows the installed version, the new one and what has changed, with a button to update. It asks GitHub for the list of versions and nothing else: after the start, once a day and when you open this page. Its own checks can be turned off there. It downloads and installs only when you press the button.
- **Write to the developer:** a message is sent only when you press the button, and you see everything in it first. If it cannot be sent, an archive is saved to the disk.
- **What you type** is remembered only if you agreed: the last letters, in memory, until `Enter`, a click, an arrow key or another window. A password you type stays in memory until then too. It is off by default.
- **Texts** are not saved and not sent anywhere. The journal holds only the time, the length of the text and the layout. LayoutFixer 0.6 wrote the texts themselves to `layoutfixer.log` in the user's folder; you can delete that file in the section “Correction”.

## Why Iris

In Greek myths Iris is the goddess of the rainbow and the messenger of the gods, she carried words between heaven and earth. In Greek *iris* is both the rainbow and the flower. The program carries words between two worlds too, only these are keyboard layouts. Its hero is the yellow heart of the flower: it becomes a text cursor, passes along the word and corrects it.

Busy Iris grows in the [Busy Garden](https://github.com/IavnFGV/busy-garden). Behind my grandmother's little fence grew both flowers and cucumbers. It is the same here: small programs that I have grown for myself, and every one of them is busy.

## Development

You need the .NET SDK 10. The common look, motion, updates and feedback come from Busy Garden, which is a submodule.

```powershell
git clone --recurse-submodules https://github.com/IavnFGV/pocket-iris
dotnet test tests/LayoutFixer.Tests
dotnet run --project src/LayoutFixer -- --demo          # its own settings, no key combination
dotnet run --project src/LayoutFixer -- --shot pictures # pictures of the windows for the README
./package.ps1 -Fast                                     # a trial installer in dist
```

GitHub checks every push: tests, building the installer, installing, updating, removing and the use of the processor at rest. The memory at rest is watched for ten minutes before a release and when started by hand: Actions → CI. A release is started by hand: Actions → Release.

The licence is [AGPL-3.0](LICENSE). Libraries of others are listed in [THIRD-PARTY.md](THIRD-PARTY.md).
