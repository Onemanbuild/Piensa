using System.Runtime.InteropServices;
using System.Text;

namespace Piensa.App.Interop;

/// <summary>
/// Switches the foreground application's keyboard layout / IME profile across Win32, Chromium, and UWP/WinUI windows.
/// </summary>
internal static class TsfProfileSwitcher
{
    public static nint ResolveTargetWindow(nint foregroundHwnd)
    {
        if (foregroundHwnd == nint.Zero)
        {
            return nint.Zero;
        }

        // UWP / WinUI apps host input inside a CoreWindow child of ApplicationFrameWindow
        var className = new StringBuilder(64);
        if (NativeMethods.GetClassName(foregroundHwnd, className, className.Capacity) > 0 &&
            string.Equals(className.ToString(), "ApplicationFrameWindow", StringComparison.Ordinal))
        {
            nint coreWindow = nint.Zero;
            NativeMethods.EnumChildWindows(foregroundHwnd, (child, _) =>
            {
                var childClass = new StringBuilder(64);
                if (NativeMethods.GetClassName(child, childClass, childClass.Capacity) > 0 &&
                    string.Equals(childClass.ToString(), "Windows.UI.Core.CoreWindow", StringComparison.Ordinal))
                {
                    coreWindow = child;
                    return false;
                }
                return true;
            }, nint.Zero);

            if (coreWindow != nint.Zero)
            {
                return coreWindow;
            }
        }

        uint threadId = NativeMethods.GetWindowThreadProcessId(foregroundHwnd, out _);
        if (threadId != 0)
        {
            var gui = new NativeMethods.GUITHREADINFO { cbSize = Marshal.SizeOf<NativeMethods.GUITHREADINFO>() };
            if (NativeMethods.GetGUIThreadInfo(threadId, ref gui) && gui.hwndFocus != nint.Zero)
            {
                return gui.hwndFocus;
            }
        }

        return foregroundHwnd;
    }

    public static bool SwitchForegroundLayout(uint targetHkl)
    {
        nint fg = NativeMethods.GetForegroundWindow();
        if (fg == nint.Zero)
        {
            return false;
        }

        nint target = ResolveTargetWindow(fg);
        nint hklParam = unchecked((nint)(long)targetHkl);

        bool posted = NativeMethods.PostMessage(target, NativeMethods.WM_INPUTLANGCHANGEREQUEST, nint.Zero, hklParam);
        if (target != fg)
        {
            NativeMethods.PostMessage(fg, NativeMethods.WM_INPUTLANGCHANGEREQUEST, nint.Zero, hklParam);
        }

        return posted;
    }

    public static void SendSyntheticCapsLockToggle()
    {
        var inputs = new NativeMethods.INPUT[2];
        inputs[0] = new NativeMethods.INPUT
        {
            type = NativeMethods.INPUT_KEYBOARD,
            u = new NativeMethods.InputUnion
            {
                ki = new NativeMethods.KEYBDINPUT
                {
                    wVk = (ushort)NativeMethods.VK_CAPITAL,
                    dwFlags = 0
                }
            }
        };
        inputs[1] = new NativeMethods.INPUT
        {
            type = NativeMethods.INPUT_KEYBOARD,
            u = new NativeMethods.InputUnion
            {
                ki = new NativeMethods.KEYBDINPUT
                {
                    wVk = (ushort)NativeMethods.VK_CAPITAL,
                    dwFlags = NativeMethods.KEYEVENTF_KEYUP
                }
            }
        };

        NativeMethods.SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<NativeMethods.INPUT>());
    }

    public static bool IsCapsLockCurrentlyOn() =>
        (NativeMethods.GetKeyState(NativeMethods.VK_CAPITAL) & 0x0001) != 0;
}
