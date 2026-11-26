# Piensa

**macOS-style centered keyboard language switcher for Windows 11 — built natively with C# / .NET 8.**

Piensa (*เปลี่ยนภาษา / ປ່ຽນພາສາ*) brings a fast, non-activating, centered language HUD to Windows 11 with **Smart Caps Lock**, **MRU (Most Recently Used) switching**, and native **Lao (`ລາວ`) · Thai (`ไทย`) · English · Chinese (`中文`)** polish.

<p align="center">
  <img src="docs/screenshots/hud-dark.png" alt="Piensa Centered HUD (Dark)" width="520"/>
</p>

<p align="center">
  <img src="docs/screenshots/hud-light.png" alt="Piensa Centered HUD (Light)" width="520"/>
</p>

---

## Why Piensa?

On Windows 11, switching keyboard languages either happens silently with zero visual feedback (`Alt+Shift` / `` ` ``) or pops up in a narrow strip docked to the far right edge (`Win+Space`). Piensa puts a crisp, centered, macOS-inspired switcher right where your eyes already are — without ever stealing focus from your browser, editor, chat app, or game.

## Features

- **Centered Windows 11 HUD:** Non-activating (`WS_EX_NOACTIVATE`), DPI-aware monitor centering, Light & Dark mode synced automatically with Windows 11.
- **Dual-Mode MRU Switching:**
  - **Quick Tap:** Instantly toggles between your 2 most recently used languages.
  - **Hold / Rapid Repeat:** Step through all enabled layouts left-to-right (press `Esc` to cancel during modifier hold).
- **Smart Caps Lock (Mac Feel):**
  - **Short tap (`< 0.35s`):** Switches keyboard language without toggling Caps Lock.
  - **Hold (`≥ 0.35s`):** Toggles real Caps Lock normally with a subtle `CAPS ON` / `CAPS OFF` HUD indicator.
- **Customizable Shortcuts:** One-click presets (`Caps Lock`, `` ` ``, `Ctrl + Space`, `Alt + Shift`) plus a **Custom Shortcut** key recorder with lockout protection.
- **Dynamic Layout Detection + Filter:** Automatically reads all keyboard layouts installed in Windows (with bespoke badges for `LA ລາວ`, `TH ไทย`, `EN English`, `ZH 中文`, `JA 日本語`, `KO 한국어`, plus universal ISO fallback) and lets you toggle which ones participate in the cycle.
- **Trilingual Settings & Tray UI:** Live-switchable between **ລາວ (Lao)**, **ไทย (Thai)**, and **English** with zero restart.

<p align="center">
  <img src="docs/screenshots/settings-dark.png" alt="Piensa Settings (Dark)" width="420"/>
  &nbsp;&nbsp;
  <img src="docs/screenshots/settings-thai-light.png" alt="Piensa Settings (Thai Light)" width="420"/>
</p>

---

## Download & Run

1. Download **`Piensa-win-x64-standalone.exe`** from the [Releases](../../releases) page (zero runtime dependencies required).
2. Double-click `Piensa.exe` — it opens Settings once so you can click **▶ Preview HUD** and choose your shortcut, then lives quietly in your system tray.
3. Optional: enable **Start with Windows** inside Settings.

> **Note on Elevated (Admin) Windows:** Piensa runs in standard user mode without UAC elevation prompts. Due to Windows UIPI security boundaries, elevated apps such as Task Manager or Administrator Terminal receive `Win+Space` directly from Windows rather than user-mode keyboard hooks.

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

## Architecture

- **`src/Piensa.Core`** (`net8.0`): Pure, platform-agnostic state machines (`LanguageSwitcherEngine`, `SmartCapsLockController`), `LayoutCatalog`, `ShortcutBinding` validation, atomic JSON `SettingsStore`, and EN/TH/LA `LocalizationService`.
- **`src/Piensa.App`** (`net8.0-windows`): WPF Fluent HUD & Settings UI, `WH_KEYBOARD_LL` global hook, `WM_INPUTLANGCHANGEREQUEST` + UWP `CoreWindow` layout switching, Windows 11 DWM Mica/Dark mode integration, system tray controller, and single-instance IPC pipe.
- **`tests/Piensa.Core.Tests`** (`net8.0`, xUnit): Unit test suite covering MRU switching, Caps Lock repeat storms, shortcut lockout guards, resilient settings fallback, and trilingual key parity.

## License

[MIT](LICENSE)
