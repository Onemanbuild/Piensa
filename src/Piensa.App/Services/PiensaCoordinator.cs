using System.Windows.Threading;
using Piensa.App.Interop;
using Piensa.App.UI;
using Piensa.Core.Models;
using Piensa.Core.Services;

namespace Piensa.App.Services;

/// <summary>
/// Central application coordinator connecting Win32 hooks, layout engine, HUD overlay, Settings, and Tray.
/// </summary>
internal sealed class PiensaCoordinator : IDisposable
{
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
    private readonly SettingsWindow _settingsWindow;
    private readonly TrayIconController _tray;

    private bool _isPaused;
    private int _previewIndex;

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
        _settingsWindow = new SettingsWindow(_localization);
        _tray = new TrayIconController(_localization);

        WireEvents();
    }

    public void Start(bool showSettingsOnStart)
    {
        _themeService.SetMode(_settings.Theme);
        ApplyThemeDictionary(_themeService.IsDarkActive);

        SyncLayoutsFromWindows();
        _hook.UpdateBinding(_settings.Shortcut, _settings.CapsLockHoldMs);
        _hook.Install();

        _layoutProvider.SetMonitoring(_settings.ShowOnExternalSwitch);
        RefreshSettingsAndTray();

        if (showSettingsOnStart)
        {
            ShowSettings();
        }
    }

    public void ShowSettings()
    {
        _dispatcher.Invoke(() =>
        {
            SyncLayoutsFromWindows();
            RefreshSettingsAndTray();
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
        _themeService.ThemeChanged += (isDark, _) =>
        {
            _dispatcher.Invoke(() =>
            {
                ApplyThemeDictionary(isDark);
                _settingsWindow.UpdateThemeVisuals(isDark);
            });
        };

        _hudWindow.HudDismissed += () => _engine.EndSession();

        _hook.ImmediateStepRequested += OnImmediateStepRequested;
        _hook.HoldStepRequested += OnHoldStepRequested;
        _hook.HoldCommitRequested += OnHoldCommitRequested;
        _hook.HoldCancelRequested += OnHoldCancelRequested;
        _hook.CapsLockHoldToggled += OnCapsLockHoldToggled;
        _hook.CustomShortcutCaptured += OnCustomShortcutCaptured;
        _hook.RecordingCancelled += () => RefreshSettingsAndTray();

        _layoutProvider.ExternalLayoutChanged += OnExternalLayoutChanged;

        _tray.OpenSettingsRequested += ShowSettings;
        _tray.PreviewHudRequested += TriggerPreviewHud;
        _tray.TogglePauseRequested += TogglePause;
        _tray.QuitRequested += () => _dispatcher.Invoke(() => System.Windows.Application.Current.Shutdown());

        _settingsWindow.PreviewHudRequested += TriggerPreviewHud;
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
        _settingsWindow.HudSpeedChanged += speed =>
        {
            _settings.HudSpeed = speed;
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
    }

    private void OnImmediateStepRequested()
    {
        if (!_engine.IsSessionActive)
        {
            SyncLayoutsFromWindows();
        }

        var action = _engine.TriggerStepImmediate();
        if (action is null) return;

        if (action.CommitNow)
        {
            _layoutProvider.SuppressNextObservation(action.TargetLayout.Id);
            TsfProfileSwitcher.SwitchForegroundLayout(action.TargetLayout.Hkl);
        }

        _hudWindow.ShowSnapshot(action.Snapshot, _settings.GetHudDurationMs(), keepOpenForHold: false);
        _tray.UpdateState(_isPaused, action.TargetLayout.BadgeCode);
    }

    private void OnHoldStepRequested()
    {
        if (!_engine.IsHoldSessionActive)
        {
            SyncLayoutsFromWindows();
        }

        var action = _engine.BeginOrStepHoldSelection();
        if (action is null) return;

        _hudWindow.ShowSnapshot(action.Snapshot, _settings.GetHudDurationMs(), keepOpenForHold: true);
    }

    private void OnHoldCommitRequested()
    {
        var target = _engine.CommitHoldSelection();
        if (target is not null)
        {
            _layoutProvider.SuppressNextObservation(target.Id);
            TsfProfileSwitcher.SwitchForegroundLayout(target.Hkl);
            _tray.UpdateState(_isPaused, target.BadgeCode);
        }
        _hudWindow.HideAnimated();
    }

    private void OnHoldCancelRequested()
    {
        _engine.CancelHoldSelection();
        _hudWindow.HideAnimated();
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

        _hudWindow.ShowSnapshot(banner, durationMs: 750, keepOpenForHold: false);
    }

    private void OnExternalLayoutChanged(string newLayoutId)
    {
        if (_isPaused || !_settings.ShowOnExternalSwitch) return;
        if (_engine.IsSessionActive) return;

        var hud = _engine.OnExternalLayoutChanged(newLayoutId);
        if (hud is not null && hud.OrderedLayouts.Count > 0)
        {
            _hudWindow.ShowSnapshot(hud, _settings.GetHudDurationMs(), keepOpenForHold: false);
            _tray.UpdateState(_isPaused, hud.OrderedLayouts[0].BadgeCode);
        }
    }

    private void TriggerPreviewHud()
    {
        SyncLayoutsFromWindows();
        int count = Math.Max(1, _engine.EnabledLayouts.Count);
        _previewIndex = (_previewIndex + 1) % count;
        var snapshot = _engine.CreatePreviewSnapshot(_previewIndex);
        _hudWindow.ShowSnapshot(snapshot, _settings.GetHudDurationMs(), keepOpenForHold: false);
    }

    private void TogglePause()
    {
        _isPaused = !_isPaused;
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

    private void SyncLayoutsFromWindows()
    {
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

    internal static void ApplyThemeDictionary(bool isDark)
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
    }

    public void Dispose()
    {
        _hook.Dispose();
        _layoutProvider.Dispose();
        _themeService.Dispose();
        _tray.Dispose();
        _settingsWindow.ForceClose();
        _hudWindow.Close();
    }
}
