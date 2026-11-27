using Piensa.Core.Models;

namespace Piensa.Core.Services;

/// <summary>
/// Provides live-switchable English, Thai, and Lao localization strings for Piensa Settings, About, and Tray UI.
/// </summary>
public sealed class LocalizationService
{
    private static readonly IReadOnlyDictionary<string, string> EnStrings = new Dictionary<string, string>
    {
        ["AppTitle"] = "Piensa",
        ["VersionBadge"] = "v1.0.0",
        ["TabSettings"] = "Settings",
        ["TabHud"] = "HUD",
        ["TabLanguages"] = "Languages",
        ["TabAbout"] = "About",
        ["PreviewHud"] = "Test Live HUD",
        ["LivePreviewLabel"] = "LIVE HUD PREVIEW",
        ["HudStyleSection"] = "HUD Style",
        ["AppSystemSection"] = "App & System",
        ["SwitchingActiveLabel"] = "Enable language switching",
        ["ShortcutSection"] = "Shortcut",
        ["PresetCapsLock"] = "Caps Lock",
        ["PresetGrave"] = "` (Grave)",
        ["PresetCtrlSpace"] = "Ctrl + Space",
        ["PresetAltShift"] = "Alt + Shift",
        ["CustomShortcut"] = "Custom",
        ["PressKeysPrompt"] = "Press keys… (Esc cancel)",
        ["CapsLockHoldChip"] = "Hold 0.35s = CAPS LOCK",
        ["ConflictWarning"] = "Conflicts with Windows hotkey",
        ["ActiveBadge"] = "Active",
        ["PausedBadge"] = "Paused",
        ["LanguagesSection"] = "Languages",
        ["DetectedCountFmt"] = "{0} detected",
        ["MinTwoLanguagesNote"] = "Keep 2+ enabled",
        ["AppearanceSection"] = "Appearance & App",
        ["ThemeLabel"] = "Theme",
        ["ThemeSystem"] = "System",
        ["ThemeLight"] = "Light",
        ["ThemeDark"] = "Dark",
        ["AccentLabel"] = "Accent",
        ["AccentCobalt"] = "Cobalt",
        ["AccentIndigo"] = "Indigo",
        ["AccentEmerald"] = "Emerald",
        ["AccentRose"] = "Rose",
        ["AccentSystem"] = "Windows",
        ["SpeedLabel"] = "HUD Speed",
        ["SpeedFast"] = "Fast",
        ["SpeedNormal"] = "Normal",
        ["SpeedSlow"] = "Slow",
        ["HudLayoutLabel"] = "HUD Layout",
        ["LayoutVertical"] = "Vertical (Mac)",
        ["LayoutHorizontal"] = "Horizontal",
        ["UiLanguageLabel"] = "UI Language",
        ["StartWithWindows"] = "Start with Windows",
        ["ShowOnExternalSwitch"] = "Show on Win+Space",
        ["ShowCaretIndicator"] = "Show floating caret pill",
        ["TrayOpenSettings"] = "Open Settings",
        ["TrayPreviewHud"] = "Preview HUD",
        ["TrayAbout"] = "About Piensa",
        ["TrayPause"] = "Pause Switching",
        ["TrayResume"] = "Resume Switching",
        ["TrayQuit"] = "Quit Piensa",
        ["CapsOn"] = "CAPS ON",
        ["CapsOff"] = "CAPS OFF",
        ["CapsLockStatusSub"] = "Caps Lock",
        ["AppTagline"] = "macOS-style centered language switcher for Windows 11",
        ["FooterCredit"] = "Crafted by Onemanbuild · MIT",
        ["AboutCreatorTitle"] = "Onemanbuild",
        ["AboutCreatorRole"] = "Creator & Maintainer · Open Source",
        ["AboutGitHub"] = "GitHub",
        ["AboutReleases"] = "Releases",
        ["AboutReportIssue"] = "Report Issue",
        ["AboutQuickGuideTitle"] = "Controls",
        ["GuideTapKey"] = "Tap",
        ["GuideTapDesc"] = "Switch 2 recent",
        ["GuideHoldKey"] = "Repeat / Hold",
        ["GuideHoldDesc"] = "Pick any language",
        ["GuideCapsKey"] = "Hold Caps",
        ["GuideCapsDesc"] = "Toggle CAPS LOCK",
        ["AboutCreditsTitle"] = "Credits & Stack",
        ["CreditLicenseLabel"] = "License",
        ["CreditLicenseValue"] = "MIT License © 2026 Onemanbuild",
        ["CreditFontsLabel"] = "Typography",
        ["CreditFontsValue"] = "Plus Jakarta Sans · IBM Plex Sans Thai · Noto Sans Lao",
        ["CreditRuntimeLabel"] = "Platform",
        ["CreditRuntimeValue"] = ".NET 8 · WPF Native Win32",
        ["ErrorInvalidShortcut"] = "Invalid key combination",
        ["ErrorModifierOnlyNeedsTwo"] = "Combine 2+ modifier keys",
        ["ErrorUnsafeSingleKey"] = "Pick Caps, `, F1–F12, or add Ctrl/Alt",
        ["ErrorShiftOnlyUnsafe"] = "Add Ctrl/Alt or pick a function key"
    };

    private static readonly IReadOnlyDictionary<string, string> ThStrings = new Dictionary<string, string>
    {
        ["AppTitle"] = "Piensa",
        ["VersionBadge"] = "v1.0.0",
        ["TabSettings"] = "ตั้งค่า",
        ["TabHud"] = "ป๊อปอัป",
        ["TabLanguages"] = "ภาษา",
        ["TabAbout"] = "เกี่ยวกับ",
        ["PreviewHud"] = "ทดสอบบนหน้าจอ",
        ["LivePreviewLabel"] = "ตัวอย่างป๊อปอัป",
        ["HudStyleSection"] = "สไตล์ป๊อปอัป",
        ["AppSystemSection"] = "แอปและระบบ",
        ["SwitchingActiveLabel"] = "เปิดใช้งานการสลับภาษา",
        ["ShortcutSection"] = "ปุ่มลัด",
        ["PresetCapsLock"] = "Caps Lock",
        ["PresetGrave"] = "` (ตัวหนอน)",
        ["PresetCtrlSpace"] = "Ctrl + Space",
        ["PresetAltShift"] = "Alt + Shift",
        ["CustomShortcut"] = "ตั้งเอง",
        ["PressKeysPrompt"] = "กดปุ่มที่ต้องการ… (Esc ยกเลิก)",
        ["CapsLockHoldChip"] = "กดค้าง 0.35 วิ = CAPS LOCK",
        ["ConflictWarning"] = "ชนกับปุ่มลัดเดิมของ Windows",
        ["ActiveBadge"] = "ทำงานอยู่",
        ["PausedBadge"] = "พักชั่วคราว",
        ["LanguagesSection"] = "ภาษาคีย์บอร์ด",
        ["DetectedCountFmt"] = "พบ {0} ภาษา",
        ["MinTwoLanguagesNote"] = "เปิดอย่างน้อย 2 ภาษา",
        ["AppearanceSection"] = "หน้าตาและการทำงาน",
        ["ThemeLabel"] = "ธีม",
        ["ThemeSystem"] = "ตามระบบ",
        ["ThemeLight"] = "สว่าง",
        ["ThemeDark"] = "มืด",
        ["AccentLabel"] = "สีเน้น",
        ["AccentCobalt"] = "น้ำเงิน",
        ["AccentIndigo"] = "ม่วงคราม",
        ["AccentEmerald"] = "เขียวมรกต",
        ["AccentRose"] = "ชมพูโรส",
        ["AccentSystem"] = "สีระบบ",
        ["SpeedLabel"] = "ความเร็วป๊อปอัป",
        ["SpeedFast"] = "เร็ว",
        ["SpeedNormal"] = "ปกติ",
        ["SpeedSlow"] = "ช้า",
        ["HudLayoutLabel"] = "รูปแบบป๊อปอัป",
        ["LayoutVertical"] = "แนวตั้ง (Mac)",
        ["LayoutHorizontal"] = "แนวนอน",
        ["UiLanguageLabel"] = "ภาษาแอป",
        ["StartWithWindows"] = "เปิดพร้อม Windows",
        ["ShowOnExternalSwitch"] = "แสดงเมื่อกด Win+Space",
        ["ShowCaretIndicator"] = "แสดงป้ายจิ๋วตามจุดเคอร์เซอร์พิมพ์",
        ["TrayOpenSettings"] = "เปิดหน้าตั้งค่า",
        ["TrayPreviewHud"] = "ดูตัวอย่าง HUD",
        ["TrayAbout"] = "เกี่ยวกับ Piensa",
        ["TrayPause"] = "พักการทำงาน",
        ["TrayResume"] = "กลับมาทำงาน",
        ["TrayQuit"] = "ออกจาก Piensa",
        ["CapsOn"] = "CAPS ON",
        ["CapsOff"] = "CAPS OFF",
        ["CapsLockStatusSub"] = "Caps Lock",
        ["AppTagline"] = "ป๊อปอัปสลับภาษากลางจอสไตล์ Mac สำหรับ Windows 11",
        ["FooterCredit"] = "สร้างโดย Onemanbuild · MIT",
        ["AboutCreatorTitle"] = "Onemanbuild",
        ["AboutCreatorRole"] = "ผู้สร้างและดูแลโปรเจกต์ · Open Source",
        ["AboutGitHub"] = "GitHub",
        ["AboutReleases"] = "ดาวน์โหลด",
        ["AboutReportIssue"] = "แจ้งปัญหา",
        ["AboutQuickGuideTitle"] = "วิธีใช้งานด่วน",
        ["GuideTapKey"] = "กดสั้น",
        ["GuideTapDesc"] = "สลับ 2 ภาษาล่าสุด",
        ["GuideHoldKey"] = "กดย้ำ / ค้าง",
        ["GuideHoldDesc"] = "เลือกภาษาในแถบ",
        ["GuideCapsKey"] = "กด Caps ค้าง",
        ["GuideCapsDesc"] = "เปิด-ปิด CAPS LOCK",
        ["AboutCreditsTitle"] = "เครดิตและเทคโนโลยี",
        ["CreditLicenseLabel"] = "สัญญาอนุญาต",
        ["CreditLicenseValue"] = "MIT License © 2026 Onemanbuild",
        ["CreditFontsLabel"] = "ฟอนต์ที่ใช้",
        ["CreditFontsValue"] = "Plus Jakarta Sans · IBM Plex Sans Thai · Noto Sans Lao",
        ["CreditRuntimeLabel"] = "ระบบ",
        ["CreditRuntimeValue"] = ".NET 8 · WPF Native Win32",
        ["ErrorInvalidShortcut"] = "ชุดปุ่มไม่ถูกต้อง",
        ["ErrorModifierOnlyNeedsTwo"] = "ต้องกดปุ่มเสริมอย่างน้อย 2 ปุ่ม",
        ["ErrorUnsafeSingleKey"] = "เลือก Caps, `, F1–F12 หรือกดคู่ Ctrl/Alt",
        ["ErrorShiftOnlyUnsafe"] = "ใช้คู่ Ctrl/Alt เพื่อไม่ให้ชนการพิมพ์"
    };

    private static readonly IReadOnlyDictionary<string, string> LoStrings = new Dictionary<string, string>
    {
        ["AppTitle"] = "Piensa",
        ["VersionBadge"] = "v1.0.0",
        ["TabSettings"] = "ຕັ້ງຄ່າ",
        ["TabHud"] = "HUD",
        ["TabLanguages"] = "ພາສາ",
        ["TabAbout"] = "ກ່ຽວກັບ",
        ["PreviewHud"] = "ທົດລອງໜ້າຈໍ",
        ["LivePreviewLabel"] = "ຕົວຢ່າງປ໊ອບອັບ",
        ["HudStyleSection"] = "ສະໄຕລ໌ປ໊ອບອັບ",
        ["AppSystemSection"] = "ແອັບ ແລະ ລະບົບ",
        ["SwitchingActiveLabel"] = "ເປີດໃຊ້ງານການສະຫຼັບພາສາ",
        ["ShortcutSection"] = "ປຸ່ມລັດ",
        ["PresetCapsLock"] = "Caps Lock",
        ["PresetGrave"] = "` (ສະຫຼັບ)",
        ["PresetCtrlSpace"] = "Ctrl + Space",
        ["PresetAltShift"] = "Alt + Shift",
        ["CustomShortcut"] = "ຕັ້ງເອງ",
        ["PressKeysPrompt"] = "ກົດປຸ່ມທີ່ຕ້ອງການ… (Esc ຍົກເລີກ)",
        ["CapsLockHoldChip"] = "ກົດຄ້າງ 0.35 ວິ = CAPS LOCK",
        ["ConflictWarning"] = "ຊົນກັບປຸ່ມລັດເດີມຂອງ Windows",
        ["ActiveBadge"] = "ກຳລັງໃຊ້ງານ",
        ["PausedBadge"] = "ຢຸດຊົ່ວຄາວ",
        ["LanguagesSection"] = "ພາສາແປ້ນພິມ",
        ["DetectedCountFmt"] = "ພົບ {0} ພາສາ",
        ["MinTwoLanguagesNote"] = "ເປີດຢ່າງໜ້ອຍ 2 ພາສາ",
        ["AppearanceSection"] = "ຮູບແບບ ແລະ ລະບົບ",
        ["ThemeLabel"] = "ທີມ",
        ["ThemeSystem"] = "ຕາມລະບົບ",
        ["ThemeLight"] = "ສະຫວ່າງ",
        ["ThemeDark"] = "ມືດ",
        ["AccentLabel"] = "ສີເນັ້ນ",
        ["AccentCobalt"] = "ຟ້າໂຄບອລ",
        ["AccentIndigo"] = "ມ່ວງຄາມ",
        ["AccentEmerald"] = "ຂຽວມໍລະກົດ",
        ["AccentRose"] = "ບົວໂຣສ",
        ["AccentSystem"] = "ສີລະບົບ",
        ["SpeedLabel"] = "ຄວາມໄວປ໊ອບອັບ",
        ["SpeedFast"] = "ໄວ",
        ["SpeedNormal"] = "ປົກກະຕິ",
        ["SpeedSlow"] = "ຊ້າ",
        ["HudLayoutLabel"] = "ຮູບແບບປ໊ອບອັບ",
        ["LayoutVertical"] = "ແນວຕັ້ງ (Mac)",
        ["LayoutHorizontal"] = "ແນວນອນ",
        ["UiLanguageLabel"] = "ພາສາແອັບ",
        ["StartWithWindows"] = "ເປີດພ້ອມ Windows",
        ["ShowOnExternalSwitch"] = "ສະແດງເມື່ອກົດ Win+Space",
        ["ShowCaretIndicator"] = "ສະແດງປ້າຍນ້ອຍຕາມເຄີເຊີພິມ",
        ["TrayOpenSettings"] = "ເປີດໜ້າຕັ້ງຄ່າ",
        ["TrayPreviewHud"] = "ເບິ່ງຕົວຢ່າງ HUD",
        ["TrayAbout"] = "ກ່ຽວກັບ Piensa",
        ["TrayPause"] = "ຢຸດຊົ່ວຄາວ",
        ["TrayResume"] = "ກັບມາໃຊ້ງານ",
        ["TrayQuit"] = "ອອກຈາກ Piensa",
        ["CapsOn"] = "CAPS ON",
        ["CapsOff"] = "CAPS OFF",
        ["CapsLockStatusSub"] = "Caps Lock",
        ["AppTagline"] = "ປ໊ອບອັບສະຫຼັບພາສາກາງຈໍສະໄຕລ໌ Mac ສຳລັບ Windows 11",
        ["FooterCredit"] = "ສ້າງໂດຍ Onemanbuild · MIT",
        ["AboutCreatorTitle"] = "Onemanbuild",
        ["AboutCreatorRole"] = "ຜູ້ສ້າງ ແລະ ພັດທະນາ · Open Source",
        ["AboutGitHub"] = "GitHub",
        ["AboutReleases"] = "ດາວໂຫຼດ",
        ["AboutReportIssue"] = "ແຈ້ງບັນຫາ",
        ["AboutQuickGuideTitle"] = "ວິທີໃຊ້ງານດ່ວນ",
        ["GuideTapKey"] = "ກົດສັ້ນ",
        ["GuideTapDesc"] = "ສະຫຼັບ 2 ພາສາຫຼ້າສຸດ",
        ["GuideHoldKey"] = "ກົດຊ້ຳ / ຄ້າງ",
        ["GuideHoldDesc"] = "ເລືອກພາສາໃນແຖບ",
        ["GuideCapsKey"] = "ກົດ Caps ຄ້າງ",
        ["GuideCapsDesc"] = "ເປີດ-ປິດ CAPS LOCK",
        ["AboutCreditsTitle"] = "ເຄຣດິດ ແລະ ເຕັກໂນໂລຊີ",
        ["CreditLicenseLabel"] = "ໃບອະນຸຍາດ",
        ["CreditLicenseValue"] = "MIT License © 2026 Onemanbuild",
        ["CreditFontsLabel"] = "ຟອນຕ໌ທີ່ໃຊ້",
        ["CreditFontsValue"] = "Plus Jakarta Sans · IBM Plex Sans Thai · Noto Sans Lao",
        ["CreditRuntimeLabel"] = "ລະບົບ",
        ["CreditRuntimeValue"] = ".NET 8 · WPF Native Win32",
        ["ErrorInvalidShortcut"] = "ປຸ່ມລັດບໍ່ຖືກຕ້ອງ",
        ["ErrorModifierOnlyNeedsTwo"] = "ຕ້ອງກົດປຸ່ມເສີມຢ່າງໜ້ອຍ 2 ປຸ່ມ",
        ["ErrorUnsafeSingleKey"] = "ເລືອກ Caps, `, F1–F12 ຫຼືໃຊ້ຄູ່ Ctrl/Alt",
        ["ErrorShiftOnlyUnsafe"] = "ໃຊ້ຄູ່ Ctrl/Alt ເພື່ອບໍ່ໃຫ້ຊົນການພິມ"
    };

    private UiLanguage _currentLanguage;

    public LocalizationService(UiLanguage initialLanguage = UiLanguage.En)
    {
        _currentLanguage = initialLanguage;
    }

    public UiLanguage CurrentLanguage
    {
        get => _currentLanguage;
        set
        {
            if (_currentLanguage == value) return;
            _currentLanguage = value;
            LanguageChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public event EventHandler? LanguageChanged;

    public IReadOnlyCollection<string> AllKeys { get; } = EnStrings.Keys.ToArray();

    public string Get(string key)
    {
        var dict = GetDictionary(_currentLanguage);
        if (dict.TryGetValue(key, out var val)) return val;
        return EnStrings.TryGetValue(key, out var fallback) ? fallback : key;
    }

    public string Format(string key, params object[] args) =>
        string.Format(Get(key), args);

    public IReadOnlyDictionary<string, string> GetDictionary(UiLanguage lang) => lang switch
    {
        UiLanguage.Th => ThStrings,
        UiLanguage.Lo => LoStrings,
        _ => EnStrings
    };
}
