# SoundBoard — one-key sound effects for Windows

[中文](README.md) | **English**

A tiny soundboard for Windows: one portable exe, no installer. Global hotkeys fire while any app is in front. The UI is fully owner-drawn, with dark / light / follow-system themes.

![Main window](screenshots/main_en.png)

## Features

- **Import & hotkeys**: wav / mp3 / flac / m4a / aac / wma / aiff — drag files in or use Import; one global hotkey per sound
- **Groups & layers**: a group swaps the whole hotkey set; sounds stack, stop one or stop all
- **Edit in the list**: click Length to cap play time, Hotkey to bind a key, Wheel to pick a slice; drag rows to reorder, filter with search
- **Radial wheel**: hold a key, push the cursor into a slice and release; 2–8 slices, adjustable diameter and opacity
- **Gamepad**: XInput controllers can open the wheel too — pick the button and either stick
- **Tray & window**: minimize to tray, choose what close does, run at login, stay on top
- **Theme & language**: dark / light / follow system; Chinese / English, applied after a restart
- **Accessibility**: Tab-focusable controls, full keyboard operation, names and values exposed to UI Automation

## Screenshots

The wheel: hold the key, move into a slice, release to play (blue = ready, red = "stop all"):

![Radial wheel](screenshots/wheel_en.png)

Every setting in one panel, with Chinese / English UI:

![Settings](screenshots/settings_en.png)

![Chinese UI](screenshots/main.png)

![Chinese settings](screenshots/settings.png)

While playing, the row highlights and its button becomes stop; light theme is the same UI with another palette:

![Playing state](screenshots/main_playing_en.png)

![Light UI](screenshots/main_light_en.png)

## Quick start

1. Double-click `SoundBoard_v1.5.8.exe` (or grab it from Releases); settings live in `soundboard.cfg` next to it
2. Click **Import** or drag files in, double-click a row to preview
3. Click a dashed **Not set** badge or a hotkey keycap → press F1 (F1–F12 or a Ctrl/Alt combo is recommended)
4. For the wheel: Settings → **Wheel key** → press a key you rarely use (default is hold Alt)

## Requirements

Windows 7 SP1 or later; .NET Framework 4.0+ (built into Windows 10/11); gamepads need system XInput.

## Known limitations

- A single-key hotkey swallows that key everywhere (bind `A` and you can't type "a") — prefer F1–F12 or a modifier combo
- If another program owns the hotkey, registration fails and the status bar names it
- The wheel reads the mouse position, so a fullscreen game that locks the cursor needs windowed / borderless mode
- Letter keys are recorded correctly even with a Chinese IME active

## How it's built

- C# / WinForms, all controls owner-drawn, no third-party UI library; design notes in [`DESIGN.md`](DESIGN.md) (Chinese)
- Audio via NAudio 1.8.5 embedded in the exe (layered playback + `AudioFileReader`), loaded from memory — that's why it's one file
- Hotkeys use `RegisterHotKey` with `MOD_NOREPEAT`; the wheel uses a `WH_KEYBOARD_LL` observer hook, a topmost non-activating window and a 35 ms poll
- Theming: one semantic color table with a dark and light value per key, remapped in place

## Building from source

```powershell
# needs NAudio.dll from the NAudio 1.8.5 NuGet package (lib/net35/NAudio.dll)
csc /target:winexe /optimize+ /codepage:65001 `
    /out:SoundBoard_v1.5.8.exe `
    /r:System.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll `
    /r:NAudio.dll /resource:NAudio.dll,NAudio.dll `
    SoundBoard.cs
```

`csc` lives at `C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe`; add `/win32icon:app.ico` for the icon. Output is a single ~624 KB exe.

## Config and data

Groups, paths, hotkeys, play-time limits, wheel settings, language and theme live in `soundboard.cfg` next to the exe — carry it along when moving machines (audio paths must stay valid). Don't commit it: it holds local paths. Full manual: [`使用说明.txt`](使用说明.txt) (Chinese).

## License

[MIT](LICENSE) © 2026 Tsao Zheng
