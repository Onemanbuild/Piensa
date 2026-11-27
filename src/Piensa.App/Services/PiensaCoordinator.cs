using System.Windows.Media;
using System.Windows.Threading;
using Piensa.App.Interop;
using Piensa.App.UI;
using Piensa.Core.Models;
using Piensa.Core.Services;
using Color = System.Windows.Media.Color;

namespace Piensa.App.Services;

/// <summary>
/// Central application coordinator connecting Win32 hooks, layout engine, HUD overlay, Settings, and Tray.
/// </summary>
internal sealed class PiensaCoordinator : IDisposable
{
    private const long LayoutCacheRefreshMs = 5000;

    private readonly Dispatcher _dispatcher;
    private readonly SettingsStore _settingsStore;
    private readonly AppSettings _settings;
    private readonly LocalizationService _localization;
    private readonly WindowsThemeService _themeService;
    private readonly WindowsLayoutProvider _layoutProvider;
    private readonly LanguageSwitcherEngine _engine;
    private readonly SmartCapsLockController _capsController;
    private readonly GlobalKeyboardHook _hook;
    private readonly HudWindow _hudWindow;
    private readonly CaretPillWindow _caretPillWindow;
    private readonly SettingsWindow _settingsWindow;
    private readonly TrayIconController _tray;

    private bool _isPaused;
    private int _previewIndex;
    private long _lastLayoutSyncTickMs;

    public PiensaCoordinator(Dispatcher dispatcher)
    {
        _dispatcher = dispatcher;
        _settingsStore = new SettingsStore();
        _settings = _settingsStore.Load();
        _localization = new LocalizationService(_settings.UiLanguage);
        _themeService = new WindowsThemeService();
        _layoutProvider = new WindowsLayoutProvider();
        _engine = new LanguageSwitcherEngine();
        _capsController = new SmartCapsLockController(_settings.CapsLockHoldMs);
        _hook = new GlobalKeyboardHook(_dispatcher, _capsController);
        _hudWindow = new HudWindow();
        _caretPillWindow = new CaretPillWindow();
        _settingsWindow = new SettingsWindow(_localization);
        _tray = new TrayIconController(_localization);

        WireEvents();
    }

    public void Start(bool showSettingsOnStart)
    {
        _themeService.SetMode(_settings.Theme);
        ApplyThemeAndAccent(_themeService.IsDarkActive, _settings.Accent, _themeService.AccentColor);

        SyncLayoutsFromWindows(force: true);
        _hudWindow.Prewarm(_engine.EnabledLayouts, _settings.HudLayout);
        _caretPillWindow.Prewarm();

        _hook.ShouldNotifyTypingActivity = () => _engine.IsSessionActive && !_engine.IsHoldSessionActive;
        _hook.UpdateBinding(_settings.Shortcut, _settings.CapsLockHoldMs);
        _hook.Install();

        _layoutProvider.SetMonitoring(_settings.ShowOnExternalSwitch);
        RefreshSettingsAndTray();

        if (showSettingsOnStart)
        {
            ShowSettings();
        }
    }

    public void ShowSettings(SettingsTab tab = SettingsTab.Hud)
    {
        _dispatcher.Invoke(() =>
        {
            SyncLayoutsFromWindows(force: true);
            RefreshSettingsAndTray();
            _settingsWindow.SwitchTab(tab, animate: false);
            if (!_settingsWindow.IsVisible)
            {
                _settingsWindow.Show();
            }
            if (_settingsWindow.WindowState == System.Windows.WindowState.Minimized)
            {
                _settingsWindow.WindowState = System.Windows.WindowState.Normal;
            }
            _settingsWindow.Activate();
        });
    }

    private void WireEvents()
    {
        _themeService.ThemeChanged += (isDark, sysAccent) =>
        {
            _dispatcher.Invoke(() =>
            {
                ApplyThemeAndAccent(isDark, _settings.Accent, sysAccent);
                _settingsWindow.UpdateThemeVisuals(isDark);
            });
        };

        _hudWindow.HudDismissed += () => _engine.EndSession();

        _hook.ImmediateStepRequested += OnImmediateStepRequested;
        _hook.HoldStepRequested += OnHoldStepRequested;
        _hook.HoldCommitRequested += OnHoldCommitRequested;
        _hook.HoldCancelRequested += OnHoldCancelRequested;
        _hook.TypingActivityDetected += OnTypingActivityDetected;
        _hook.CapsLockHoldToggled += OnCapsLockHoldToggled;
        _hook.CustomShortcutCaptured += OnCustomShortcutCaptured;
        _hook.RecordingCancelled += () => RefreshSettingsAndTray();

        _layoutProvider.ExternalLayoutChanged += OnExternalLayoutChanged;

        _tray.OpenSettingsRequested += () => ShowSettings(SettingsTab.Hud);
        _tray.OpenAboutRequested += () => ShowSettings(SettingsTab.About);
        _tray.PreviewHudRequested += TriggerPreviewHud;
        _tray.TogglePauseRequested += () => SetPaused(!_isPaused);
        _tray.QuitRequested += () => _dispatcher.Invoke(() => System.Windows.Application.Current.Shutdown());

        _settingsWindow.PreviewHudRequested += TriggerPreviewHud;
        _settingsWindow.SwitchingEnabledChanged += enabled => SetPaused(!enabled);
        _settingsWindow.ShortcutSelected += OnShortcutSelected;
        _settingsWindow.BeginCustomRecordingRequested += () =>
        {
            _settingsWindow.ShowRecordingPrompt();
            _hook.BeginRecording();
        };
        _settingsWindow.LayoutToggled += OnLayoutToggled;
        _settingsWindow.ThemeModeChanged += mode =>
        {
            _settings.Theme = mode;
            _themeService.SetMode(mode);
            SaveAndRefresh();
        };
        _settingsWindow.AccentPresetChanged += accent =>
        {
            _settings.Accent = accent;
            ApplyThemeAndAccent(_themeService.IsDarkActive, accent, _themeService.AccentColor);
            SaveAndRefresh();
        };
        _settingsWindow.HudSpeedChanged += speed =>
        {
            _settings.HudSpeed = speed;
            SaveAndRefresh();
        };
        _settingsWindow.HudLayoutChanged += layout =>
        {
            _settings.HudLayout = layout;
            SaveAndRefresh();
        };
        _settingsWindow.UiLanguageChanged += lang =>
        {
            _settings.UiLanguage = lang;
            _localization.CurrentLanguage = lang;
            SaveAndRefresh();
        };
        _settingsWindow.StartWithWindowsChanged += enabled =>
        {
            _settings.StartWithWindows = enabled;
            StartupManager.SetStartWithWindows(enabled);
            SaveAndRefresh();
        };
        _settingsWindow.ShowOnExternalSwitchChanged += enabled =>
        {
            _settings.ShowOnExternalSwitch = enabled;
            _layoutProvider.SetMonitoring(enabled && !_isPaused);
            SaveAndRefresh();
        };
        _settingsWindow.ShowCaretIndicatorChanged += enabled =>
        {
            _settings.ShowCaretIndicator = enabled;
            if (!enabled) _caretPillWindow.HideAnimated(fast: true);
            SaveAndRefresh();
        };
    }

    private void OnImmediateStepRequested()
    {
        if (!_engine.IsSessionActive)
        {
            SyncLayoutsFromWindows(force: false);
        }

        var action = _engine.TriggerStepImmediate();
        if (action is null) return;

        // Commit OS layout switch immediately first for zero perceived typing lag
        if (action.CommitNow)
        {
            _layoutProvider.SuppressObservationsFor(action.TargetLayout.Id);
            TsfProfileSwitcher.SwitchForegroundLayout(action.TargetLayout.Hkl);
        }

        _hudWindow.ShowSnapshot(action.Snapshot, _settings.GetHudDurationMs(), keepOpenForHold: false, _settings.HudLayout);
        ShowCaretPillIfEnabled(action.TargetLayout);
        _tray.UpdateState(_isPaused, action.TargetLayout.BadgeCode);
    }

    private void OnTypingActivityDetected()
    {
        if (!_engine.IsSessionActive || _engine.IsHoldSessionActive)
        {
            return;
        }

        _engine.EndSession();
        _hudWindow.HideAnimated(fast: true);
        _caretPillWindow.HideAnimated(fast: true);
    }

    private void OnHoldStepRequested()
    {
        if (!_engine.IsHoldSessionActive)
        {
            SyncLayoutsFromWindows(force: false);
        }

        var action = _engine.BeginOrStepHoldSelection();
        if (action is null) return;

        _hudWindow.ShowSnapshot(action.Snapshot, _settings.GetHudDurationMs(), keepOpenForHold: true, _settings.HudLayout);
    }

    private void OnHoldCommitRequested()
    {
        var target = _engine.CommitHoldSelection();
        if (target is not null)
        {
            _layoutProvider.SuppressObservationsFor(target.Id);
            TsfProfileSwitcher.SwitchForegroundLayout(target.Hkl);
            ShowCaretPillIfEnabled(target);
            _tray.UpdateState(_isPaused, target.BadgeCode);
        }
        _hudWindow.HideAnimated();
    }

    private void OnHoldCancelRequested()
    {
        _engine.CancelHoldSelection();
        _hudWindow.HideAnimated(fast: true);
    }

    private void OnCapsLockHoldToggled(bool isCapsOn)
    {
        var banner = new HudSnapshot(
            OrderedLayouts: [],
            HighlightIndex: 0,
            IsVisible: true,
            BannerTitle: _localization.Get(isCapsOn ? "CapsOn" : "CapsOff"),
            BannerSubtitle: _localization.Get("CapsLockStatusSub"),
            IsBannerActive: true);

        _hudWindow.ShowSnapshot(banner, durationMs: 750, keepOpenForHold: false, _settings.HudLayout);
    }

    private void OnExternalLayoutChanged(string newLayoutId)
    {
        if (_isPaused || !_settings.ShowOnExternalSwitch) return;
        if (_engine.IsSessionActive) return;

        var hud = _engine.OnExternalLayoutChanged(newLayoutId);
        if (hud is not null && hud.OrderedLayouts.Count > 0)
        {
            _hudWindow.ShowSnapshot(hud, _settings.GetHudDurationMs(), keepOpenForHold: false, _settings.HudLayout);
            ShowCaretPillIfEnabled(hud.OrderedLayouts[0]);
            _tray.UpdateState(_isPaused, hud.OrderedLayouts[0].BadgeCode);
        }
    }

    private void TriggerPreviewHud()
    {
        SyncLayoutsFromWindows(force: true);
        int count = Math.Max(1, _engine.EnabledLayouts.Count);
        _previewIndex = (_previewIndex + 1) % count;
        var snapshot = _engine.CreatePreviewSnapshot(_previewIndex);
        _settingsWindow.SetPreviewHighlight(_previewIndex);
        _hudWindow.ShowSnapshot(snapshot, _settings.GetHudDurationMs(), keepOpenForHold: false, _settings.HudLayout);
        if (_engine.EnabledLayouts.Count > 0)
        {
            ShowCaretPillIfEnabled(_engine.EnabledLayouts[_previewIndex % _engine.EnabledLayouts.Count]);
        }
    }

    private void ShowCaretPillIfEnabled(KeyboardLayoutInfo layout)
    {
        if (!_settings.ShowCaretIndicator) return;
        var anchor = CaretPositionResolver.Resolve();
        _caretPillWindow.ShowBadge(layout, anchor, _settings.GetHudDurationMs());
    }

    private void SetPaused(bool paused)
    {
        _isPaused = paused;
        _hook.SetPaused(_isPaused);
        _layoutProvider.SetMonitoring(_settings.ShowOnExternalSwitch && !_isPaused);
        RefreshSettingsAndTray();
    }

    private void OnShortcutSelected(ShortcutBinding binding)
    {
        _hook.CancelRecording();
        _settings.Shortcut = binding;
        _hook.UpdateBinding(binding, _settings.CapsLockHoldMs);
        SaveAndRefresh();
    }

    private void OnCustomShortcutCaptured(ShortcutBinding captured)
    {
        if (!ShortcutBinding.TryValidate(captured, out string errorKey))
        {
            _settingsWindow.ShowShortcutError(errorKey);
            RefreshSettingsAndTray();
            return;
        }

        _settingsWindow.ClearShortcutError();
        _settings.Shortcut = captured;
        _hook.UpdateBinding(captured, _settings.CapsLockHoldMs);
        SaveAndRefresh();
    }

    private void OnLayoutToggled(string layoutId, bool enabled)
    {
        string activeId = _layoutProvider.GetForegroundLayoutId();
        if (_engine.SetLayoutEnabled(layoutId, enabled, activeId))
        {
            _settings.DisabledLayoutIds = _engine.DisabledLayoutIds.ToList();
            SaveAndRefresh();
        }
        else
        {
            RefreshSettingsAndTray();
        }
    }

    private void SyncLayoutsFromWindows(bool force)
    {
        long now = Environment.TickCount64;
        if (!force && _engine.InstalledLayouts.Count > 0 && (now - _lastLayoutSyncTickMs) < LayoutCacheRefreshMs)
        {
            // Fast path: only align active foreground layout if it differs
            string fastActive = _layoutProvider.GetForegroundLayoutId();
            _engine.OnExternalLayoutChanged(fastActive);
            return;
        }

        _lastLayoutSyncTickMs = now;
        var installed = _layoutProvider.GetInstalledLayouts();
        string activeId = _layoutProvider.GetForegroundLayoutId();
        var sanitized = _engine.SyncInstalledLayouts(installed, activeId, _settings.DisabledLayoutIds);
        if (!sanitized.SequenceEqual(_settings.DisabledLayoutIds, StringComparer.OrdinalIgnoreCase))
        {
            _settings.DisabledLayoutIds = sanitized.ToList();
            _settingsStore.Save(_settings);
        }
    }

    private void SaveAndRefresh()
    {
        _settingsStore.Save(_settings);
        RefreshSettingsAndTray();
    }

    private void RefreshSettingsAndTray()
    {
        bool conflict = WindowsHotkeyConflictDetector.HasConflict(_settings.Shortcut, _engine.InstalledLayouts);
        _settingsWindow.BindState(
            _settings,
            _engine.InstalledLayouts,
            _engine.DisabledLayoutIds,
            _isPaused,
            conflict);

        string activeBadge = _engine.EnabledLayouts.FirstOrDefault()?.BadgeCode ?? "EN";
        _tray.UpdateState(_isPaused, activeBadge);
    }

    internal static void ApplyThemeAndAccent(bool isDark, AccentPreset preset, Color systemAccent)
    {
        var resources = System.Windows.Application.Current.Resources;
        string targetSource = isDark ? "UI/Theme/DarkTheme.xaml" : "UI/Theme/LightTheme.xaml";

        for (int i = resources.MergedDictionaries.Count - 1; i >= 0; i--)
        {
            string? src = resources.MergedDictionaries[i].Source?.OriginalString;
            if (src is not null && (src.EndsWith("LightTheme.xaml", StringComparison.OrdinalIgnoreCase) ||
                                    src.EndsWith("DarkTheme.xaml", StringComparison.OrdinalIgnoreCase)))
            {
                resources.MergedDictionaries.RemoveAt(i);
            }
        }

        resources.MergedDictionaries.Insert(0, new System.Windows.ResourceDictionary
        {
            Source = new Uri(targetSource, UriKind.Relative)
        });

        var (primary, secondary, hover, text, border) = ResolveAccentPalette(isDark, preset, systemAccent);
        resources["AccentBrush"] = new SolidColorBrush(primary);
        resources["AccentSecondaryBrush"] = new SolidColorBrush(secondary);
        resources["AccentHoverBrush"] = new SolidColorBrush(hover);
        resources["AccentTextBrush"] = new SolidColorBrush(text);
        resources["AccentBorderBrush"] = new SolidColorBrush(border);
        var tintBase = isDark ? text : primary;
        resources["AccentTintBrush"] = new SolidColorBrush(Color.FromArgb((byte)(isDark ? 40 : 24), tintBase.R, tintBase.G, tintBase.B));
        resources["HudTileSelectedGradient"] = new LinearGradientBrush(primary, secondary, new System.Windows.Point(0, 0), new System.Windows.Point(1, 1));
    }

    private static (Color Primary, Color Secondary, Color Hover, Color Text, Color Border) ResolveAccentPalette(bool isDark, AccentPreset preset, Color systemAccent)
    {
        return preset switch
        {
            AccentPreset.Indigo => isDark
                ? (Color.FromRgb(0x63, 0x66, 0xF1), Color.FromRgb(0x81, 0x8C, 0xF8), Color.FromRgb(0x81, 0x8C, 0xF8), Color.FromRgb(0xB4, 0xBF, 0xFF), Color.FromArgb(0x66, 0xB4, 0xBF, 0xFF))
                : (Color.FromRgb(0x4F, 0x46, 0xE5), Color.FromRgb(0x7C, 0x3A, 0xED), Color.FromRgb(0x43, 0x38, 0xCA), Color.FromRgb(0x43, 0x38, 0xCA), Color.FromArgb(0x4D, 0x4F, 0x46, 0xE5)),
            AccentPreset.Emerald => isDark
                ? (Color.FromRgb(0x10, 0xB9, 0x81), Color.FromRgb(0x06, 0xB6, 0xD4), Color.FromRgb(0x34, 0xD3, 0x99), Color.FromRgb(0x4C, 0xE8, 0xAE), Color.FromArgb(0x66, 0x4C, 0xE8, 0xAE))
                : (Color.FromRgb(0x05, 0x96, 0x69), Color.FromRgb(0x0D, 0x94, 0x88), Color.FromRgb(0x04, 0x78, 0x57), Color.FromRgb(0x04, 0x78, 0x57), Color.FromArgb(0x4D, 0x05, 0x96, 0x69)),
            AccentPreset.Rose => isDark
                ? (Color.FromRgb(0xF4, 0x3F, 0x5E), Color.FromRgb(0xEC, 0x48, 0x99), Color.FromRgb(0xFB, 0x71, 0x85), Color.FromRgb(0xFF, 0x85, 0x9D), Color.FromArgb(0x66, 0xFF, 0x85, 0x9D))
                : (Color.FromRgb(0xE1, 0x1D, 0x48), Color.FromRgb(0xDB, 0x27, 0x77), Color.FromRgb(0xBE, 0x12, 0x3C), Color.FromRgb(0xBE, 0x12, 0x3C), Color.FromArgb(0x4D, 0xE1, 0x1D, 0x48)),
            AccentPreset.System => DeriveGradientFromAccent(systemAccent, isDark),
            _ => isDark
                ? (Color.FromRgb(0x25, 0x63, 0xEB), Color.FromRgb(0x0E, 0xA5, 0xE9), Color.FromRgb(0x3B, 0x82, 0xF6), Color.FromRgb(0x78, 0xB7, 0xFF), Color.FromArgb(0x66, 0x78, 0xB7, 0xFF))
                : (Color.FromRgb(0x25, 0x63, 0xEB), Color.FromRgb(0x02, 0x84, 0xC7), Color.FromRgb(0x1D, 0x4E, 0xD8), Color.FromRgb(0x1D, 0x4E, 0xD8), Color.FromArgb(0x4D, 0x25, 0x63, 0xEB))
        };
    }

    private static (Color Primary, Color Secondary, Color Hover, Color Text, Color Border) DeriveGradientFromAccent(Color baseColor, bool isDark)
    {
        static byte ClampByte(int v) => (byte)Math.Clamp(v, 0, 255);
        static double Luma(Color c) => 0.299 * c.R + 0.587 * c.G + 0.114 * c.B;
        static Color Lerp(Color a, Color b, double t) => Color.FromRgb(
            ClampByte((int)Math.Round(a.R + (b.R - a.R) * t)),
            ClampByte((int)Math.Round(a.G + (b.G - a.G) * t)),
            ClampByte((int)Math.Round(a.B + (b.B - a.B) * t)));

        var white = Color.FromRgb(0xFF, 0xFF, 0xFF);
        var darkInk = Color.FromRgb(0x0F, 0x17, 0x2A);

        var primary = baseColor;
        if (isDark && Luma(primary) < 105)
        {
            primary = Lerp(primary, white, 0.22);
        }
        if (isDark && Luma(primary) > 155)
        {
            primary = Lerp(primary, darkInk, 0.20);
        }

        var secondary = Color.FromRgb(
            ClampByte(primary.R + 28),
            ClampByte(primary.G + 46),
            ClampByte(primary.B + 32));

        var hover = isDark
            ? Lerp(primary, white, 0.18)
            : Color.FromRgb(ClampByte(primary.R - 18), ClampByte(primary.G - 18), ClampByte(primary.B - 12));

        Color text;
        if (isDark)
        {
            text = Lerp(baseColor, white, 0.55);
            if (Luma(text) < 182)
            {
                text = Lerp(baseColor, white, 0.78);
            }
        }
        else
        {
            text = Luma(baseColor) > 130 ? Lerp(baseColor, darkInk, 0.35) : baseColor;
        }

        var border = isDark
            ? Color.FromArgb(102, text.R, text.G, text.B)
            : Color.FromArgb(80, primary.R, primary.G, primary.B);

        return (primary, secondary, hover, text, border);
    }

    public void Dispose()
    {
        _hook.Dispose();
        _layoutProvider.Dispose();
        _themeService.Dispose();
        _tray.Dispose();
        _settingsWindow.ForceClose();
        _caretPillWindow.Close();
        _hudWindow.Close();
    }
}
