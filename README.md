# SysWidgetPro

**Slick, transparent, always-on desktop widgets for Windows — disk space, network speed, and CPU/memory, at a glance.**

Your desktop shouldn't need a Task Manager tab open just to check if you're about to run out of disk space, or whether that download is actually moving. SysWidgetPro drops beautiful, glanceable, glass-like widgets straight onto your desktop — no clutter, no chrome, just clean live data that looks like it belongs in Windows 11.

![SysWidgetPro screenshot](docs/screenshot.jpg)

## Why you'll like it

- 🪟 **Floats over everything, blends into nothing.** Widgets have no background box by default — text, bars, and sparklines render directly over your wallpaper. Flip on the optional acrylic glass panel if you want more contrast.
- 💽 **Disk Space** — every ready drive, free space, used space, total size, and a color-coded meter bar that turns red when a drive is nearly full.
- 📶 **Network Speed** — live upload/download throughput with auto-scaling sparkline graphs, so you can actually *see* the shape of your traffic, not just a number.
- 🧠 **CPU & Memory** — real-time CPU usage and RAM usage with animated meters and exact GB used/total.
- 🎨 **8 built-in themes** — Midnight Glass, Obsidian Dark, Nord Frost, Neon Cyber, Sunset Glow, Frosted Light, Mono Slate, and a fully **Transparent Glass** theme for the truly minimal look.
- 🔧 **Actually customizable** — per-widget refresh interval, global opacity slider, optional themed background panel, lock position, pin always-on-top, and more, all from a slick settings panel.
- ⌨️ **Ctrl+Shift+W "widget board"** — a global hotkey shows/hides every widget at once, giving you a personal widget-board experience even though Windows only allows Store-signed widgets into the real Win+W panel.
- 🖥️ **Lives in the tray** — no taskbar clutter, no extra windows to manage. Right-click any widget or the tray icon for full control.
- ⚡ **Native and lightweight** — built with WPF and Win32 interop (no Electron, no background browser engine), sipping CPU while it samples your system.

## Getting started

### Requirements
- Windows 10 (1809+) or Windows 11
- [.NET Desktop Runtime](https://dotnet.microsoft.com/download/dotnet) 8.0+ (or build from source with the .NET SDK)

### Run from source
```powershell
git clone https://github.com/the-administer/SysWidgetPro.git
cd SysWidgetPro
dotnet build
dotnet run --project src/SysWidgets
```

### Build a release
```powershell
dotnet publish src/SysWidgets -c Release -r win-x64 --self-contained false
```

## Using it

- **Drag** any widget by its header to reposition it — position is remembered.
- **Right-click** a widget for its menu: theme picker, lock position, always-on-top, opacity, hide, exit.
- **Tray icon** → toggle each widget, open **Settings...**, or exit the app.
- **Settings panel** → pick a theme, drag the global opacity slider, tune each widget's refresh interval, toggle the themed background panel, manage startup, and enable the Ctrl+Shift+W widget-board hotkey.

## Themes

| Theme | Vibe |
|---|---|
| Midnight Glass | Deep navy, soft blue accent — the default |
| Obsidian Dark | Neutral charcoal, minimal and quiet |
| Nord Frost | The beloved Nord palette |
| Neon Cyber | Magenta/cyan, high contrast |
| Sunset Glow | Warm oranges and corals |
| Frosted Light | Clean light mode |
| Mono Slate | Grayscale, understated |
| **Transparent Glass** | Barely-there acrylic — just the desktop, blurred |

## Contributing

Issues and pull requests are welcome. If you're adding a theme, drop a new `Themes/*.xaml` resource dictionary following the existing key set and register it in `ThemeManager`.

## Support this project

SysWidgetPro is free and open source. If it saved you a trip to Task Manager, consider buying me a coffee ☕:

[![Donate with PayPal](https://www.paypalobjects.com/en_US/i/btn/btn_donateCC_LG.gif)](https://www.paypal.com/donate/?business=sebastian.tari.m@gmail.com&currency_code=USD&item_name=Support+SysWidgetPro+development)

[![Donate with PayPal](docs/qrcode.png))

## License

MIT — see [LICENSE](LICENSE).
