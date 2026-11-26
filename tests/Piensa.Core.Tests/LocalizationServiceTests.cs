using Piensa.Core.Models;
using Piensa.Core.Services;
using Xunit;

namespace Piensa.Core.Tests;

public sealed class LocalizationServiceTests
{
    [Theory]
    [InlineData(UiLanguage.En)]
    [InlineData(UiLanguage.Th)]
    [InlineData(UiLanguage.Lo)]
    public void AllKeys_ExistAndAreNonEmpty_ForAllLanguages(UiLanguage lang)
    {
        var service = new LocalizationService(lang);
        var dict = service.GetDictionary(lang);

        foreach (string key in service.AllKeys)
        {
            Assert.True(dict.ContainsKey(key), $"Missing key '{key}' in {lang}");
            Assert.False(string.IsNullOrWhiteSpace(dict[key]), $"Empty value for '{key}' in {lang}");
        }
    }

    [Fact]
    public void ChangingLanguage_FiresLanguageChangedEvent()
    {
        var service = new LocalizationService(UiLanguage.En);
        bool fired = false;
        service.LanguageChanged += (_, _) => fired = true;

        service.CurrentLanguage = UiLanguage.Lo;

        Assert.True(fired);
        Assert.Equal("ປຸ່ມລັດ", service.Get("ShortcutSection"));
    }
}
