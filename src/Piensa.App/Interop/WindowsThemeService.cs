using System.Windows.Media;
using Microsoft.Win32;
using Piensa.Core.Models;
using Color = System.Windows.Media.Color;

namespace Piensa.App.Interop;

/// <summary>
/// Reads Windows 11 Light/Dark theme and accent colors and notifies listeners on system theme changes.
/// </summary>
internal sealed class WindowsThemeService : IDisposable
{
    private ThemeMode _mode = ThemeMode.System;

    public event Action<bool, Color>? ThemeChanged;

    public bool IsDarkActive { get; private set; }
    public Color AccentColor { get; private set; } = Color.FromRgb(0x00, 0x67, 0xC0);

    public WindowsThemeService()
    {
        SystemEvents.UserPreferenceChanged += OnUserPreferenceChanged;
        Refresh();
    }

    public void SetMode(ThemeMode mode)
    {
        _mode = mode;
        Refresh();
    }

    public void Refresh()
    {
        bool systemDark = !IsAppsUseLightTheme();
        IsDarkActive = _mode switch
        {
            ThemeMode.Dark => true,
            ThemeMode.Light => false,
            _ => systemDark
        };
        AccentColor = ReadWindowsAccentColor(IsDarkActive);
        ThemeChanged?.Invoke(IsDarkActive, AccentColor);
    }

    private static bool IsAppsUseLightTheme()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", false);
            if (key?.GetValue("AppsUseLightTheme") is int val)
            {
                return val != 0;
            }
        }
        catch
        {
            // Ignore registry access failures and use light default
        }
        return true;
    }

    private static Color ReadWindowsAccentColor(bool isDark)
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\DWM", false);
            if (key?.GetValue("AccentColor") is int abgr)
            {
                byte r = (byte)(abgr & 0xFF);
                byte g = (byte)((abgr >> 8) & 0xFF);
                byte b = (byte)((abgr >> 16) & 0xFF);
                return Color.FromRgb(r, g, b);
            }
        }
        catch
        {
            // Fall back to Fluent default below
        }

        return isDark
            ? Color.FromRgb(0x60, 0xCD, 0xFF)
            : Color.FromRgb(0x00, 0x67, 0xC0);
    }

    private void OnUserPreferenceChanged(object? sender, UserPreferenceChangedEventArgs e)
    {
        if (e.Category == UserPreferenceCategory.General || e.Category == UserPreferenceCategory.Color)
        {
            Refresh();
        }
    }

    public void Dispose()
    {
        SystemEvents.UserPreferenceChanged -= OnUserPreferenceChanged;
    }
}
