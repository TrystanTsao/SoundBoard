# SoundBoard — one-key sound effects for Windows

[中文](README.md) | **English**

A tiny desktop soundboard: a fully owner-drawn studio-deck UI (dark / light / follow system), a single portable exe, no installer. Pin your sounds to global hotkeys and fire them with one key — it keeps working while a game, voice chat or streaming software is in the foreground.

![Main window](screenshots/main_en.png)

## Features

- **Import local audio**: wav / mp3 / flac / m4a / aac / wma / aiff — use the Import button or just drag files into the window
- **Edit right in the list**: click the Length cell to cap play time, click the Hotkey keycap to bind a key, click the Wheel cell to pick a slice; drag rows to reorder, and filter by name with the search box
- **Per-sound global hotkey**: works system-wide, regardless of which app has focus
- **Groups**: keep separate sets for different situations (game sounds, voice lines, …); switching a group switches the whole set of sounds and hotkeys
- **Play several at once**: sounds layer over each other without cutting in; stop any single sound, or stop everything with one key
- **Play-time limit**: cap a sound at N seconds and it stops itself — handy for looping memes
- **Radial wheel**: hold a key, a wheel pops up, push the cursor into a slice and release to play it. 2–8 slices, adjustable diameter and opacity; each sound can be pinned to a specific slice, and the "Stop all" slice can be left out entirely
- **Gamepad**: an XInput controller can open the wheel too — pick the button, choose left or right stick for slice selection
- **Tray & window**: minimize to the tray so it doesn't take a taskbar slot; choose whether the close button minimizes or exits; optional run-at-login and always-on-top
- **UI**: a fully owner-drawn studio deck with layered cards, semantic color, one type scale and a consistent vector icon set. Each row starts with a circular play/stop button; row controls only surface on hover
- **Dark / light / follow system**: pick one in Settings and it applies instantly; on Auto the app follows the Windows light/dark setting and re-themes itself when the system theme changes (title bar, context menu, tray menu and wheel included)
- **Accessibility & keyboard**: primary controls are Tab-focusable with visible focus rings; buttons, groups, the sound list, switches and sliders all work from the keyboard; Windows UI Automation exposes named buttons, slider values and switch states
- **Chinese / English UI**: choose 中文 or English in Settings, then restart; the whole interface (buttons, menus, status bar, wheel labels, dialogs) switches over. Your imported sound names and group names stay as they are

## Screenshots

Hold the wheel key, move into a slice, then release to play (the blue slice is ready to play; the red slice silences every sound):

![Radial wheel](screenshots/wheel_en.png)

Every setting lives in one place:

![Settings](screenshots/settings_en.png)

The interface switches between Chinese and English (Settings → Language, pick one, then restart):

![Chinese UI](screenshots/main.png)

![Chinese settings](screenshots/settings.png)

While a sound is playing, that row lights up and its play button turns into a stop button. If Windows animations are disabled, the interface stays static:

![Playing state](screenshots/main_playing_en.png)

Light theme (Settings → Theme → Light) — the same UI with a different palette, not a separate build:

![Light UI](screenshots/main_light_en.png)

## Quick start

1. Double-click `SoundBoard_v1.5.8.exe` (or grab it from Releases). Portable — settings are stored next to the exe in `soundboard.cfg`; older builds still work if you want to roll back
2. Click **Import** (or drag audio files into the window); double-click a row to preview it
3. Click a dashed **Not set** badge or an existing hotkey keycap in the list → press F1 (F1–F12 or a Ctrl/Alt combo is recommended)
4. For the wheel: open **Settings** → click the **Wheel key** field → press a key you rarely use (default is hold Alt)

## Requirements

- Windows 7 SP1 or later
- .NET Framework 4.0+ (built into Windows 10/11 — nothing to install)
- Gamepad support relies on the system XInput libraries (xinput1_4 / 1_3 / 9_1_0 — any one of them)

## Known limitations

- A single-key hotkey swallows that key everywhere (bind it to `A` and you can no longer type "a") — prefer F1–F12 or a modifier combo
- If another program already owns a hotkey, registration fails and the status bar names the offender
- The wheel reads the mouse position, so a fullscreen game that locks the cursor requires windowed / borderless mode
- Letter keys are recorded correctly even with a Chinese IME active (this case is handled explicitly)

## How it's built

- C# / WinForms with owner-drawn controls — no third-party UI library
- Redesigned with the Apple HIG review-and-improvement approach: semantic roles, a clear type scale, grouped surfaces, visible focus and explicit state feedback. Contrast measurements, trade-offs and test notes are in [`DESIGN.md`](DESIGN.md) (Chinese)
- Audio via NAudio 1.8.5 (`WaveOutEvent` for layered playback + `AudioFileReader`), embedded into the exe as a resource and loaded from memory, which is why the app ships as a single file
- Global hotkeys through `RegisterHotKey` with `MOD_NOREPEAT`
- The wheel uses a `WH_KEYBOARD_LL` hook that only observes (never blocks), a topmost non-activating window, and a 35 ms poll of which slice the cursor is over
- Theming: one semantic color table holds a dark and a light value per key; switching maps every window and control back onto the new table instead of rebuilding the UI
- Output is a single ~624 KB exe

## Building from source

```powershell
# 1. Get NAudio.dll from the NAudio 1.8.5 NuGet package (lib/net35/NAudio.dll)
# 2. Compile with the csc that ships with Windows — Visual Studio is not required
csc /target:winexe /optimize+ /codepage:65001 `
    /out:SoundBoard_v1.5.8.exe `
    /r:System.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll `
    /r:NAudio.dll /resource:NAudio.dll,NAudio.dll `
    SoundBoard.cs
```

(`csc` usually lives at `C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe`; add `/win32icon:app.ico` to attach an icon.)

## Config and data

- Groups, sound paths, hotkeys, play-time limits, wheel settings, UI language and theme are stored in `soundboard.cfg` next to the exe
- To move to another machine, carry that file along (the audio paths must still be valid)
- **Do not commit `soundboard.cfg`** — it contains your local file paths

The full manual (Chinese, 13 sections, including theme/language in the settings panel plus wheel and gamepad troubleshooting) is in [`使用说明.txt`](使用说明.txt).

## License

[MIT](LICENSE) © 2026 Tsao Zheng
