using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Piensa.App.Interop;
using Piensa.Core.Models;

namespace Piensa.App.UI;

public partial class CaretPillWindow : Window
{
    private readonly DispatcherTimer _hideTimer;
    private bool _isFadingOut;

    public CaretPillWindow()
    {
        InitializeComponent();
        _hideTimer = new DispatcherTimer(DispatcherPriority.Normal)
        {
            Interval = TimeSpan.FromMilliseconds(900)
        };
        _hideTimer.Tick += (_, _) =>
        {
            _hideTimer.Stop();
            HideAnimated();
        };
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        DwmBackdropHelper.ApplyHudNonActivatingExStyles(this);
    }

    public void Prewarm()
    {
        if (IsVisible) return;
        Left = -20000;
        Top = -20000;
        PillRoot.Opacity = 0;
        PillLabelText.Text = "EN";
        Show();
        UpdateLayout();
        Hide();
    }

    internal void ShowBadge(KeyboardLayoutInfo layout, CaretAnchor anchor, int durationMs)
    {
        _hideTimer.Stop();
        _isFadingOut = false;

        PillLabelText.Text = FormatPillLabel(layout);
        UpdateLayout();
        PositionNearCaret(anchor);

        if (!IsVisible)
        {
            PillRoot.Opacity = 0;
            PillScale.ScaleX = 0.86;
            PillScale.ScaleY = 0.86;
            Show();
            PositionNearCaret(anchor);

            var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
            var fade = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(95)) { EasingFunction = ease };
            var sx = new DoubleAnimation(0.86, 1.0, TimeSpan.FromMilliseconds(105)) { EasingFunction = ease };
            var sy = new DoubleAnimation(0.86, 1.0, TimeSpan.FromMilliseconds(105)) { EasingFunction = ease };
            Timeline.SetDesiredFrameRate(fade, 120);
            Timeline.SetDesiredFrameRate(sx, 120);
            Timeline.SetDesiredFrameRate(sy, 120);

            PillRoot.BeginAnimation(OpacityProperty, fade);
            PillScale.BeginAnimation(ScaleTransform.ScaleXProperty, sx);
            PillScale.BeginAnimation(ScaleTransform.ScaleYProperty, sy);
        }
        else
        {
            PillRoot.BeginAnimation(OpacityProperty, null);
            PillScale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
            PillScale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
            PillRoot.Opacity = 1;
            PillScale.ScaleX = 1;
            PillScale.ScaleY = 1;
        }

        _hideTimer.Interval = TimeSpan.FromMilliseconds(Math.Max(300, durationMs));
        _hideTimer.Start();
    }

    public void HideAnimated(bool fast = false)
    {
        _hideTimer.Stop();
        if (!IsVisible || _isFadingOut) return;
        _isFadingOut = true;

        int ms = fast ? 85 : 130;
        var fade = new DoubleAnimation(PillRoot.Opacity, 0, TimeSpan.FromMilliseconds(ms))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn }
        };
        Timeline.SetDesiredFrameRate(fade, 120);
        fade.Completed += (_, _) =>
        {
            if (_isFadingOut)
            {
                _isFadingOut = false;
                Hide();
            }
        };
        PillRoot.BeginAnimation(OpacityProperty, fade);
    }

    internal void PrepareForScreenshotCapture(KeyboardLayoutInfo layout)
    {
        _hideTimer.Stop();
        PillLabelText.Text = FormatPillLabel(layout);
        PillRoot.Opacity = 1;
        PillScale.ScaleX = 1;
        PillScale.ScaleY = 1;
    }

    private static string FormatPillLabel(KeyboardLayoutInfo layout) =>
        string.Equals(layout.BadgeCode, "EN", StringComparison.OrdinalIgnoreCase)
            ? "EN"
            : $"{layout.BadgeCode} · {layout.NativeName}";

    private void PositionNearCaret(CaretAnchor anchor)
    {
        Measure(new System.Windows.Size(double.PositiveInfinity, double.PositiveInfinity));
        double width = DesiredSize.Width > 0 ? DesiredSize.Width : ActualWidth;
        double height = DesiredSize.Height > 0 ? DesiredSize.Height : ActualHeight;

        var dpi = VisualTreeHelper.GetDpi(this);
        double scaleX = dpi.DpiScaleX > 0 ? dpi.DpiScaleX : 1.0;
        double scaleY = dpi.DpiScaleY > 0 ? dpi.DpiScaleY : 1.0;

        double dipX = anchor.ScreenX / scaleX;
        double dipY = anchor.ScreenY / scaleY;
        double dipCaretH = anchor.CaretHeight / scaleY;

        double targetLeft = dipX - 6;
        double targetTop = dipY + dipCaretH + 4;

        nint fg = NativeMethods.GetForegroundWindow();
        nint monitor = NativeMethods.MonitorFromWindow(fg, NativeMethods.MONITOR_DEFAULTTONEAREST);
        var info = new NativeMethods.MONITORINFO { cbSize = Marshal.SizeOf<NativeMethods.MONITORINFO>() };
        if (monitor != nint.Zero && NativeMethods.GetMonitorInfo(monitor, ref info))
        {
            double workLeft = info.rcWork.Left / scaleX;
            double workTop = info.rcWork.Top / scaleY;
            double workRight = info.rcWork.Right / scaleX;
            double workBottom = info.rcWork.Bottom / scaleY;

            // Flip above caret if placing below would clip off the bottom edge
            if (targetTop + height > workBottom)
            {
                targetTop = dipY - height - 4;
            }

            targetLeft = Math.Clamp(targetLeft, workLeft + 4, Math.Max(workLeft + 4, workRight - width - 4));
            targetTop = Math.Clamp(targetTop, workTop + 4, Math.Max(workTop + 4, workBottom - height - 4));
        }

        Left = targetLeft;
        Top = targetTop;
    }
}
