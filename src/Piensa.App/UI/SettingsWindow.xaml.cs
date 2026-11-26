using System.ComponentModel;
using System.Windows;
using Piensa.App.Interop;
using Piensa.Core.Models;
using Piensa.Core.Services;
using CheckBox = System.Windows.Controls.CheckBox;

namespace Piensa.App.UI;

public sealed record LanguageToggleItem(
    string Id,
    string BadgeCode,
    string NativeName,
    bool IsEnabled,
    bool CanToggle);

public partial class SettingsWindow : Window
{
    private readonly LocalizationService _localization;
    private bool _allowClose;
    private bool _isDark;
    private bool _isRecording;

    public event Action? PreviewHudRequested;
    public event Action<ShortcutBinding>? ShortcutSelected;
    public event Action? BeginCustomRecordingRequested;
    public event Action<string, bool>? LayoutToggled;
    public event Action<ThemeMode>? ThemeModeChanged;
    public event Action<HudSpeed>? HudSpeedChanged;
    public event Action<UiLanguage>? UiLanguageChanged;
    public event Action<bool>? StartWithWindowsChanged;
    public event Action<bool>? ShowOnExternalSwitchChanged;

    public SettingsWindow(LocalizationService localization)
    {
        _localization = localization;
        InitializeComponent();
        _localization.LanguageChanged += (_, _) => Dispatcher.Invoke(ApplyLocalization);
        ApplyLocalization();
    }

    public void ForceClose()
    {
        _allowClose = true;
        Close();
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        DwmBackdropHelper.ApplySettingsWindowBackdrop(this, _isDark);
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        if (!_allowClose)
        {
            e.Cancel = true;
            Hide();
            return;
        }
        base.OnClosing(e);
    }

    public void UpdateThemeVisuals(bool isDark)
    {
        _isDark = isDark;
        if (IsLoaded)
        {
            DwmBackdropHelper.ApplySettingsWindowBackdrop(this, _isDark);
        }
    }

    public void BindState(
        AppSettings settings,
        IReadOnlyList<KeyboardLayoutInfo> installedLayouts,
        IReadOnlySet<string> disabledIds,
        bool isPaused,
        bool hasHotkeyConflict)
    {
        _isRecording = false;

        // Status pill
        ActiveStatusPill.Background = (System.Windows.Media.Brush)FindResource(
            isPaused ? "WarningTintBrush" : "SuccessTintBrush");
        var statusBrush = (System.Windows.Media.Brush)FindResource(
            isPaused ? "WarningTextBrush" : "SuccessTextBrush");
        ActiveStatusDot.Fill = statusBrush;
        ActiveStatusText.Foreground = statusBrush;
        ActiveStatusText.Text = _localization.Get(isPaused ? "PausedBadge" : "ActiveBadge");

        // Shortcut presets
        PresetCapsLock.IsChecked = settings.Shortcut.Preset == ShortcutPreset.CapsLock;
        PresetGrave.IsChecked = settings.Shortcut.Preset == ShortcutPreset.GraveAccent;
        PresetCtrlSpace.IsChecked = settings.Shortcut.Preset == ShortcutPreset.CtrlSpace;
        PresetAltShift.IsChecked = settings.Shortcut.Preset == ShortcutPreset.AltShift;
        PresetCustom.IsChecked = settings.Shortcut.Preset == ShortcutPreset.Custom;
        PresetCustom.Content = settings.Shortcut.Preset == ShortcutPreset.Custom
            ? settings.Shortcut.DisplayLabel
            : _localization.Get("CustomShortcut");

        CapsHoldBadge.Visibility = settings.Shortcut.IsCapsLock ? Visibility.Visible : Visibility.Collapsed;
        ConflictBadge.Visibility = hasHotkeyConflict ? Visibility.Visible : Visibility.Collapsed;

        // Languages grid
        int enabledCount = installedLayouts.Count(l => !disabledIds.Contains(l.Id));
        var items = installedLayouts.Select(l =>
        {
            bool isEnabled = !disabledIds.Contains(l.Id);
            bool canToggle = !isEnabled || enabledCount > 2;
            return new LanguageToggleItem(l.Id, l.BadgeCode, l.NativeName, isEnabled, canToggle);
        }).ToList();

        LanguagesItemsControl.ItemsSource = items;
        DetectedCountText.Text = _localization.Format("DetectedCountFmt", installedLayouts.Count);

        // Theme, Speed, UI Lang
        ThemeSystemRadio.IsChecked = settings.Theme == ThemeMode.System;
        ThemeLightRadio.IsChecked = settings.Theme == ThemeMode.Light;
        ThemeDarkRadio.IsChecked = settings.Theme == ThemeMode.Dark;

        SpeedFastRadio.IsChecked = settings.HudSpeed == HudSpeed.Fast;
        SpeedNormalRadio.IsChecked = settings.HudSpeed == HudSpeed.Normal;
        SpeedSlowRadio.IsChecked = settings.HudSpeed == HudSpeed.Slow;

        UiLaoRadio.IsChecked = settings.UiLanguage == UiLanguage.Lo;
        UiThaiRadio.IsChecked = settings.UiLanguage == UiLanguage.Th;
        UiEngRadio.IsChecked = settings.UiLanguage == UiLanguage.En;

        StartWithWindowsToggle.IsChecked = settings.StartWithWindows;
        ShowExternalSwitchToggle.IsChecked = settings.ShowOnExternalSwitch;
    }

    public void ShowRecordingPrompt()
    {
        _isRecording = true;
        ShortcutErrorBadge.Visibility = Visibility.Collapsed;
        PresetCustom.IsChecked = true;
        PresetCustom.Content = _localization.Get("PressKeysPrompt");
    }

    public void ShowShortcutError(string errorKey)
    {
        _isRecording = false;
        ShortcutErrorText.Text = _localization.Get(errorKey);
        ShortcutErrorBadge.Visibility = Visibility.Visible;
    }

    public void ClearShortcutError()
    {
        ShortcutErrorBadge.Visibility = Visibility.Collapsed;
    }

    public void ApplyLocalization()
    {
        AppTitleText.Text = _localization.Get("AppTitle");
        VersionBadgeText.Text = _localization.Get("VersionBadge");
        PreviewHudButtonText.Text = _localization.Get("PreviewHud");
        ShortcutSectionText.Text = _localization.Get("ShortcutSection");
        PresetCapsLock.Content = _localization.Get("PresetCapsLock");
        PresetGrave.Content = _localization.Get("PresetGrave");
        PresetCtrlSpace.Content = _localization.Get("PresetCtrlSpace");
        PresetAltShift.Content = _localization.Get("PresetAltShift");
        if (!_isRecording && PresetCustom.IsChecked != true)
        {
            PresetCustom.Content = _localization.Get("CustomShortcut");
        }
        CapsHoldBadgeText.Text = _localization.Get("CapsLockHoldChip");
        ConflictBadgeText.Text = "⚠ " + _localization.Get("ConflictWarning");

        LanguagesSectionText.Text = _localization.Get("LanguagesSection");
        MinTwoNoteText.Text = _localization.Get("MinTwoLanguagesNote");

        AppearanceSectionText.Text = _localization.Get("AppearanceSection");
        ThemeLabelText.Text = _localization.Get("ThemeLabel");
        ThemeSystemRadio.Content = _localization.Get("ThemeSystem");
        ThemeLightRadio.Content = _localization.Get("ThemeLight");
        ThemeDarkRadio.Content = _localization.Get("ThemeDark");

        SpeedLabelText.Text = _localization.Get("SpeedLabel");
        SpeedFastRadio.Content = _localization.Get("SpeedFast");
        SpeedNormalRadio.Content = _localization.Get("SpeedNormal");
        SpeedSlowRadio.Content = _localization.Get("SpeedSlow");

        UiLanguageLabelText.Text = _localization.Get("UiLanguageLabel");
        StartWithWindowsText.Text = _localization.Get("StartWithWindows");
        ShowExternalSwitchText.Text = _localization.Get("ShowOnExternalSwitch");
    }

    private void OnPreviewHudClick(object sender, RoutedEventArgs e) => PreviewHudRequested?.Invoke();

    private void OnPresetCapsClick(object sender, RoutedEventArgs e)
    {
        ClearShortcutError();
        ShortcutSelected?.Invoke(ShortcutBinding.CapsLockPreset);
    }

    private void OnPresetGraveClick(object sender, RoutedEventArgs e)
    {
        ClearShortcutError();
        ShortcutSelected?.Invoke(ShortcutBinding.GraveAccentPreset);
    }

    private void OnPresetCtrlSpaceClick(object sender, RoutedEventArgs e)
    {
        ClearShortcutError();
        ShortcutSelected?.Invoke(ShortcutBinding.CtrlSpacePreset);
    }

    private void OnPresetAltShiftClick(object sender, RoutedEventArgs e)
    {
        ClearShortcutError();
        ShortcutSelected?.Invoke(ShortcutBinding.AltShiftPreset);
    }

    private void OnCustomShortcutClick(object sender, RoutedEventArgs e)
    {
        BeginCustomRecordingRequested?.Invoke();
    }

    private void OnLayoutToggleClick(object sender, RoutedEventArgs e)
    {
        if (sender is CheckBox { Tag: string id } cb)
        {
            LayoutToggled?.Invoke(id, cb.IsChecked == true);
        }
    }

    private void OnThemeSystemClick(object sender, RoutedEventArgs e) => ThemeModeChanged?.Invoke(ThemeMode.System);
    private void OnThemeLightClick(object sender, RoutedEventArgs e) => ThemeModeChanged?.Invoke(ThemeMode.Light);
    private void OnThemeDarkClick(object sender, RoutedEventArgs e) => ThemeModeChanged?.Invoke(ThemeMode.Dark);

    private void OnSpeedFastClick(object sender, RoutedEventArgs e) => HudSpeedChanged?.Invoke(HudSpeed.Fast);
    private void OnSpeedNormalClick(object sender, RoutedEventArgs e) => HudSpeedChanged?.Invoke(HudSpeed.Normal);
    private void OnSpeedSlowClick(object sender, RoutedEventArgs e) => HudSpeedChanged?.Invoke(HudSpeed.Slow);

    private void OnUiLaoClick(object sender, RoutedEventArgs e) => UiLanguageChanged?.Invoke(UiLanguage.Lo);
    private void OnUiThaiClick(object sender, RoutedEventArgs e) => UiLanguageChanged?.Invoke(UiLanguage.Th);
    private void OnUiEngClick(object sender, RoutedEventArgs e) => UiLanguageChanged?.Invoke(UiLanguage.En);

    private void OnStartWithWindowsClick(object sender, RoutedEventArgs e) =>
        StartWithWindowsChanged?.Invoke(StartWithWindowsToggle.IsChecked == true);

    private void OnShowExternalSwitchClick(object sender, RoutedEventArgs e) =>
        ShowOnExternalSwitchChanged?.Invoke(ShowExternalSwitchToggle.IsChecked == true);
}
