using Piensa.Core.Services;
using Xunit;

namespace Piensa.Core.Tests;

public sealed class LayoutCatalogTests
{
    [Theory]
    [InlineData(0x04090409, "EN", "English")]
    [InlineData(0x041E041E, "TH", "ไทย")]
    [InlineData(0x04540454, "LA", "ລາວ")]
    [InlineData(0x08040804, "ZH", "中文")]
    [InlineData(0x04040404, "ZH", "繁體中文")]
    [InlineData(0x04110411, "JA", "日本語")]
    public void FromHkl_MapsKnownLayoutsCleanly(uint hklValue, string expectedBadge, string expectedNative)
    {
        var info = LayoutCatalog.FromHkl(unchecked((nint)hklValue));

        Assert.Equal(expectedBadge, info.BadgeCode);
        Assert.Equal(expectedNative, info.NativeName);
        Assert.Equal($"0x{hklValue:X8}", info.Id);
    }

    [Fact]
    public void FromHkl_UnknownLcid_DoesNotThrowAndReturnsFallback()
    {
        var info = LayoutCatalog.FromHkl(unchecked((nint)0x99999999));

        Assert.False(string.IsNullOrWhiteSpace(info.BadgeCode));
        Assert.False(string.IsNullOrWhiteSpace(info.NativeName));
    }
}
