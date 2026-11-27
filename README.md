<p align="center">
  <img src="docs/screenshots/piensa-logo.png" alt="Piensa Logo" width="96"/>
</p>

<h1 align="center">Piensa</h1>

<p align="center">
  <strong>macOS-style centered keyboard language switcher for Windows 11 — built natively with C# / .NET 8.</strong><br/>
  ປ່ຽນພາສາ · เปลี่ยนภาษา · Switch input languages effortlessly with bundled modern Lao, Thai & Latin typography.
</p>

<p align="center">
  <img src="docs/screenshots/hud-dark.png" alt="Piensa Vertical Apple-Style HUD (Dark)" width="320"/>
  &nbsp;&nbsp;&nbsp;
  <img src="docs/screenshots/hud-light.png" alt="Piensa Vertical Apple-Style HUD (Light)" width="320"/>
</p>

<p align="center">
  <img src="docs/screenshots/hud-horizontal-dark.png" alt="Piensa Horizontal Strip Mode (Dark)" width="500"/>
  &nbsp;&nbsp;
  <img src="docs/screenshots/caret-pill-dark.png" alt="Piensa Caret-Following Pill" height="36"/>
</p>

---

## Why Piensa?

On Windows 11, switching keyboard languages either happens silently with zero visual feedback (`Alt+Shift` / `` ` ``) or pops up in a narrow strip docked to the far right edge (`Win+Space`). Piensa puts a crisp, centered, macOS-inspired switcher right where your eyes already are — plus a sleek floating pill right next to your typing caret — without ever stealing focus.

## Features

- **Centered Windows 11 HUD:** Non-activating (`WS_EX_NOACTIVATE`), 120fps sliding selection pill, Vertical (Apple-style) or Horizontal layouts, Light & Dark mode synced with Windows 11, and 5 Accent themes.
- **Floating Caret Pill (macOS Sonoma Style):** Tiny glowing language capsule (`LA · ລາວ`, `TH · ไทย`, `EN`) floats right beside your text cursor across Win32 apps, Chromium/VS Code, and Windows 11 Notepad (toggleable in Languages tab).
- **Administrator & Silent Logon Startup:** Requests Administrator privileges (`requireAdministrator`) so switching works seamlessly even inside elevated apps like Task Manager and Admin Terminal, with Task Scheduler integration (`HighestAvailable`) for UAC-free startup at logon.
- **Bundled Studio Typography:** Ships with **Plus Jakarta Sans**, **IBM Plex Sans Thai**, and **Noto Sans Lao** (Regular–Bold) embedded inside the binary so Lao (`ລາວ`) and Thai (`ไทย`) look modern, crisp, and geometric on every Windows PC.
- **Dual-Mode MRU Switching:**
  - **Quick Tap:** Instantly toggles between your 2 most recently used languages.
  - **Hold / Rapid Repeat:** Step through all enabled layouts left-to-right (press `Esc` to cancel during modifier hold).
- **Smart Caps Lock (Mac Feel):**
  - **Short tap (`< 0.35s`):** Switches keyboard language without toggling Caps Lock.
  - **Hold (`≥ 0.35s`):** Toggles real Caps Lock normally with a subtle `CAPS ON` / `CAPS OFF` HUD indicator.
- **Interactive Live HUD Stage & Customizable Shortcuts:** One-click presets (`Caps Lock`, `` ` ``, `Ctrl + Space`, `Alt + Shift`), a **Custom Shortcut** key recorder with lockout protection, and an interactive preview stage inside Settings.
- **Trilingual Settings, About & Tray UI:** Live-switchable between **ລາວ (Lao)**, **ไทย (Thai)**, and **English** with zero restart, plus a dedicated **About & Credits** tab.

<p align="center">
  <img src="docs/screenshots/settings-dark.png" alt="Piensa HUD & Shortcut Tab (Dark)" width="420"/>
  &nbsp;&nbsp;
  <img src="docs/screenshots/settings-languages-dark.png" alt="Piensa Languages & System Tab (Dark)" width="420"/>
</p>

<p align="center">
  <img src="docs/screenshots/settings-thai-light.png" alt="Piensa Settings (Thai Light)" width="420"/>
  &nbsp;&nbsp;
  <img src="docs/screenshots/about-dark.png" alt="Piensa About & Credits" width="420"/>
</p>

---

## Download & Run

1. Download **`Piensa.exe`** from the [Releases](../../releases) page (standalone single-file build — zero runtime dependencies required).
2. Double-click `Piensa.exe` and accept the Windows Administrator prompt — Piensa opens its fixed-frame studio window so you can test the **Live HUD**, **Floating Caret Pill**, and pick your shortcut, then runs quietly in your system tray.
3. Optional: enable **Start with Windows** in the `Languages` tab to register a silent elevated Task Scheduler logon task (zero UAC prompt on boot).

---

## Build & Test from Source

Requires [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) on Windows 10/11:

```powershell
# Run unit tests (MRU engine, Smart Caps Lock, layout catalog, localization, settings)
dotnet test -c Release

# Build and run
dotnet run --project src/Piensa.App/Piensa.App.csproj -c Release

# Publish standalone single-file executable
dotnet publish src/Piensa.App/Piensa.App.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -o dist/portable
```

## Architecture & Credits

- **`src/Piensa.Core`** (`net8.0`): Pure, platform-agnostic state machines (`LanguageSwitcherEngine`, `SmartCapsLockController`), `LayoutCatalog`, `ShortcutBinding` validation, atomic JSON `SettingsStore`, and EN/TH/LA `LocalizationService`.
- **`src/Piensa.App`** (`net8.0-windows`): Frameless WPF Studio UI, bespoke `PiensaLogoMark`, bundled Google Fonts (SIL OFL 1.1: **Plus Jakarta Sans**, **IBM Plex Sans Thai**, **Noto Sans Lao**), `WH_KEYBOARD_LL` global hook, `WM_INPUTLANGCHANGEREQUEST` + UWP `CoreWindow` layout switching, system tray controller, and single-instance IPC pipe.
- **`tests/Piensa.Core.Tests`** (`net8.0`, xUnit): Unit test suite covering MRU switching, Caps Lock repeat storms, shortcut lockout guards, resilient settings fallback, and trilingual key parity.

Created by **Onemanbuild** · Licensed under [MIT](LICENSE).
