using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Piensa.App.Interop;
using Piensa.Core.Models;
using Piensa.Core.Services;
using Button = System.Windows.Controls.Button;
using CheckBox = System.Windows.Controls.CheckBox;

namespace Piensa.App.UI;

public enum SettingsTab
{
    Hud,
    Languages,
    About
}

public sealed record LanguageToggleItem(
    string Id,
    string BadgeCode,
    string NativeName,
    bool IsEnabled,
    bool CanToggle);

public sealed class MiniHudTileViewModel : INotifyPropertyChanged
{
    private bool _isSelected;

    public int Index { get; }
    public string Id { get; }
    public string BadgeCode { get; }
    public string NativeName { get; }

    public bool IsSelected
    {
        get => _isSelected;
        set
        {
            if (_isSelected == value) return;
            _isSelected = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsSelected)));
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public MiniHudTileViewModel(int index, string id, string badgeCode, string nativeName, bool isSelected)
    {
        Index = index;
        Id = id;
        BadgeCode = badgeCode;
        NativeName = nativeName;
        _isSelected = isSelected;
    }
}

public partial class SettingsWindow : Window
{
    private const string RepoUrl = "https://github.com/Onemanbuild/Piensa";
    private const string ReleasesUrl = "https://github.com/Onemanbuild/Piensa/releases";
    private const string IssuesUrl = "https://github.com/Onemanbuild/Piensa/issues";

    private const double MiniVerticalRowPitch = 32.0;    // 29px height + 1.5px top + 1.5px bottom margin
    private const double MiniHorizontalTilePitch = 82.0; // 76px width + 3px left + 3px right margin

    private readonly LocalizationService _localization;
    private readonly ObservableCollection<MiniHudTileViewModel> _previewTiles = [];
    private List<KeyboardLayoutInfo> _previewLayouts = [];
    private int _previewSelectedIndex;
    private SettingsTab _activeTab = SettingsTab.Hud;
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
    public event Action<bool>? SwitchingEnabledChanged;
    public event Action<bool>? StartWithWindowsChanged;
    public event Action<bool>? ShowOnExternalSwitchChanged;
    public event Action<bool>? ShowCaretIndicatorChanged;

    public SettingsWindow(LocalizationService localization)
    {
        _localization = localization;
        InitializeComponent();
        VerticalPreviewTilesList.ItemsSource = _previewTiles;
        LivePreviewTilesList.ItemsSource = _previewTiles;
        HorizontalPreviewBackplates.ItemsSource = _previewTiles;

        _localization.LanguageChanged += (_, _) => Dispatcher.Invoke(ApplyLocalization);
        ApplyLocalization();
    }

    public void ForceClose()
    {
        _allowClose = true;
        Close();
    }

    public void SwitchTab(SettingsTab tab, bool animate = true)
    {
        TabHudRadio.IsChecked = tab == SettingsTab.Hud;
        TabLanguagesRadio.IsChecked = tab == SettingsTab.Languages;
        TabAboutRadio.IsChecked = tab == SettingsTab.About;

        if (_activeTab == tab && GetPanel(tab).Visibility == Visibility.Visible)
        {
            return;
        }

        _activeTab = tab;

        HudTabPanel.Visibility = tab == SettingsTab.Hud ? Visibility.Visible : Visibility.Collapsed;
        LanguagesTabPanel.Visibility = tab == SettingsTab.Languages ? Visibility.Visible : Visibility.Collapsed;
        AboutTabPanel.Visibility = tab == SettingsTab.About ? Visibility.Visible : Visibility.Collapsed;

        var incoming = GetPanel(tab);
        var slide = GetSlideTransform(tab);

        if (!animate || !IsVisible)
        {
            incoming.BeginAnimation(OpacityProperty, null);
            slide.BeginAnimation(TranslateTransform.YProperty, null);
            incoming.Opacity = 1;
            slide.Y = 0;
            return;
        }

        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
        var fade = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(140)) { EasingFunction = ease };
        var move = new DoubleAnimation(4, 0, TimeSpan.FromMilliseconds(140)) { EasingFunction = ease };
        Timeline.SetDesiredFrameRate(fade, 120);
        Timeline.SetDesiredFrameRate(move, 120);
        incoming.BeginAnimation(OpacityProperty, fade);
        slide.BeginAnimation(TranslateTransform.YProperty, move);
    }

    private UIElement GetPanel(SettingsTab tab) => tab switch
    {
        SettingsTab.Languages => LanguagesTabPanel,
        SettingsTab.About => AboutTabPanel,
        _ => HudTabPanel
    };

    private TranslateTransform GetSlideTransform(SettingsTab tab) => tab switch
    {
        SettingsTab.Languages => LanguagesTabSlide,
        SettingsTab.About => AboutTabSlide,
        _ => HudTabSlide
    };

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

        // Live HUD Stage preview layouts (fixed-height container swaps Vertical/Horizontal cleanly)
        bool isHorizontal = settings.HudLayout == HudLayout.Horizontal;
        VerticalPreviewWrap.Visibility = isHorizontal ? Visibility.Collapsed : Visibility.Visible;
        HorizontalPreviewWrap.Visibility = isHorizontal ? Visibility.Visible : Visibility.Collapsed;

        var enabled = installedLayouts.Where(l => !disabledIds.Contains(l.Id)).ToList();
        _previewLayouts = enabled.Count > 0 ? enabled : installedLayouts.ToList();
        if (_previewSelectedIndex >= _previewLayouts.Count)
        {
            _previewSelectedIndex = _previewLayouts.Count > 1 ? 1 : 0;
        }
        RefreshMiniPreviewTiles(animate: false);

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

        // Theme, Accent, Layout, Speed, UI Lang, Toggles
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

        SwitchingActiveToggle.IsChecked = !isPaused;
        StartWithWindowsToggle.IsChecked = settings.StartWithWindows;
        ShowExternalSwitchToggle.IsChecked = settings.ShowOnExternalSwitch;
        ShowCaretIndicatorToggle.IsChecked = settings.ShowCaretIndicator;
    }

    public void SetPreviewHighlight(int index, bool animate = true)
    {
        if (_previewLayouts.Count == 0) return;
        _previewSelectedIndex = Math.Clamp(index, 0, _previewLayouts.Count - 1);
        RefreshMiniPreviewTiles(animate);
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
        TabHudRadio.Content = _localization.Get("TabHud");
        TabLanguagesRadio.Content = _localization.Get("TabLanguages");
        TabAboutRadio.Content = _localization.Get("TabAbout");
        LivePreviewLabelText.Text = _localization.Get("LivePreviewLabel");
        PreviewHudButtonText.Text = _localization.Get("PreviewHud");
        LayoutVerticalRadio.Content = _localization.Get("LayoutVertical");
        LayoutHorizontalRadio.Content = _localization.Get("LayoutHorizontal");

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

        HudStyleSectionText.Text = _localization.Get("HudStyleSection");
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

        SpeedLabelText.Text = _localization.Get("SpeedLabel");
        SpeedFastRadio.Content = _localization.Get("SpeedFast");
        SpeedNormalRadio.Content = _localization.Get("SpeedNormal");
        SpeedSlowRadio.Content = _localization.Get("SpeedSlow");

        // Languages & System tab
        LanguagesSectionText.Text = _localization.Get("LanguagesSection");
        MinTwoNoteText.Text = _localization.Get("MinTwoLanguagesNote");
        AppSystemSectionText.Text = _localization.Get("AppSystemSection");
        UiLanguageLabelText.Text = _localization.Get("UiLanguageLabel");
        SwitchingActiveText.Text = _localization.Get("SwitchingActiveLabel");
        StartWithWindowsText.Text = _localization.Get("StartWithWindows");
        ShowExternalSwitchText.Text = _localization.Get("ShowOnExternalSwitch");
        ShowCaretIndicatorText.Text = _localization.Get("ShowCaretIndicator");

        FooterCreditText.Text = _localization.Get("FooterCredit");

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

    private void RefreshMiniPreviewTiles(bool animate)
    {
        bool sameOrder = _previewTiles.Count == _previewLayouts.Count;
        if (sameOrder)
        {
            for (int i = 0; i < _previewLayouts.Count; i++)
            {
                if (!string.Equals(_previewTiles[i].Id, _previewLayouts[i].Id, StringComparison.OrdinalIgnoreCase))
                {
                    sameOrder = false;
                    break;
                }
            }
        }

        if (sameOrder)
        {
            for (int i = 0; i < _previewTiles.Count; i++)
            {
                _previewTiles[i].IsSelected = i == _previewSelectedIndex;
            }
        }
        else
        {
            _previewTiles.Clear();
            for (int i = 0; i < _previewLayouts.Count; i++)
            {
                var l = _previewLayouts[i];
                _previewTiles.Add(new MiniHudTileViewModel(i, l.Id, l.BadgeCode, l.NativeName, i == _previewSelectedIndex));
            }
        }

        bool shouldAnimate = animate && IsVisible;
        SlideMiniPill(MiniVerticalPillTransform, TranslateTransform.YProperty, _previewSelectedIndex * MiniVerticalRowPitch, shouldAnimate);
        SlideMiniPill(MiniHorizontalPillTransform, TranslateTransform.XProperty, _previewSelectedIndex * MiniHorizontalTilePitch, shouldAnimate);
    }

    private static void SlideMiniPill(TranslateTransform transform, DependencyProperty axisProp, double offset, bool animate)
    {
        if (!animate)
        {
            transform.BeginAnimation(axisProp, null);
            transform.SetValue(axisProp, offset);
            return;
        }

        var anim = new DoubleAnimation(offset, TimeSpan.FromMilliseconds(145))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };
        Timeline.SetDesiredFrameRate(anim, 120);
        transform.BeginAnimation(axisProp, anim);
    }

    private void OnTabHudClick(object sender, RoutedEventArgs e) => SwitchTab(SettingsTab.Hud);
    private void OnTabLanguagesClick(object sender, RoutedEventArgs e) => SwitchTab(SettingsTab.Languages);
    private void OnTabAboutClick(object sender, RoutedEventArgs e) => SwitchTab(SettingsTab.About);
    private void OnMinimizeClick(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
    private void OnCloseToTrayClick(object sender, RoutedEventArgs e) => Hide();

    private void OnPreviewHudClick(object sender, RoutedEventArgs e) => PreviewHudRequested?.Invoke();

    private void OnPreviewTileClick(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: int idx })
        {
            SetPreviewHighlight(idx, animate: true);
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

    private void OnSwitchingActiveClick(object sender, RoutedEventArgs e) =>
        SwitchingEnabledChanged?.Invoke(SwitchingActiveToggle.IsChecked == true);

    private void OnStartWithWindowsClick(object sender, RoutedEventArgs e) =>
        StartWithWindowsChanged?.Invoke(StartWithWindowsToggle.IsChecked == true);

    private void OnShowExternalSwitchClick(object sender, RoutedEventArgs e) =>
        ShowOnExternalSwitchChanged?.Invoke(ShowExternalSwitchToggle.IsChecked == true);

    private void OnShowCaretIndicatorClick(object sender, RoutedEventArgs e) =>
        ShowCaretIndicatorChanged?.Invoke(ShowCaretIndicatorToggle.IsChecked == true);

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
