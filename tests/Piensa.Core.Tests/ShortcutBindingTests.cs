using Piensa.Core.Models;
using Xunit;

namespace Piensa.Core.Tests;

public sealed class ShortcutBindingTests
{
    [Fact]
    public void Presets_PassValidation()
    {
        Assert.True(ShortcutBinding.TryValidate(ShortcutBinding.CapsLockPreset, out _));
        Assert.True(ShortcutBinding.TryValidate(ShortcutBinding.GraveAccentPreset, out _));
        Assert.True(ShortcutBinding.TryValidate(ShortcutBinding.CtrlSpacePreset, out _));
        Assert.True(ShortcutBinding.TryValidate(ShortcutBinding.AltShiftPreset, out _));
    }

    [Theory]
    [InlineData(0x41)] // 'A'
    [InlineData(0x20)] // Space
    [InlineData(0x0D)] // Enter
    public void UnsafeSingleTypingKeys_AreRejected(int vk)
    {
        var binding = new ShortcutBinding(ShortcutPreset.Custom, vk);

        bool ok = ShortcutBinding.TryValidate(binding, out string errorKey);

        Assert.False(ok);
        Assert.Equal("ErrorUnsafeSingleKey", errorKey);
    }

    [Theory]
    [InlineData(0x78)] // F9
    [InlineData(ShortcutBinding.VkPause)]
    [InlineData(ShortcutBinding.VkRMenu)]
    public void SafeSingleKeys_AreAllowed(int vk)
    {
        var binding = new ShortcutBinding(ShortcutPreset.Custom, vk);

        Assert.True(ShortcutBinding.TryValidate(binding, out _));
    }

    [Fact]
    public void ShiftPlusLetter_IsRejected_WhileCtrlPlusLetter_IsAllowed()
    {
        var shiftA = new ShortcutBinding(ShortcutPreset.Custom, 0x41, Shift: true);
        var ctrlAltK = new ShortcutBinding(ShortcutPreset.Custom, 0x4B, Ctrl: true, Alt: true);

        Assert.False(ShortcutBinding.TryValidate(shiftA, out string errorKey));
        Assert.Equal("ErrorShiftOnlyUnsafe", errorKey);
        Assert.True(ShortcutBinding.TryValidate(ctrlAltK, out _));
    }
}
