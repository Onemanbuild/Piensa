using Piensa.Core.Models;

namespace Piensa.Core.Services;

/// <summary>
/// Provides live-switchable English, Thai, and Lao localization strings for Piensa Settings and Tray UI.
/// </summary>
public sealed class LocalizationService
{
    private static readonly IReadOnlyDictionary<string, string> EnStrings = new Dictionary<string, string>
    {
        ["AppTitle"] = "Piensa",
        ["VersionBadge"] = "v1.0",
        ["PreviewHud"] = "Preview HUD",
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
        ["SpeedLabel"] = "HUD Speed",
        ["SpeedFast"] = "Fast",
        ["SpeedNormal"] = "Normal",
        ["SpeedSlow"] = "Slow",
        ["UiLanguageLabel"] = "UI Language",
        ["StartWithWindows"] = "Start with Windows",
        ["ShowOnExternalSwitch"] = "Show on Win+Space",
        ["TrayOpenSettings"] = "Open Settings",
        ["TrayPreviewHud"] = "Preview HUD",
        ["TrayPause"] = "Pause Switching",
        ["TrayResume"] = "Resume Switching",
        ["TrayQuit"] = "Quit Piensa",
        ["CapsOn"] = "CAPS ON",
        ["CapsOff"] = "CAPS OFF",
        ["CapsLockStatusSub"] = "Caps Lock",
        ["ErrorInvalidShortcut"] = "Invalid key combination",
        ["ErrorModifierOnlyNeedsTwo"] = "Combine 2+ modifier keys",
        ["ErrorUnsafeSingleKey"] = "Pick Caps, `, F1–F12, or add Ctrl/Alt",
        ["ErrorShiftOnlyUnsafe"] = "Add Ctrl/Alt or pick a function key"
    };

    private static readonly IReadOnlyDictionary<string, string> ThStrings = new Dictionary<string, string>
    {
        ["AppTitle"] = "Piensa",
        ["VersionBadge"] = "v1.0",
        ["PreviewHud"] = "ดูตัวอย่าง HUD",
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
        ["SpeedLabel"] = "ความเร็วป๊อปอัป",
        ["SpeedFast"] = "เร็ว",
        ["SpeedNormal"] = "ปกติ",
        ["SpeedSlow"] = "ช้า",
        ["UiLanguageLabel"] = "ภาษาแอป",
        ["StartWithWindows"] = "เปิดพร้อม Windows",
        ["ShowOnExternalSwitch"] = "แสดงเมื่อกด Win+Space",
        ["TrayOpenSettings"] = "เปิดหน้าตั้งค่า",
        ["TrayPreviewHud"] = "ดูตัวอย่าง HUD",
        ["TrayPause"] = "พักการทำงาน",
        ["TrayResume"] = "กลับมาทำงาน",
        ["TrayQuit"] = "ออกจาก Piensa",
        ["CapsOn"] = "CAPS ON",
        ["CapsOff"] = "CAPS OFF",
        ["CapsLockStatusSub"] = "Caps Lock",
        ["ErrorInvalidShortcut"] = "ชุดปุ่มไม่ถูกต้อง",
        ["ErrorModifierOnlyNeedsTwo"] = "ต้องกดปุ่มเสริมอย่างน้อย 2 ปุ่ม",
        ["ErrorUnsafeSingleKey"] = "เลือก Caps, `, F1–F12 หรือกดคู่ Ctrl/Alt",
        ["ErrorShiftOnlyUnsafe"] = "ใช้คู่ Ctrl/Alt เพื่อไม่ให้ชนการพิมพ์"
    };

    private static readonly IReadOnlyDictionary<string, string> LoStrings = new Dictionary<string, string>
    {
        ["AppTitle"] = "Piensa",
        ["VersionBadge"] = "v1.0",
        ["PreviewHud"] = "ເບິ່ງຕົວຢ່າງ HUD",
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
        ["SpeedLabel"] = "ຄວາມໄວປ໊ອບອັບ",
        ["SpeedFast"] = "ໄວ",
        ["SpeedNormal"] = "ປົກກະຕິ",
        ["SpeedSlow"] = "ຊ້າ",
        ["UiLanguageLabel"] = "ພາສາແອັບ",
        ["StartWithWindows"] = "ເປີດພ້ອມ Windows",
        ["ShowOnExternalSwitch"] = "ສະແດງເມື່ອກົດ Win+Space",
        ["TrayOpenSettings"] = "ເປີດໜ້າຕັ້ງຄ່າ",
        ["TrayPreviewHud"] = "ເບິ່ງຕົວຢ່າງ HUD",
        ["TrayPause"] = "ຢຸດຊົ່ວຄາວ",
        ["TrayResume"] = "ກັບມາໃຊ້ງານ",
        ["TrayQuit"] = "ອອກຈາກ Piensa",
        ["CapsOn"] = "CAPS ON",
        ["CapsOff"] = "CAPS OFF",
        ["CapsLockStatusSub"] = "Caps Lock",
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
