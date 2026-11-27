using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Text;

namespace Piensa.App.Interop;

internal readonly record struct CaretAnchor(
    double ScreenX,
    double ScreenY,
    double CaretHeight,
    bool IsExactCaret);

/// <summary>
/// Resolves the active text typing caret position across Win32 apps, Chromium/Electron/VS Code,
/// and modern Windows 11 WinUI apps with a safe cursor fallback.
/// </summary>
internal static class CaretPositionResolver
{
    public static CaretAnchor Resolve()
    {
        nint fg = NativeMethods.GetForegroundWindow();
        if (TryGetWin32Caret(fg, out var win32Anchor))
        {
            return win32Anchor;
        }

        if (TryGetUiaCaret(out var uiaAnchor))
        {
            return uiaAnchor;
        }

        if (NativeMethods.GetCursorPos(out var cursor))
        {
            return new CaretAnchor(cursor.X + 12, cursor.Y + 18, 18, IsExactCaret: false);
        }

        return new CaretAnchor(SystemParameters.PrimaryScreenWidth / 2.0, SystemParameters.PrimaryScreenHeight / 2.0, 18, IsExactCaret: false);
    }

    private static bool TryGetWin32Caret(nint fg, out CaretAnchor anchor)
    {
        anchor = default;
        if (fg == nint.Zero) return false;

        nint target = TsfProfileSwitcher.ResolveTargetWindow(fg);
        uint threadId = NativeMethods.GetWindowThreadProcessId(target, out _);
        if (threadId == 0)
        {
            threadId = NativeMethods.GetWindowThreadProcessId(fg, out _);
        }
        if (threadId == 0) return false;

        var gui = new NativeMethods.GUITHREADINFO { cbSize = Marshal.SizeOf<NativeMethods.GUITHREADINFO>() };
        if (!NativeMethods.GetGUIThreadInfo(threadId, ref gui) || gui.hwndCaret == nint.Zero)
        {
            return false;
        }

        int width = gui.rcCaret.Right - gui.rcCaret.Left;
        int height = gui.rcCaret.Bottom - gui.rcCaret.Top;
        if (width <= 0 && height <= 0)
        {
            return false;
        }

        var topLeft = new NativeMethods.POINT { X = gui.rcCaret.Left, Y = gui.rcCaret.Top };
        if (!NativeMethods.ClientToScreen(gui.hwndCaret, ref topLeft))
        {
            return false;
        }

        anchor = new CaretAnchor(topLeft.X, topLeft.Y, Math.Max(14, height), IsExactCaret: true);
        return true;
    }

    private static bool TryGetUiaCaret(out CaretAnchor anchor)
    {
        anchor = default;
        try
        {
            var focused = AutomationElement.FocusedElement;
            if (focused is null) return false;

            if (focused.TryGetCurrentPattern(TextPattern.Pattern, out object? p1Obj) && p1Obj is TextPattern tp1)
            {
                var selection = tp1.GetSelection();
                if (selection is { Length: > 0 })
                {
                    var rects = selection[0].GetBoundingRectangles();
                    if (rects is { Length: > 0 } && IsValidRect(rects[0]))
                    {
                        anchor = new CaretAnchor(rects[0].Left, rects[0].Top, Math.Max(14, rects[0].Height), IsExactCaret: true);
                        return true;
                    }
                }
            }

            var bounds = focused.Current.BoundingRectangle;
            if (IsValidRect(bounds) && bounds.Height is >= 16 and <= 72 && bounds.Width <= 1200)
            {
                anchor = new CaretAnchor(bounds.Left + 10, bounds.Top, bounds.Height, IsExactCaret: false);
                return true;
            }
        }
        catch
        {
            // UIA can throw ElementNotAvailable or COMException during rapid focus switches
        }

        return false;
    }

    private static bool IsValidRect(Rect rect) =>
        !rect.IsEmpty &&
        !double.IsNaN(rect.Left) && !double.IsInfinity(rect.Left) &&
        !double.IsNaN(rect.Top) && !double.IsInfinity(rect.Top) &&
        (rect.Left != 0 || rect.Top != 0);
}
