using System.Globalization;
using Piensa.Core.Models;

namespace Piensa.Core.Services;

/// <summary>
/// Maps Windows HKL keyboard layout handles to crisp, polished badge and native-script labels.
/// </summary>
public static class LayoutCatalog
{
    public static KeyboardLayoutInfo FromHkl(nint hklHandle)
    {
        ulong raw = unchecked((ulong)hklHandle.ToInt64()) & 0xFFFFFFFFUL;
        uint hkl = (uint)raw;
        int langId = (int)(raw & 0xFFFFUL);
        int primaryLangId = langId & 0x03FF;
        string id = $"0x{hkl:X8}";

        // Explicit polished display entries for primary target languages and common CJK scripts
        switch (langId)
        {
            case 0x0454: // Lao
                return new KeyboardLayoutInfo(id, hkl, langId, "lo-LA", "LA", "ລາວ", "Lao");
            case 0x041E: // Thai
                return new KeyboardLayoutInfo(id, hkl, langId, "th-TH", "TH", "ไทย", "Thai");
            case 0x0804: // Chinese (Simplified, PRC)
            case 0x1004: // Chinese (Simplified, Singapore)
                return new KeyboardLayoutInfo(id, hkl, langId, "zh-CN", "ZH", "中文", "Chinese (Simplified)");
            case 0x0404: // Chinese (Traditional, Taiwan)
            case 0x0C04: // Chinese (Traditional, Hong Kong)
            case 0x1404: // Chinese (Traditional, Macao)
                return new KeyboardLayoutInfo(id, hkl, langId, "zh-TW", "ZH", "繁體中文", "Chinese (Traditional)");
            case 0x0411: // Japanese
                return new KeyboardLayoutInfo(id, hkl, langId, "ja-JP", "JA", "日本語", "Japanese");
            case 0x0412: // Korean
                return new KeyboardLayoutInfo(id, hkl, langId, "ko-KR", "KO", "한국어", "Korean");
        }

        switch (primaryLangId)
        {
            case 0x09: // English (any region: US, UK, AU, etc.)
                return new KeyboardLayoutInfo(id, hkl, langId, "en", "EN", "English", "English");
            case 0x1E: // Thai
                return new KeyboardLayoutInfo(id, hkl, langId, "th", "TH", "ไทย", "Thai");
            case 0x54: // Lao
                return new KeyboardLayoutInfo(id, hkl, langId, "lo", "LA", "ລາວ", "Lao");
        }

        // Universal fallback for any other Windows keyboard language
        try
        {
            var culture = CultureInfo.GetCultureInfo(langId);
            string iso = culture.TwoLetterISOLanguageName;
            string badge = iso.Length >= 2 && iso != "iv"
                ? iso[..2].ToUpperInvariant()
                : $"L{primaryLangId:X2}";
            string native = string.IsNullOrWhiteSpace(culture.NativeName)
                ? culture.EnglishName
                : ToShortDisplayName(culture.NativeName);
            string english = string.IsNullOrWhiteSpace(culture.EnglishName)
                ? badge
                : ToShortDisplayName(culture.EnglishName);
            return new KeyboardLayoutInfo(id, hkl, langId, culture.Name, badge, native, english);
        }
        catch (CultureNotFoundException)
        {
            string code = $"L{primaryLangId:X2}";
            return new KeyboardLayoutInfo(id, hkl, langId, $"lcid-{langId:x4}", code, code, $"Layout 0x{langId:X4}");
        }
    }

    private static string ToShortDisplayName(string name)
    {
        int paren = name.IndexOf('(');
        string clean = paren > 0 ? name[..paren].Trim() : name.Trim();
        return clean.Length > 0 ? char.ToUpper(clean[0]) + clean[1..] : name;
    }
}
