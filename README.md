# FREE WOLF F75 Software for Windows: RGB, Battery Saver and Macros

**F75 Studio is a free, open-source program for the FREE WOLF F75 mechanical keyboard on Windows 10 and 11.** Change the color of each key, choose lighting effects, save battery and adjust response time without the original driver software running in the background.

**[⬇ Download F75 Studio for Windows](https://github.com/Anglersondev/F75-Suite-Free-Wolf/releases/latest)** · [Battery](#save-battery-on-the-free-wolf-f75) · [Compatibility](#compatibility) · [FAQ](#frequently-asked-questions)

![F75 Studio on Windows showing the FREE WOLF F75 keyboard colors, battery level and power use](docs/images/free-wolf-f75-software-windows.png)

[![Windows build](https://github.com/Anglersondev/F75-Suite-Free-Wolf/actions/workflows/windows.yml/badge.svg?branch=main)](https://github.com/Anglersondev/F75-Suite-Free-Wolf/actions/workflows/windows.yml) [![MIT license](https://img.shields.io/badge/license-MIT-blue)](LICENSE)

> **Unofficial project.** Not affiliated with, endorsed by, or supported by FREE WOLF or the keyboard's manufacturer. The names are used only to say which keyboard this software works with. It contains no code, images or files from the original software.

## What it does

- **Per-key RGB:** color palette, hex codes, multi-select, ready-made looks, undo and brightness
- **20 lighting effects** with speed, direction and color, plus two experimental modes
- **Battery saver:** three one-click modes and a check of what still uses power when the keyboard is idle
- **Response time and sleep:** three response levels and four sleep settings
- **Macros:** record a sequence and send it to a key *(experimental)*
- **Profiles:** save your setup to a file and load it on another PC
- **Light on your PC:** it sends your settings and quits. In a test on a Windows PC, the idle window used no measurable CPU
- **No installation needed** if you use the portable version. English and Brazilian Portuguese interface

## Save battery on the FREE WOLF F75

![Battery saver modes and sleep time for the FREE WOLF F75](docs/images/free-wolf-f75-battery-saver.png)

| Mode | Key lights | Sleeps after |
| --- | --- | --- |
| **Maximum saving** | Off | 2 minutes |
| **Balanced** | Dimmed | 2 minutes |
| **My settings** | Your colors or effect | Your choice |

Your colors are kept when you switch modes. The keyboard handles sleep itself, so F75 Studio can stay closed.

Two minutes is the shortest sleep time in the known protocol. A sleeping keyboard still uses a little power so a keypress can wake it; for zero use, turn it off at its switch. On the keyboard we tested, turning the key lights off also turns the side light bar off. With the key lights on, the bar stays on in its own color, and no way to turn off only the bar is known.

## Change the RGB colors of each key

![Per-key RGB color editor for the FREE WOLF F75 keyboard](docs/images/free-wolf-f75-rgb-per-key.png)

1. Connect the keyboard **with a USB data cable** and close the original software.
2. Open **Per-key colors**, pick a color and click the keys.
3. Click **Apply colors to keyboard**.

## Download and install

Get the latest version from **[Releases](https://github.com/Anglersondev/F75-Suite-Free-Wolf/releases/latest)**:

| File | Use |
| --- | --- |
| `F75-Studio-Setup-1.0.exe` | Installer. No administrator account needed |
| `F75-Studio-Portable-1.0.zip` | Portable. Unzip and open `F75 Studio.exe` |

The files are not code-signed, so Windows may show *"Windows protected your PC"*. Click **More info → Run anyway**, or build it yourself.

## Compatibility

| Item | Status |
| --- | --- |
| Windows | Windows 10 and 11, 64-bit, with .NET Framework 4.8 (included in Windows) |
| Keyboard | FREE WOLF F75 with USB ID `1A2C:A073`. Other keyboards sold as "F75" can use different controllers and are unverified |
| Confirmed on a real F75 | USB connection, battery reading and per-key RGB |
| Still needs physical testing | Effects, sleep, response time, macros, and whether settings survive turning the keyboard off |

To check your keyboard, connect the cable and run `F75 Diagnostics.exe --diagnose`, included in the portable version.

## Frequently asked questions

### Is this the official FREE WOLF F75 driver?

No. It is an independent program that talks to the keyboard over standard USB HID. It does not install a driver.

### How do I change the FREE WOLF F75 key colors?

Connect the USB cable, open **Per-key colors**, click the keys and apply. The program does not need to stay open afterwards.

### How do I make the FREE WOLF F75 battery last longer?

Choose **Maximum saving**. It turns the key lights off and sets sleep to 2 minutes, the shortest time the keyboard accepts.

### Does it work over Bluetooth or the 2.4 GHz receiver?

Settings are sent over USB only. The 2.4 GHz receiver can be asked for connection and battery status.

### Will my settings stay after I turn the keyboard off?

That depends on the keyboard and is not confirmed yet. Turn it off and on with the program closed to check yours.

### Is there a Mac or Linux version?

No. The project focuses on Windows.

### Are macros safe to rely on?

They are experimental. Start with a harmless sequence on a key you rarely use.

## For developers

```powershell
powershell -ExecutionPolicy Bypass -File .\windows\source\build.ps1   # uses the C# compiler included in Windows
& '.\windows\F75 Diagnostics.exe' --self-test                          # offline checks
.\windows\tests\golden.ps1                                             # compares USB packets with the reference
```

For the installer, compile `windows\source\installer.iss` with Inno Setup 6. To publish, run **Publish release** in the Actions tab.

The app is C# and WPF. It uses 64-byte HID reports that start with `AA 55 CC 33`; commands and confidence levels are in the [protocol notes](windows/PROTOCOLO.md) (Portuguese). Only understood commands are sent. See the [changelog](CHANGELOG.md) for what is new and the [Portuguese guide](windows/LEIA-ME.md) for a page-by-page manual.

Bug reports and tests on a real F75 are welcome in [Issues](https://github.com/Anglersondev/F75-Suite-Free-Wolf/issues). Please include your Windows version and what you saw.

## License

[MIT](LICENSE) © 2026 Anglersondev. FREE WOLF is a trademark of its respective owner.
