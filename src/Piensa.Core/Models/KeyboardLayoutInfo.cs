namespace Piensa.Core.Models;

/// <summary>
/// Represents an installed Windows keyboard layout with display metadata for the HUD and Settings UI.
/// </summary>
public sealed record KeyboardLayoutInfo(
    string Id,
    uint Hkl,
    int LanguageId,
    string LanguageTag,
    string BadgeCode,
    string NativeName,
    string EnglishName);
