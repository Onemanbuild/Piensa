namespace Piensa.Core.Models;

/// <summary>
/// Immutable snapshot rendered by the centered HUD overlay.
/// </summary>
public sealed record HudSnapshot(
    IReadOnlyList<KeyboardLayoutInfo> OrderedLayouts,
    int HighlightIndex,
    bool IsVisible,
    string? BannerTitle = null,
    string? BannerSubtitle = null,
    bool IsBannerActive = false);
