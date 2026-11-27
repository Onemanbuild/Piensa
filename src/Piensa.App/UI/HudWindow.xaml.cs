using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Piensa.App.Interop;
using Piensa.Core.Models;

namespace Piensa.App.UI;

public sealed class HudTileViewModel : INotifyPropertyChanged
{
    private bool _isSelected;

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

    public HudTileViewModel(string id, string badgeCode, string nativeName, bool isSelected)
    {
        Id = id;
        BadgeCode = badgeCode;
        NativeName = nativeName;
        _isSelected = isSelected;
    }
}

public partial class HudWindow : Window
{
    private const double VerticalRowPitch = 50.0;   // 46px height + 2px top + 2px bottom margin
    private const double HorizontalTilePitch = 100.0; // 92px width + 4px left + 4px right margin

    private readonly DispatcherTimer _hideTimer;
    private readonly ObservableCollection<HudTileViewModel> _tiles = [];
    private bool _isFadingOut;
    private HudLayout _lastRenderedLayout = HudLayout.Vertical;

    public event Action? HudDismissed;

    public HudWindow()
    {
        InitializeComponent();
        VerticalLayoutsList.ItemsSource = _tiles;
        HorizontalLayoutsList.ItemsSource = _tiles;
        HorizontalBackplatesList.ItemsSource = _tiles;

        _hideTimer = new DispatcherTimer(DispatcherPriority.Normal)
        {
            Interval = TimeSpan.FromMilliseconds(900)
        };
        _hideTimer.Tick += OnHideTimerTick;
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        DwmBackdropHelper.ApplyHudNonActivatingExStyles(this);
    }

    public void Prewarm(IReadOnlyList<KeyboardLayoutInfo> layouts, HudLayout layout)
    {
        if (layouts.Count == 0 || IsVisible) return;
        double prevLeft = Left;
        double prevTop = Top;
        Left = -20000;
        Top = -20000;
        RootContainer.Opacity = 0;
        ApplySnapshotContent(new HudSnapshot(layouts, 0, IsVisible: true), layout, animateSlide: false);
        Show();
        UpdateLayout();
        Hide();
        Left = prevLeft;
        Top = prevTop;
    }

    public void ShowSnapshot(HudSnapshot snapshot, int durationMs, bool keepOpenForHold, HudLayout layout = HudLayout.Vertical)
    {
        if (!snapshot.IsVisible)
        {
            HideAnimated();
            return;
        }

        _hideTimer.Stop();
        bool wasVisibleAndNotFading = IsVisible && !_isFadingOut && _lastRenderedLayout == layout;
        _isFadingOut = false;

        ApplySnapshotContent(snapshot, layout, animateSlide: wasVisibleAndNotFading);
        UpdateLayout();
        CenterOnActiveMonitor();

        if (!IsVisible)
        {
            RootContainer.Opacity = 0;
            HudScale.ScaleX = 0.95;
            HudScale.ScaleY = 0.95;
            HudTranslate.Y = 8;
            Show();
            CenterOnActiveMonitor();
            AnimateIn();
        }
        else
        {
            RootContainer.BeginAnimation(OpacityProperty, null);
            HudScale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
            HudScale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
            HudTranslate.BeginAnimation(TranslateTransform.YProperty, null);
            RootContainer.Opacity = 1;
            HudScale.ScaleX = 1;
            HudScale.ScaleY = 1;
            HudTranslate.Y = 0;
        }

        if (!keepOpenForHold)
        {
            _hideTimer.Interval = TimeSpan.FromMilliseconds(Math.Max(300, durationMs));
            _hideTimer.Start();
        }
    }

    public void HideAnimated(bool fast = false)
    {
        _hideTimer.Stop();
        if (!IsVisible || _isFadingOut) return;
        _isFadingOut = true;

        int ms = fast ? 95 : 140;
        var ease = new CubicEase { EasingMode = EasingMode.EaseIn };
        var fade = new DoubleAnimation(RootContainer.Opacity, 0, TimeSpan.FromMilliseconds(ms)) { EasingFunction = ease };
        var sx = new DoubleAnimation(HudScale.ScaleX, 0.96, TimeSpan.FromMilliseconds(ms)) { EasingFunction = ease };
        var sy = new DoubleAnimation(HudScale.ScaleY, 0.96, TimeSpan.FromMilliseconds(ms)) { EasingFunction = ease };
        Timeline.SetDesiredFrameRate(fade, 120);
        Timeline.SetDesiredFrameRate(sx, 120);
        Timeline.SetDesiredFrameRate(sy, 120);

        fade.Completed += (_, _) =>
        {
            if (_isFadingOut)
            {
                _isFadingOut = false;
                Hide();
                HudDismissed?.Invoke();
            }
        };

        RootContainer.BeginAnimation(OpacityProperty, fade);
        HudScale.BeginAnimation(ScaleTransform.ScaleXProperty, sx);
        HudScale.BeginAnimation(ScaleTransform.ScaleYProperty, sy);
    }

    internal void PrepareForScreenshotCapture(HudSnapshot snapshot, HudLayout layout = HudLayout.Vertical)
    {
        _hideTimer.Stop();
        ApplySnapshotContent(snapshot, layout, animateSlide: false);
        RootContainer.Opacity = 1;
        HudScale.ScaleX = 1;
        HudScale.ScaleY = 1;
        HudTranslate.Y = 0;
    }

    private void ApplySnapshotContent(HudSnapshot snapshot, HudLayout layout, bool animateSlide)
    {
        _lastRenderedLayout = layout;

        if (snapshot.IsBannerActive)
        {
            VerticalModeHost.Visibility = Visibility.Collapsed;
            HorizontalModeHost.Visibility = Visibility.Collapsed;
            BannerPanel.Visibility = Visibility.Visible;
            HudPill.CornerRadius = new CornerRadius(20);
            HudOuterRim.CornerRadius = new CornerRadius(21);
            HudPill.Padding = new Thickness(12, 10, 12, 10);

            BannerTitleText.Text = snapshot.BannerTitle ?? string.Empty;
            BannerSubtitleText.Text = snapshot.BannerSubtitle ?? string.Empty;
            BannerDot.Fill = (System.Windows.Media.Brush)FindResource(
                string.Equals(snapshot.BannerTitle, "CAPS ON", StringComparison.Ordinal)
                    ? "AccentBrush"
                    : "MutedTextBrush");
            return;
        }

        BannerPanel.Visibility = Visibility.Collapsed;
        SyncTilesInPlace(snapshot.OrderedLayouts, snapshot.HighlightIndex);

        if (layout == HudLayout.Horizontal)
        {
            VerticalModeHost.Visibility = Visibility.Collapsed;
            HorizontalModeHost.Visibility = Visibility.Visible;
            HudPill.CornerRadius = new CornerRadius(24);
            HudOuterRim.CornerRadius = new CornerRadius(25);
            HudPill.Padding = new Thickness(12, 10, 12, 10);

            double targetX = Math.Max(0, snapshot.HighlightIndex) * HorizontalTilePitch;
            MoveActivePill(HorizontalActivePillTransform, TranslateTransform.XProperty, targetX, animateSlide);
        }
        else
        {
            HorizontalModeHost.Visibility = Visibility.Collapsed;
            VerticalModeHost.Visibility = Visibility.Visible;
            HudPill.CornerRadius = new CornerRadius(20);
            HudOuterRim.CornerRadius = new CornerRadius(21);
            HudPill.Padding = new Thickness(10, 9, 10, 9);

            double targetY = Math.Max(0, snapshot.HighlightIndex) * VerticalRowPitch;
            MoveActivePill(VerticalActivePillTransform, TranslateTransform.YProperty, targetY, animateSlide);
        }
    }

    private void SyncTilesInPlace(IReadOnlyList<KeyboardLayoutInfo> ordered, int highlightIndex)
    {
        bool sameOrder = _tiles.Count == ordered.Count;
        if (sameOrder)
        {
            for (int i = 0; i < ordered.Count; i++)
            {
                if (!string.Equals(_tiles[i].Id, ordered[i].Id, StringComparison.OrdinalIgnoreCase))
                {
                    sameOrder = false;
                    break;
                }
            }
        }

        if (sameOrder)
        {
            for (int i = 0; i < _tiles.Count; i++)
            {
                _tiles[i].IsSelected = i == highlightIndex;
            }
            return;
        }

        _tiles.Clear();
        for (int i = 0; i < ordered.Count; i++)
        {
            var item = ordered[i];
            _tiles.Add(new HudTileViewModel(item.Id, item.BadgeCode, item.NativeName, i == highlightIndex));
        }
    }

    private static void MoveActivePill(
        TranslateTransform transform,
        DependencyProperty axisProperty,
        double targetOffset,
        bool animate)
    {
        if (!animate)
        {
            transform.BeginAnimation(axisProperty, null);
            transform.SetValue(axisProperty, targetOffset);
            return;
        }

        var anim = new DoubleAnimation(targetOffset, TimeSpan.FromMilliseconds(145))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };
        Timeline.SetDesiredFrameRate(anim, 120);
        transform.BeginAnimation(axisProperty, anim);
    }

    private void AnimateIn()
    {
        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
        var fade = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(125)) { EasingFunction = ease };
        var sx = new DoubleAnimation(0.95, 1.0, TimeSpan.FromMilliseconds(135)) { EasingFunction = ease };
        var sy = new DoubleAnimation(0.95, 1.0, TimeSpan.FromMilliseconds(135)) { EasingFunction = ease };
        var ty = new DoubleAnimation(8, 0, TimeSpan.FromMilliseconds(135)) { EasingFunction = ease };

        Timeline.SetDesiredFrameRate(fade, 120);
        Timeline.SetDesiredFrameRate(sx, 120);
        Timeline.SetDesiredFrameRate(sy, 120);
        Timeline.SetDesiredFrameRate(ty, 120);

        RootContainer.BeginAnimation(OpacityProperty, fade);
        HudScale.BeginAnimation(ScaleTransform.ScaleXProperty, sx);
        HudScale.BeginAnimation(ScaleTransform.ScaleYProperty, sy);
        HudTranslate.BeginAnimation(TranslateTransform.YProperty, ty);
    }

    private void OnHideTimerTick(object? sender, EventArgs e)
    {
        _hideTimer.Stop();
        HideAnimated();
    }

    private void CenterOnActiveMonitor()
    {
        Measure(new System.Windows.Size(double.PositiveInfinity, double.PositiveInfinity));
        double width = DesiredSize.Width > 0 ? DesiredSize.Width : ActualWidth;
        double height = DesiredSize.Height > 0 ? DesiredSize.Height : ActualHeight;

        nint fg = NativeMethods.GetForegroundWindow();
        nint monitor = NativeMethods.MonitorFromWindow(fg, NativeMethods.MONITOR_DEFAULTTONEAREST);
        var info = new NativeMethods.MONITORINFO { cbSize = Marshal.SizeOf<NativeMethods.MONITORINFO>() };

        if (monitor != nint.Zero && NativeMethods.GetMonitorInfo(monitor, ref info))
        {
            var dpi = VisualTreeHelper.GetDpi(this);
            double scaleX = dpi.DpiScaleX > 0 ? dpi.DpiScaleX : 1.0;
            double scaleY = dpi.DpiScaleY > 0 ? dpi.DpiScaleY : 1.0;

            double workLeft = info.rcWork.Left / scaleX;
            double workTop = info.rcWork.Top / scaleY;
            double workWidth = (info.rcWork.Right - info.rcWork.Left) / scaleX;
            double workHeight = (info.rcWork.Bottom - info.rcWork.Top) / scaleY;

            Left = workLeft + (workWidth - width) / 2.0;
            Top = workTop + (workHeight - height) / 2.0;
        }
        else
        {
            Left = (SystemParameters.WorkArea.Width - width) / 2.0 + SystemParameters.WorkArea.Left;
            Top = (SystemParameters.WorkArea.Height - height) / 2.0 + SystemParameters.WorkArea.Top;
        }
    }
}
