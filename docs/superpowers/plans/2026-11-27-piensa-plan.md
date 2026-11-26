# Piensa Implementation Plan

> **Goal:** Build **Piensa**, a native Windows 11 C# / .NET 8 (WPF + Win32) macOS-style centered keyboard language switcher with MRU cycling, Smart Caps Lock, customizable shortcuts, trilingual UI (ລາວ / ไทย / English), dynamic Windows layout detection (EN / TH / LA / ZH + universal fallback), modern Windows 11 Fluent UX, full unit tests, portable `Piensa.exe` build, and GitHub Portfolio documentation + Actions release workflow.

**Architecture:** Two-project .NET 8 solution (`Piensa.Core` pure logic + `Piensa.App` WPF/Win32 UI) + `Piensa.Core.Tests` (xUnit).

**Spec:** [2026-11-27-piensa-design.md](../specs/2026-11-27-piensa-design.md)

## Tasks
1. Environment setup (.NET 8 SDK) + Git & solution bootstrap
2. `Piensa.Core` models, `LayoutCatalog`, `ShortcutBinding`, `SettingsStore`, `LocalizationService` (TDD)
3. `Piensa.Core` MRU `LanguageSwitcherEngine` & `SmartCapsLockController` (TDD)
4. `Piensa.App` Win32 interop (`NativeMethods`, `TsfProfileSwitcher`, `GlobalKeyboardHook`, conflict detector, theme, backdrop, startup, single-instance, layout provider)
5. `Piensa.App` Fluent Light/Dark themes, `HudWindow`, `SettingsWindow`, `TrayIconController`, `PiensaCoordinator`, screenshot capture mode
6. Visual screenshot QA, portable `Piensa.exe` publish, `README.md`, and `.github/workflows/release.yml`
