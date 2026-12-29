# MultiscreenSelector

A small Windows tray tool that moves any open window to the monitor, or the part of a monitor, you click.

![The panel: every open window, with one badge per monitor](docs/screenshots/panel.png)

It does nothing you could not already do with `Win`+arrow keys. It just makes it quicker and more obvious: instead of pressing a shortcut several times and watching where the window lands, you see every window and every destination at once, and you click the one you want.

## Why use it

- **Faster and more intuitive than `Win`+arrows.** Hold `Ctrl` and right-click a window's button on the taskbar: a small panel opens right above it, with one badge per monitor. Click a badge and the window is there.
- **Works on remote machines.** In a remote desktop session the `Win` key shortcuts are often caught by your local PC and never reach the remote one. A click on the tray icon always does.
- **Nothing to learn.** One panel, one click. The highlighted badge shows where each window is now.

## How it works

Open the panel in any of these ways:

| Action | Result |
| --- | --- |
| `Ctrl`+right-click a taskbar button | Panel for that window, right above the button |
| `Ctrl`+`Alt`+`Space` | Panel with all open windows |
| Left-click the tray icon | Panel with all open windows |

The panel lists every open window, minimized ones first. Each row has a numbered badge for every monitor:

- Click a number to move the window to that monitor. Its size and position are kept in proportion, and a maximized window stays maximized.
- Click the highlighted badge to simply bring the window to the front.
- `Esc`, or a click anywhere else, closes the panel.

`Ctrl`+right-click on a taskbar button shows only that window:

![The panel opened from a taskbar button: one row, for that window](docs/screenshots/taskbar-button.png)

### Monitor areas

Right-click the tray icon and choose, for each monitor, how to split it into areas:

![The tray menu: each monitor has its own split setting](docs/screenshots/split-menu.png)

- **Intero**: no split
- **Due affiancate**: two areas side by side
- **Due sovrapposte**: two areas, one above the other
- **Quattro**: four quarters

![The four split modes and the names of their areas](docs/screenshots/split-modes.png)

A split monitor gets extra badges (`1a`, `1b`, `1c`, `1d`…). Click one and the window is resized to fill that area exactly.

![The panel with monitor 1 split in two and monitor 2 split in four](docs/screenshots/areas.png)

The same menu has **Avvia con Windows**, to start the tool when you sign in.

## Requirements

- Windows 10 or 11, 64-bit
- [.NET 9 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/9.0) (the installer tells you if it is missing and offers to download it)

## Install

Download `MultiscreenSelector-Setup-1.0.0.exe` from the [Releases](../../releases) page and run it. It installs for the current user only and does not ask for administrator rights. Uninstall it from *Apps & features*.

## Antivirus notice

To recognise `Ctrl`+right-click on the taskbar, the tool watches mouse clicks system-wide, and it moves and resizes windows that belong to other programs. Some antivirus products treat this as suspicious and may warn about the app or block it. Neither the installer nor the app is digitally signed, so Windows SmartScreen may show a warning as well.

The tool collects no data, makes no network connections, and does not record keystrokes or mouse movement. It only saves its own settings (`%AppData%\MultiscreenSelector\settings.json`) and, if you turn it on, the entry that starts it with Windows.

## Known limits

- The interface is in Italian.
- Developed and tested on Windows 10. The `Ctrl`+right-click gesture depends on how the Windows 10 taskbar is built and has not been tested on Windows 11; the hotkey and the tray icon do not depend on it.
- Windows of programs running as administrator cannot be moved: Windows does not allow it.
- `AltGr` counts as `Ctrl`+`Alt`, so `AltGr`+`Space` also opens the panel.

## Build from source

Requires the .NET 9 SDK.

```
dotnet test
dotnet publish src/MultiscreenSelector -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -o publish
```

To build the installer, install [Inno Setup 6](https://jrsoftware.org/isinfo.php) and run:

```
ISCC.exe installer\MultiscreenSelector.iss
```

The installer is written to `dist`.

## License

[MIT](LICENSE). The software is provided as is, without warranty of any kind.
