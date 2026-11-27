using Piensa.Core.Models;
using Piensa.Core.Services;
using Xunit;

namespace Piensa.Core.Tests;

public sealed class SettingsStoreTests : IDisposable
{
    private readonly string _tempDir = Path.Combine(Path.GetTempPath(), $"PiensaTests_{Guid.NewGuid():N}");

    [Fact]
    public void Load_WhenMissingFile_ReturnsCleanDefaults()
    {
        var store = new SettingsStore(Path.Combine(_tempDir, "missing.json"));

        var settings = store.Load();

        Assert.Equal(ShortcutPreset.CapsLock, settings.Shortcut.Preset);
        Assert.Equal(ThemeMode.System, settings.Theme);
        Assert.Equal(HudSpeed.Normal, settings.HudSpeed);
        Assert.Equal(HudLayout.Vertical, settings.HudLayout);
        Assert.Equal(900, settings.GetHudDurationMs());
        Assert.True(settings.ShowOnExternalSwitch);
        Assert.True(settings.ShowCaretIndicator);
    }

    [Fact]
    public void Load_WhenCorruptJson_ReturnsCleanDefaults()
    {
        Directory.CreateDirectory(_tempDir);
        string path = Path.Combine(_tempDir, "settings.json");
        File.WriteAllText(path, "{ not valid json !!!");
        var store = new SettingsStore(path);

        var settings = store.Load();

        Assert.Equal(ShortcutPreset.CapsLock, settings.Shortcut.Preset);
        Assert.Equal(ThemeMode.System, settings.Theme);
    }

    [Fact]
    public void SaveAndLoad_RoundTripsAllProperties()
    {
        string path = Path.Combine(_tempDir, "settings.json");
        var store = new SettingsStore(path);
        var original = new AppSettings
        {
            Shortcut = ShortcutBinding.CtrlSpacePreset,
            DisabledLayoutIds = ["0x08040804"],
            Theme = ThemeMode.Dark,
            Accent = AccentPreset.Indigo,
            HudSpeed = HudSpeed.Fast,
            HudLayout = HudLayout.Horizontal,
            UiLanguage = UiLanguage.Lo,
            StartWithWindows = true,
            ShowOnExternalSwitch = false,
            ShowCaretIndicator = false,
            CapsLockHoldMs = 400
        };

        store.Save(original);
        var loaded = store.Load();

        Assert.Equal(ShortcutPreset.CtrlSpace, loaded.Shortcut.Preset);
        Assert.Equal(["0x08040804"], loaded.DisabledLayoutIds);
        Assert.Equal(ThemeMode.Dark, loaded.Theme);
        Assert.Equal(AccentPreset.Indigo, loaded.Accent);
        Assert.Equal(HudSpeed.Fast, loaded.HudSpeed);
        Assert.Equal(HudLayout.Horizontal, loaded.HudLayout);
        Assert.Equal(UiLanguage.Lo, loaded.UiLanguage);
        Assert.True(loaded.StartWithWindows);
        Assert.False(loaded.ShowOnExternalSwitch);
        Assert.False(loaded.ShowCaretIndicator);
        Assert.Equal(400, loaded.CapsLockHoldMs);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
        {
            Directory.Delete(_tempDir, recursive: true);
        }
    }
}
