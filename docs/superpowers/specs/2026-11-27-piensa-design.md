# Piensa — Design Document

## 1. Intent & Why
Piensa ("เปลี่ยนภาษา" / "ປ່ຽນພາສາ") is a lightweight Windows 11 desktop utility that brings the centered macOS input-language switcher experience to Windows, styled natively for Windows 11.
- **Who it is for:** Multilingual Windows 11 users (especially Lao / Thai / English / Chinese users) who find Windows' built-in switching either invisible (`Alt+Shift`, `` ` ``) or awkwardly docked to the far right edge (`Win+Space`).
- **Goals:** (1) A fast, zero-friction daily driver, and (2) a polished, open-source GitHub portfolio project with one-click downloadable `.exe` releases and a clean README.

## 2. Chosen Approach
**C# / .NET 8 + WPF + Win32 P/Invoke (Native Windows 11 Fluent / Acrylic).**
- **Why chosen over alternatives:**
  - *Tauri (Rust + WebView2):* Heavy C++/Rust build toolchain install; WebView2 transparent non-activating overlays have white-flash and focus-stealing quirks.
  - *Python (PySide6 + PyInstaller):* Large `.exe` (~60–80 MB) with frequent Windows Defender false-positive warnings on GitHub downloads; weaker native Windows 11 Acrylic support.
  - *Electron:* Dropped immediately due to 150 MB+ RAM overhead for a background tray utility.
- **Target machine keyboards:** English (`0x0409`), Thai (`0x041E`), Lao (`0x0454`), Chinese Simplified (`0x0804`), plus dynamic enumeration for any Windows keyboard layout.

## 3. Core Behavior & Features

### 3.1 Dual-Mode Centered HUD (MRU Order)
- **Quick Tap (instant switch):** Pressing the configured shortcut once immediately switches between the 2 most recently used keyboard layouts and pops up a sleek floating HUD in the center of the active monitor (where the focused window lives) showing all enabled layouts ordered left-to-right from most recent to oldest. Auto-fades out after ~900 ms (configurable: Fast 600ms / Normal 900ms / Slow 1400ms).
- **Hold / Rapid Repeat (interactive selection):**
  - For **modifier+key shortcuts** (e.g., `Ctrl + Space`, `Alt + Shift`): holding the modifier keeps the HUD open; each additional tap of the trigger key steps right through the frozen MRU strip (deferred commit — no intermediate OS IME thrashing); releasing the modifier commits the selected layout once and dismisses the HUD (`Esc` cancels without switching).
  - For **single-key shortcuts** (e.g., `Caps Lock`, `` ` ``): tapping once switches immediately and shows the HUD; tapping again while the HUD is still visible steps forward through the strip and resets the auto-hide timer; letting it fade out promotes the final choice to MRU index 0.
- **External switch awareness:** Optionally detects foreground layout changes (`Win+Space` / taskbar click) and displays the brief HUD indicator (toggleable in Settings, default ON).

### 3.2 Shortcut System & Smart Caps Lock
- **Presets:** `Caps Lock` (default Mac feel), `` ` `` (Grave accent — `Shift+` `~` passes through normally), `Ctrl + Space`, `Alt + Shift`, plus a **Custom Shortcut** key recorder supporting safe single keys (`CapsLock`, `` ` ``, `F1–F12`, `Pause`, `Scroll`, `Insert`, `RMenu`, `RControlKey`) or modifier+key combinations.
- **Smart Caps Lock (when `Caps Lock` is chosen):**
  - Tap (< 350 ms) → switches language, suppresses native Caps Lock toggle.
  - Hold (≥ 350 ms) → toggles real Caps Lock ON/OFF normally and shows a compact `CAPS ON` / `CAPS OFF` pill in the center HUD.
- **Conflict safety:** Read-only inspection of `HKCU\Keyboard Layout\Toggle` shows an inline warning badge in Settings if a Windows hotkey conflicts — never mutates user Windows hotkey registry settings.

### 3.3 Languages: Dynamic Layouts + Trilingual App UI
- **Keyboard Layouts in HUD:** Dynamically enumerates all keyboard layouts installed on Windows, with polished badges for `EN` (`English`), `TH` (`ไทย`), `LA` (`ລາວ`), `ZH` (`中文` / `繁體中文`), `JA` (`日本語`), `KO` (`한국어`), plus universal ISO fallback.
- **Layout Filter:** Users can toggle which installed layouts participate in Piensa's cycle (minimum 2 enforced).
- **App UI Localization:** Settings window & System Tray menu support **ລາວ (Lao)**, **ไทย (Thai)**, and **English** with live instant switching.

### 3.4 Visual Craft & Windows 11 Native Look
- **HUD Overlay:** Non-activating, topmost, click-through (`WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW | WS_EX_TOPMOST | WS_EX_TRANSPARENT`), DPI-aware monitor centering, frosted translucent surface, `22px` rounded corners, `1px` border, Light/Dark parity synced with Windows 11.
- **Settings Window:** Windows 11 Fluent Mica card layout, icon headers, zero explanatory prose clutter, live **Preview HUD** button, closing hides to tray.
- **System Tray:** Left-click opens Settings; right-click menu (`Open Settings`, `Preview HUD`, `Pause / Resume`, `Quit`).

## 4. Non-Goals & Anti-Goals
- **Non-Goals:** Caret-following popup; custom keyboard layout authoring; UAC admin elevation by default; macOS/Linux support.
- **Anti-Goals:** Focus stealing during typing; >15ms perceptible lag; stuck Caps Lock; notebook-style Settings prose; failing to switch in modern Windows 11 apps or Chinese IME.
