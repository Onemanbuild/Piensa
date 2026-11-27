using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Piensa.App.Interop;
using Piensa.Core.Models;

namespace Piensa.App.UI;

public sealed record HudTileViewModel(string BadgeCode, string NativeName, bool IsSelected);

public partial class HudWindow : Window
{
    private readonly DispatcherTimer _hideTimer;
    private bool _isFadingOut;

    public event Action? HudDismissed;

    public HudWindow()
    {
        InitializeComponent();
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

    public void ShowSnapshot(HudSnapshot snapshot, int durationMs, bool keepOpenForHold, HudLayout layout = HudLayout.Vertical)
    {
        if (!snapshot.IsVisible)
        {
            HideAnimated();
            return;
        }

        _hideTimer.Stop();
        _isFadingOut = false;

        ApplySnapshotContent(snapshot, layout);
        UpdateLayout();
        CenterOnActiveMonitor();

        if (!IsVisible)
        {
            RootContainer.Opacity = 0;
            HudScale.ScaleX = 0.94;
            HudScale.ScaleY = 0.94;
            Show();
            CenterOnActiveMonitor();
            AnimateIn();
        }
        else
        {
            RootContainer.BeginAnimation(OpacityProperty, null);
            RootContainer.Opacity = 1;
            HudScale.ScaleX = 1;
            HudScale.ScaleY = 1;
        }

        if (!keepOpenForHold)
        {
            _hideTimer.Interval = TimeSpan.FromMilliseconds(Math.Max(300, durationMs));
            _hideTimer.Start();
        }
    }

    public void HideAnimated()
    {
        _hideTimer.Stop();
        if (!IsVisible || _isFadingOut) return;
        _isFadingOut = true;

        var fade = new DoubleAnimation(RootContainer.Opacity, 0, TimeSpan.FromMilliseconds(160))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn }
        };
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
    }

    internal void PrepareForScreenshotCapture(HudSnapshot snapshot, HudLayout layout = HudLayout.Vertical)
    {
        _hideTimer.Stop();
        ApplySnapshotContent(snapshot, layout);
        RootContainer.Opacity = 1;
        HudScale.ScaleX = 1;
        HudScale.ScaleY = 1;
    }

    private void ApplySnapshotContent(HudSnapshot snapshot, HudLayout layout)
    {
        if (snapshot.IsBannerActive)
        {
            VerticalLayoutsList.Visibility = Visibility.Collapsed;
            HorizontalLayoutsList.Visibility = Visibility.Collapsed;
            BannerPanel.Visibility = Visibility.Visible;
            HudPill.CornerRadius = new CornerRadius(20);
            HudPill.Padding = new Thickness(12, 10, 12, 10);

            BannerTitleText.Text = snapshot.BannerTitle ?? string.Empty;
            BannerSubtitleText.Text = snapshot.BannerSubtitle ?? string.Empty;
            BannerDot.Fill = (System.Windows.Media.Brush)FindResource(
                string.Equals(snapshot.BannerTitle, "CAPS ON", StringComparison.Ordinal)
                    ? "AccentBrush"
                    : "MutedTextBrush");
        }
        else
        {
            BannerPanel.Visibility = Visibility.Collapsed;
            var tiles = new List<HudTileViewModel>(snapshot.OrderedLayouts.Count);
            for (int i = 0; i < snapshot.OrderedLayouts.Count; i++)
            {
                var item = snapshot.OrderedLayouts[i];
                tiles.Add(new HudTileViewModel(item.BadgeCode, item.NativeName, i == snapshot.HighlightIndex));
            }

            if (layout == HudLayout.Horizontal)
            {
                VerticalLayoutsList.Visibility = Visibility.Collapsed;
                HorizontalLayoutsList.Visibility = Visibility.Visible;
                HorizontalLayoutsList.ItemsSource = tiles;
                HudPill.CornerRadius = new CornerRadius(24);
                HudPill.Padding = new Thickness(12, 10, 12, 10);
            }
            else
            {
                HorizontalLayoutsList.Visibility = Visibility.Collapsed;
                VerticalLayoutsList.Visibility = Visibility.Visible;
                VerticalLayoutsList.ItemsSource = tiles;
                HudPill.CornerRadius = new CornerRadius(20);
                HudPill.Padding = new Thickness(10, 9, 10, 9);
            }
        }
    }

    private void AnimateIn()
    {
        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
        var fade = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(110)) { EasingFunction = ease };
        var sx = new DoubleAnimation(0.94, 1.0, TimeSpan.FromMilliseconds(130)) { EasingFunction = ease };
        var sy = new DoubleAnimation(0.94, 1.0, TimeSpan.FromMilliseconds(130)) { EasingFunction = ease };

        RootContainer.BeginAnimation(OpacityProperty, fade);
        HudScale.BeginAnimation(ScaleTransform.ScaleXProperty, sx);
        HudScale.BeginAnimation(ScaleTransform.ScaleYProperty, sy);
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
