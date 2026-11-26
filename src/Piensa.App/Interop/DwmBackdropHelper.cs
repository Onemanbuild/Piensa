using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace Piensa.App.Interop;

/// <summary>
/// Applies Windows 11 DWM rounded corners, immersive dark title bar, and Mica backdrop to windows.
/// </summary>
internal static class DwmBackdropHelper
{
    public static void ApplySettingsWindowBackdrop(Window window, bool isDark)
    {
        if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22000))
        {
            return;
        }

        var helper = new WindowInteropHelper(window);
        if (helper.Handle == nint.Zero) return;

        int darkVal = isDark ? 1 : 0;
        NativeMethods.DwmSetWindowAttribute(
            helper.Handle,
            NativeMethods.DWMWA_USE_IMMERSIVE_DARK_MODE,
            ref darkVal,
            Marshal.SizeOf<int>());

        int corner = NativeMethods.DWMWCP_ROUND;
        NativeMethods.DwmSetWindowAttribute(
            helper.Handle,
            NativeMethods.DWMWA_WINDOW_CORNER_PREFERENCE,
            ref corner,
            Marshal.SizeOf<int>());

        if (OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22621))
        {
            int backdrop = NativeMethods.DWMSBT_MAINWINDOW;
            NativeMethods.DwmSetWindowAttribute(
                helper.Handle,
                NativeMethods.DWMWA_SYSTEMBACKDROP_TYPE,
                ref backdrop,
                Marshal.SizeOf<int>());
        }
    }

    public static void ApplyHudNonActivatingExStyles(Window hudWindow)
    {
        var helper = new WindowInteropHelper(hudWindow);
        if (helper.Handle == nint.Zero) return;

        nint current = NativeMethods.GetWindowLongPtr(helper.Handle, NativeMethods.GWL_EXSTYLE);
        long updated = current.ToInt64()
            | NativeMethods.WS_EX_NOACTIVATE
            | NativeMethods.WS_EX_TOOLWINDOW
            | NativeMethods.WS_EX_TOPMOST
            | NativeMethods.WS_EX_TRANSPARENT;
        NativeMethods.SetWindowLongPtr(helper.Handle, NativeMethods.GWL_EXSTYLE, new nint(updated));
    }
}
