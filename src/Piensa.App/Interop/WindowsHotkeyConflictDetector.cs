using Microsoft.Win32;
using Piensa.Core.Models;

namespace Piensa.App.Interop;

/// <summary>
/// Read-only detector that warns if the chosen Piensa shortcut collides with built-in Windows/IME hotkeys.
/// Never modifies HKCU\Keyboard Layout\Toggle.
/// </summary>
internal static class WindowsHotkeyConflictDetector
{
    public static bool HasConflict(ShortcutBinding binding, IReadOnlyList<KeyboardLayoutInfo> installedLayouts)
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Keyboard Layout\Toggle", writable: false);
            string? langHotkey = key?.GetValue("Language Hotkey")?.ToString();
            string? layoutHotkey = key?.GetValue("Layout Hotkey")?.ToString();

            if (binding.Preset == ShortcutPreset.AltShift &&
                (langHotkey == "1" || layoutHotkey == "1"))
            {
                return true;
            }

            if ((binding.Preset == ShortcutPreset.GraveAccent || (!binding.IsModifierCombo && binding.VirtualKey == ShortcutBinding.VkOem3)) &&
                (langHotkey == "4" || layoutHotkey == "4"))
            {
                return true;
            }

            if (binding.Ctrl && !binding.Alt && !binding.Shift && !binding.Win &&
                binding.VirtualKey == ShortcutBinding.VkSpace &&
                installedLayouts.Any(l => l.BadgeCode == "ZH"))
            {
                return true;
            }

            return false;
        }
        catch
        {
            return false;
        }
    }
}
