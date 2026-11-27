using System.ComponentModel;
using System.Diagnostics;
using System.Windows;
using Piensa.App.Interop;
using Piensa.Core.Models;
using Piensa.Core.Services;
using Button = System.Windows.Controls.Button;
using CheckBox = System.Windows.Controls.CheckBox;

namespace Piensa.App.UI;

public sealed record LanguageToggleItem(
    string Id,
    string BadgeCode,
    string NativeName,
    bool IsEnabled,
    bool CanToggle);

public sealed record MiniHudTileViewModel(
    int Index,
    string BadgeCode,
    string NativeName,
    bool IsSelected);

public partial class SettingsWindow : Window
{
    private const string RepoUrl = "https://github.com/Onemanbuild/Piensa";
    private const string ReleasesUrl = "https://github.com/Onemanbuild/Piensa/releases";
    private const string IssuesUrl = "https://github.com/Onemanbuild/Piensa/issues";

    private readonly LocalizationService _localization;
    private List<KeyboardLayoutInfo> _previewLayouts = [];
    private int _previewSelectedIndex;
    private bool _allowClose;
    private bool _isDark;
    private bool _isRecording;

    public event Action? PreviewHudRequested;
    public event Action<ShortcutBinding>? ShortcutSelected;
    public event Action? BeginCustomRecordingRequested;
    public event Action<string, bool>? LayoutToggled;
    public event Action<ThemeMode>? ThemeModeChanged;
    public event Action<AccentPreset>? AccentPresetChanged;
    public event Action<HudLayout>? HudLayoutChanged;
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

    public void SwitchTab(bool showAbout)
    {
        TabSettingsRadio.IsChecked = !showAbout;
        TabAboutRadio.IsChecked = showAbout;
        SettingsPanel.Visibility = showAbout ? Visibility.Collapsed : Visibility.Visible;
        AboutPanel.Visibility = showAbout ? Visibility.Visible : Visibility.Collapsed;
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

        // Live HUD Stage preview layouts (enabled layouts only, fallback to installed)
        bool isHorizontal = settings.HudLayout == HudLayout.Horizontal;
        VerticalPreviewStage.Visibility = isHorizontal ? Visibility.Collapsed : Visibility.Visible;
        HorizontalPreviewStage.Visibility = isHorizontal ? Visibility.Visible : Visibility.Collapsed;

        var enabled = installedLayouts.Where(l => !disabledIds.Contains(l.Id)).ToList();
        _previewLayouts = enabled.Count > 0 ? enabled : installedLayouts.ToList();
        if (_previewSelectedIndex >= _previewLayouts.Count)
        {
            _previewSelectedIndex = _previewLayouts.Count > 1 ? 1 : 0;
        }
        RefreshMiniPreviewTiles();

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

        // Theme, Accent, Speed, UI Lang
        ThemeSystemRadio.IsChecked = settings.Theme == ThemeMode.System;
        ThemeLightRadio.IsChecked = settings.Theme == ThemeMode.Light;
        ThemeDarkRadio.IsChecked = settings.Theme == ThemeMode.Dark;

        AccentCobaltRadio.IsChecked = settings.Accent == AccentPreset.Cobalt;
        AccentIndigoRadio.IsChecked = settings.Accent == AccentPreset.Indigo;
        AccentEmeraldRadio.IsChecked = settings.Accent == AccentPreset.Emerald;
        AccentRoseRadio.IsChecked = settings.Accent == AccentPreset.Rose;
        AccentSystemRadio.IsChecked = settings.Accent == AccentPreset.System;

        LayoutVerticalRadio.IsChecked = settings.HudLayout == HudLayout.Vertical;
        LayoutHorizontalRadio.IsChecked = settings.HudLayout == HudLayout.Horizontal;

        SpeedFastRadio.IsChecked = settings.HudSpeed == HudSpeed.Fast;
        SpeedNormalRadio.IsChecked = settings.HudSpeed == HudSpeed.Normal;
        SpeedSlowRadio.IsChecked = settings.HudSpeed == HudSpeed.Slow;

        UiLaoRadio.IsChecked = settings.UiLanguage == UiLanguage.Lo;
        UiThaiRadio.IsChecked = settings.UiLanguage == UiLanguage.Th;
        UiEngRadio.IsChecked = settings.UiLanguage == UiLanguage.En;

        StartWithWindowsToggle.IsChecked = settings.StartWithWindows;
        ShowExternalSwitchToggle.IsChecked = settings.ShowOnExternalSwitch;
    }

    public void SetPreviewHighlight(int index)
    {
        if (_previewLayouts.Count == 0) return;
        _previewSelectedIndex = Math.Clamp(index, 0, _previewLayouts.Count - 1);
        RefreshMiniPreviewTiles();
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
        TabSettingsRadio.Content = _localization.Get("TabSettings");
        TabAboutRadio.Content = _localization.Get("TabAbout");
        LivePreviewLabelText.Text = _localization.Get("LivePreviewLabel");
        LivePreviewLabelHorizText.Text = _localization.Get("LivePreviewLabel");
        LivePreviewLayoutChipText.Text = _localization.Get("LayoutVertical");
        PreviewHudButtonText.Text = _localization.Get("PreviewHud");
        PreviewHudHorizButtonText.Text = _localization.Get("PreviewHud");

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
        ConflictBadgeText.Text = _localization.Get("ConflictWarning");

        LanguagesSectionText.Text = _localization.Get("LanguagesSection");
        MinTwoNoteText.Text = _localization.Get("MinTwoLanguagesNote");

        AppearanceSectionText.Text = _localization.Get("AppearanceSection");
        ThemeLabelText.Text = _localization.Get("ThemeLabel");
        ThemeSystemRadio.Content = _localization.Get("ThemeSystem");
        ThemeLightRadio.Content = _localization.Get("ThemeLight");
        ThemeDarkRadio.Content = _localization.Get("ThemeDark");

        AccentLabelText.Text = _localization.Get("AccentLabel");
        AccentCobaltRadio.ToolTip = _localization.Get("AccentCobalt");
        AccentIndigoRadio.ToolTip = _localization.Get("AccentIndigo");
        AccentEmeraldRadio.ToolTip = _localization.Get("AccentEmerald");
        AccentRoseRadio.ToolTip = _localization.Get("AccentRose");
        AccentSystemRadio.ToolTip = _localization.Get("AccentSystem");

        HudLayoutLabelText.Text = _localization.Get("HudLayoutLabel");
        LayoutVerticalRadio.Content = _localization.Get("LayoutVertical");
        LayoutHorizontalRadio.Content = _localization.Get("LayoutHorizontal");

        SpeedLabelText.Text = _localization.Get("SpeedLabel");
        SpeedFastRadio.Content = _localization.Get("SpeedFast");
        SpeedNormalRadio.Content = _localization.Get("SpeedNormal");
        SpeedSlowRadio.Content = _localization.Get("SpeedSlow");

        UiLanguageLabelText.Text = _localization.Get("UiLanguageLabel");
        StartWithWindowsText.Text = _localization.Get("StartWithWindows");
        ShowExternalSwitchText.Text = _localization.Get("ShowOnExternalSwitch");

        FooterCreditText.Text = _localization.Get("FooterCredit");
        FooterAboutBtn.Content = _localization.Get("TabAbout");

        // About tab
        AboutTaglineText.Text = _localization.Get("AppTagline");
        AboutVersionPillText.Text = _localization.Get("VersionBadge");
        AboutCreatorTitleText.Text = _localization.Get("AboutCreatorTitle");
        AboutCreatorRoleText.Text = _localization.Get("AboutCreatorRole");
        AboutGitHubBtn.Content = _localization.Get("AboutGitHub") + " ↗";
        AboutReleasesBtn.Content = _localization.Get("AboutReleases") + " ↗";
        AboutIssueBtn.Content = _localization.Get("AboutReportIssue") + " ↗";
        AboutQuickGuideTitleText.Text = _localization.Get("AboutQuickGuideTitle");
        GuideTapKeyText.Text = _localization.Get("GuideTapKey");
        GuideTapDescText.Text = _localization.Get("GuideTapDesc");
        GuideHoldKeyText.Text = _localization.Get("GuideHoldKey");
        GuideHoldDescText.Text = _localization.Get("GuideHoldDesc");
        GuideCapsKeyText.Text = _localization.Get("GuideCapsKey");
        GuideCapsDescText.Text = _localization.Get("GuideCapsDesc");
        AboutCreditsTitleText.Text = _localization.Get("AboutCreditsTitle");
        CreditLicenseLabelText.Text = _localization.Get("CreditLicenseLabel");
        CreditLicenseValueText.Text = _localization.Get("CreditLicenseValue");
        CreditFontsLabelText.Text = _localization.Get("CreditFontsLabel");
        CreditFontsValueText.Text = _localization.Get("CreditFontsValue");
        CreditRuntimeLabelText.Text = _localization.Get("CreditRuntimeLabel");
        CreditRuntimeValueText.Text = _localization.Get("CreditRuntimeValue");
    }

    private void RefreshMiniPreviewTiles()
    {
        var list = new List<MiniHudTileViewModel>(_previewLayouts.Count);
        for (int i = 0; i < _previewLayouts.Count; i++)
        {
            var l = _previewLayouts[i];
            list.Add(new MiniHudTileViewModel(i, l.BadgeCode, l.NativeName, i == _previewSelectedIndex));
        }
        LivePreviewTilesList.ItemsSource = list;
        VerticalPreviewTilesList.ItemsSource = list;
    }

    private void OnTabSettingsClick(object sender, RoutedEventArgs e) => SwitchTab(showAbout: false);
    private void OnTabAboutClick(object sender, RoutedEventArgs e) => SwitchTab(showAbout: true);
    private void OnMinimizeClick(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
    private void OnCloseToTrayClick(object sender, RoutedEventArgs e) => Hide();

    private void OnPreviewHudClick(object sender, RoutedEventArgs e) => PreviewHudRequested?.Invoke();

    private void OnPreviewTileClick(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: int idx })
        {
            SetPreviewHighlight(idx);
        }
    }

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

    private void OnCustomShortcutClick(object sender, RoutedEventArgs e) => BeginCustomRecordingRequested?.Invoke();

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

    private void OnAccentCobaltClick(object sender, RoutedEventArgs e) => AccentPresetChanged?.Invoke(AccentPreset.Cobalt);
    private void OnAccentIndigoClick(object sender, RoutedEventArgs e) => AccentPresetChanged?.Invoke(AccentPreset.Indigo);
    private void OnAccentEmeraldClick(object sender, RoutedEventArgs e) => AccentPresetChanged?.Invoke(AccentPreset.Emerald);
    private void OnAccentRoseClick(object sender, RoutedEventArgs e) => AccentPresetChanged?.Invoke(AccentPreset.Rose);
    private void OnAccentSystemClick(object sender, RoutedEventArgs e) => AccentPresetChanged?.Invoke(AccentPreset.System);

    private void OnLayoutVerticalClick(object sender, RoutedEventArgs e) => HudLayoutChanged?.Invoke(HudLayout.Vertical);
    private void OnLayoutHorizontalClick(object sender, RoutedEventArgs e) => HudLayoutChanged?.Invoke(HudLayout.Horizontal);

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

    private void OnOpenGitHubClick(object sender, RoutedEventArgs e) => OpenExternalUrl(RepoUrl);
    private void OnOpenReleasesClick(object sender, RoutedEventArgs e) => OpenExternalUrl(ReleasesUrl);
    private void OnOpenIssuesClick(object sender, RoutedEventArgs e) => OpenExternalUrl(IssuesUrl);

    private static void OpenExternalUrl(string url)
    {
        try
        {
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        }
        catch
        {
            // Ignore shell launch errors on restricted systems
        }
    }
}
