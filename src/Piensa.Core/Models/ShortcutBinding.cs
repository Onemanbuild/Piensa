namespace Piensa.Core.Models;

public enum ShortcutPreset
{
    CapsLock,
    GraveAccent,
    CtrlSpace,
    AltShift,
    Custom
}

/// <summary>
/// Represents a configured language-switching shortcut preset or custom key combination.
/// </summary>
public sealed record ShortcutBinding(
    ShortcutPreset Preset,
    int VirtualKey,
    bool Ctrl = false,
    bool Alt = false,
    bool Shift = false,
    bool Win = false)
{
    public const int VkPause = 0x13;
    public const int VkCapsLock = 0x14;
    public const int VkEscape = 0x1B;
    public const int VkSpace = 0x20;
    public const int VkInsert = 0x2D;
    public const int VkF1 = 0x70;
    public const int VkF12 = 0x7B;
    public const int VkScroll = 0x91;
    public const int VkRControl = 0xA3;
    public const int VkRMenu = 0xA5;
    public const int VkOem3 = 0xC0;

    public static ShortcutBinding CapsLockPreset { get; } =
        new(ShortcutPreset.CapsLock, VkCapsLock);

    public static ShortcutBinding GraveAccentPreset { get; } =
        new(ShortcutPreset.GraveAccent, VkOem3);

    public static ShortcutBinding CtrlSpacePreset { get; } =
        new(ShortcutPreset.CtrlSpace, VkSpace, Ctrl: true);

    public static ShortcutBinding AltShiftPreset { get; } =
        new(ShortcutPreset.AltShift, 0, Alt: true, Shift: true);

    public bool IsModifierCombo => Ctrl || Alt || Shift || Win;

    public bool IsModifierOnlyCombo => VirtualKey == 0 && IsModifierCombo;

    public bool IsCapsLock => Preset == ShortcutPreset.CapsLock || (!IsModifierCombo && VirtualKey == VkCapsLock);

    public string DisplayLabel
    {
        get
        {
            if (Preset == ShortcutPreset.CapsLock) return "Caps Lock";
            if (Preset == ShortcutPreset.GraveAccent) return "`";
            if (Preset == ShortcutPreset.CtrlSpace) return "Ctrl + Space";
            if (Preset == ShortcutPreset.AltShift) return "Alt + Shift";

            var parts = new List<string>(5);
            if (Ctrl) parts.Add("Ctrl");
            if (Alt) parts.Add("Alt");
            if (Shift) parts.Add("Shift");
            if (Win) parts.Add("Win");
            if (VirtualKey != 0)
            {
                parts.Add(FormatKeyName(VirtualKey));
            }
            return string.Join(" + ", parts);
        }
    }

    public static bool IsSafeSingleKey(int virtualKey)
    {
        if (virtualKey is VkCapsLock or VkOem3 or VkPause or VkScroll or VkInsert or VkRControl or VkRMenu)
        {
            return true;
        }
        return virtualKey is >= VkF1 and <= VkF12;
    }

    public static bool IsModifierVirtualKey(int vk) =>
        vk is 0x10 or 0x11 or 0x12 or 0xA0 or 0xA1 or 0xA2 or 0xA3 or 0xA4 or 0xA5 or 0x5B or 0x5C;

    public static bool TryValidate(ShortcutBinding? binding, out string errorKey)
    {
        if (binding is null)
        {
            errorKey = "ErrorInvalidShortcut";
            return false;
        }

        if (binding.IsModifierOnlyCombo)
        {
            int modCount = (binding.Ctrl ? 1 : 0) + (binding.Alt ? 1 : 0) + (binding.Shift ? 1 : 0) + (binding.Win ? 1 : 0);
            if (modCount < 2)
            {
                errorKey = "ErrorModifierOnlyNeedsTwo";
                return false;
            }
            errorKey = string.Empty;
            return true;
        }

        if (binding.VirtualKey <= 0 || IsModifierVirtualKey(binding.VirtualKey) && binding.IsModifierCombo)
        {
            errorKey = "ErrorInvalidShortcut";
            return false;
        }

        if (!binding.IsModifierCombo)
        {
            if (!IsSafeSingleKey(binding.VirtualKey))
            {
                errorKey = "ErrorUnsafeSingleKey";
                return false;
            }
            errorKey = string.Empty;
            return true;
        }

        // Prevent Shift + printable typing keys (e.g., Shift + A or Shift + Space) from breaking normal typing
        if (binding.Shift && !binding.Ctrl && !binding.Alt && !binding.Win && !IsSafeSingleKey(binding.VirtualKey))
        {
            errorKey = "ErrorShiftOnlyUnsafe";
            return false;
        }

        errorKey = string.Empty;
        return true;
    }

    public static string FormatKeyName(int vk) => vk switch
    {
        VkCapsLock => "Caps Lock",
        VkOem3 => "`",
        VkSpace => "Space",
        VkPause => "Pause",
        VkScroll => "Scroll Lock",
        VkInsert => "Insert",
        VkRControl => "Right Ctrl",
        VkRMenu => "Right Alt",
        >= VkF1 and <= VkF12 => $"F{vk - VkF1 + 1}",
        >= 0x30 and <= 0x39 => ((char)vk).ToString(),
        >= 0x41 and <= 0x5A => ((char)vk).ToString(),
        _ => $"Key(0x{vk:X2})"
    };
}
