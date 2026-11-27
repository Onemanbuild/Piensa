using System.Globalization;

namespace Piensa.Core.Models;

public enum ThemeMode
{
    System,
    Light,
    Dark
}

public enum AccentPreset
{
    Cobalt,
    Indigo,
    Emerald,
    Rose,
    System
}

public enum HudSpeed
{
    Fast,
    Normal,
    Slow
}

public enum HudLayout
{
    Vertical,
    Horizontal
}

public enum UiLanguage
{
    En,
    Th,
    Lo
}

/// <summary>
/// Persisted user configuration for Piensa.
/// </summary>
public sealed class AppSettings
{
    public ShortcutBinding Shortcut { get; set; } = ShortcutBinding.CapsLockPreset;
    public List<string> DisabledLayoutIds { get; set; } = [];
    public ThemeMode Theme { get; set; } = ThemeMode.System;
    public AccentPreset Accent { get; set; } = AccentPreset.Cobalt;
    public HudSpeed HudSpeed { get; set; } = HudSpeed.Normal;
    public HudLayout HudLayout { get; set; } = HudLayout.Vertical;
    public UiLanguage UiLanguage { get; set; } = UiLanguage.En;
    public bool StartWithWindows { get; set; }
    public bool ShowOnExternalSwitch { get; set; } = true;
    public bool ShowCaretIndicator { get; set; } = true;
    public int CapsLockHoldMs { get; set; } = 350;

    public int GetHudDurationMs() => HudSpeed switch
    {
        HudSpeed.Fast => 600,
        HudSpeed.Slow => 1400,
        _ => 900
    };

    public static AppSettings CreateDefault(CultureInfo? systemCulture = null)
    {
        var culture = systemCulture ?? CultureInfo.CurrentUICulture;
        var uiLang = culture.TwoLetterISOLanguageName.ToLowerInvariant() switch
        {
            "th" => UiLanguage.Th,
            "lo" => UiLanguage.Lo,
            _ => UiLanguage.En
        };

        return new AppSettings
        {
            Shortcut = ShortcutBinding.CapsLockPreset,
            DisabledLayoutIds = [],
            Theme = ThemeMode.System,
            Accent = AccentPreset.Cobalt,
            HudSpeed = HudSpeed.Normal,
            HudLayout = HudLayout.Vertical,
            UiLanguage = uiLang,
            StartWithWindows = false,
            ShowOnExternalSwitch = true,
            ShowCaretIndicator = true,
            CapsLockHoldMs = 350
        };
    }
}
