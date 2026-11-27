using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Piensa.App.UI;
using Piensa.App.UI.Controls;
using Piensa.Core.Models;
using Piensa.Core.Services;
using Color = System.Windows.Media.Color;

namespace Piensa.App.Services;

/// <summary>
/// Off-screen screenshot and vector brand asset renderer invoked via `--capture-screenshots` / `--export-brand-assets`.
/// </summary>
internal static class ScreenshotExporter
{
    public static void ExportBrandAssets(string icoPath, string logoPngPath)
    {
        var sizes = new[] { 16, 24, 32, 48, 256 };
        var frames = new List<byte[]>(sizes.Length);

        foreach (int sz in sizes)
        {
            frames.Add(RenderLogoPngBytes(sz));
        }

        string? icoDir = Path.GetDirectoryName(icoPath);
        if (!string.IsNullOrWhiteSpace(icoDir)) Directory.CreateDirectory(icoDir);
        using (var fs = File.Create(icoPath))
        using (var bw = new BinaryWriter(fs))
        {
            bw.Write((ushort)0);
            bw.Write((ushort)1);
            bw.Write((ushort)sizes.Length);
            int offset = 6 + 16 * sizes.Length;
            for (int i = 0; i < sizes.Length; i++)
            {
                int sz = sizes[i];
                byte[] bytes = frames[i];
                bw.Write((byte)(sz & 0xFF)); // 256 -> 0 per ICO spec
                bw.Write((byte)(sz & 0xFF));
                bw.Write((byte)0);
                bw.Write((byte)0);
                bw.Write((ushort)1);
                bw.Write((ushort)32);
                bw.Write((uint)bytes.Length);
                bw.Write((uint)offset);
                offset += bytes.Length;
            }
            foreach (byte[] bytes in frames)
            {
                bw.Write(bytes);
            }
        }

        string? pngDir = Path.GetDirectoryName(logoPngPath);
        if (!string.IsNullOrWhiteSpace(pngDir)) Directory.CreateDirectory(pngDir);
        File.WriteAllBytes(logoPngPath, RenderLogoPngBytes(512));
    }

    private static byte[] RenderLogoPngBytes(int pixelSize)
    {
        var logo = new PiensaLogoMark
        {
            Width = pixelSize,
            Height = pixelSize
        };
        logo.Measure(new System.Windows.Size(pixelSize, pixelSize));
        logo.Arrange(new Rect(0, 0, pixelSize, pixelSize));
        logo.UpdateLayout();

        var rtb = new RenderTargetBitmap(pixelSize, pixelSize, 96.0, 96.0, PixelFormats.Pbgra32);
        rtb.Render(logo);

        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(rtb));
        using var ms = new MemoryStream();
        encoder.Save(ms);
        return ms.ToArray();
    }

    public static void CaptureAll(string outputDir)
    {
        Directory.CreateDirectory(outputDir);

        var layouts = new List<KeyboardLayoutInfo>
        {
            LayoutCatalog.FromHkl((nint)0x04090409), // EN
            LayoutCatalog.FromHkl((nint)0x04540454), // LA
            LayoutCatalog.FromHkl((nint)0x041E041E), // TH
            LayoutCatalog.FromHkl((nint)0x08040804)  // ZH
        };

        var hudSnapshot = new HudSnapshot(layouts, HighlightIndex: 1, IsVisible: true);
        var defaultCobalt = Color.FromRgb(0x25, 0x63, 0xEB);

        // Dark HUD (Vertical Mac Default + Horizontal), Caret Pill, 3 Settings Tabs & About
        PiensaCoordinator.ApplyThemeAndAccent(isDark: true, AccentPreset.Cobalt, defaultCobalt);
        RenderHud(hudSnapshot, HudLayout.Vertical, Path.Combine(outputDir, "hud-dark.png"));
        RenderHud(hudSnapshot, HudLayout.Horizontal, Path.Combine(outputDir, "hud-horizontal-dark.png"));
        RenderCaretPill(layouts[1], Path.Combine(outputDir, "caret-pill-dark.png"));
        RenderSettings(layouts, UiLanguage.En, isDark: true, AccentPreset.Cobalt, HudLayout.Vertical, SettingsTab.Hud, Path.Combine(outputDir, "settings-dark.png"));
        RenderSettings(layouts, UiLanguage.Lo, isDark: true, AccentPreset.Cobalt, HudLayout.Vertical, SettingsTab.Hud, Path.Combine(outputDir, "settings-lao-dark.png"));
        RenderSettings(layouts, UiLanguage.En, isDark: true, AccentPreset.Cobalt, HudLayout.Vertical, SettingsTab.Languages, Path.Combine(outputDir, "settings-languages-dark.png"));
        RenderSettings(layouts, UiLanguage.En, isDark: true, AccentPreset.Cobalt, HudLayout.Vertical, SettingsTab.About, Path.Combine(outputDir, "about-dark.png"));

        // Light HUD & Thai Settings
        PiensaCoordinator.ApplyThemeAndAccent(isDark: false, AccentPreset.Cobalt, defaultCobalt);
        RenderHud(hudSnapshot, HudLayout.Vertical, Path.Combine(outputDir, "hud-light.png"));
        RenderSettings(layouts, UiLanguage.Th, isDark: false, AccentPreset.Cobalt, HudLayout.Vertical, SettingsTab.Hud, Path.Combine(outputDir, "settings-thai-light.png"));
    }

    private static void RenderCaretPill(KeyboardLayoutInfo layout, string filePath)
    {
        var pill = new CaretPillWindow
        {
            Left = -10000,
            Top = -10000
        };
        pill.PrepareForScreenshotCapture(layout);
        pill.Show();
        pill.UpdateLayout();
        SaveVisualToPng(pill.PillRoot, filePath);
        pill.Close();
    }

    private static void RenderHud(HudSnapshot snapshot, HudLayout layout, string filePath)
    {
        var hud = new HudWindow
        {
            Left = -10000,
            Top = -10000
        };
        hud.PrepareForScreenshotCapture(snapshot, layout);
        hud.Show();
        hud.UpdateLayout();
        SaveVisualToPng(hud.RootContainer, filePath);
        hud.Close();
    }

    private static void RenderSettings(
        IReadOnlyList<KeyboardLayoutInfo> layouts,
        UiLanguage uiLanguage,
        bool isDark,
        AccentPreset accent,
        HudLayout hudLayout,
        SettingsTab tab,
        string filePath)
    {
        var loc = new LocalizationService(uiLanguage);
        var settings = new AppSettings
        {
            Shortcut = ShortcutBinding.CapsLockPreset,
            Theme = isDark ? ThemeMode.Dark : ThemeMode.Light,
            Accent = accent,
            HudSpeed = HudSpeed.Normal,
            HudLayout = hudLayout,
            UiLanguage = uiLanguage,
            StartWithWindows = true,
            ShowOnExternalSwitch = true
        };

        var win = new SettingsWindow(loc)
        {
            Left = -10000,
            Top = -10000
        };
        win.UpdateThemeVisuals(isDark);
        win.BindState(settings, layouts, new HashSet<string>(), isPaused: false, hasHotkeyConflict: false);
        win.SetPreviewHighlight(1, animate: false);
        win.SwitchTab(tab, animate: false);
        win.Show();
        win.UpdateLayout();
        SaveVisualToPng((FrameworkElement)win.Content, filePath, win.Background);
        win.ForceClose();
    }

    private static void SaveVisualToPng(FrameworkElement element, string filePath, System.Windows.Media.Brush? backdrop = null)
    {
        element.Measure(new System.Windows.Size(double.PositiveInfinity, double.PositiveInfinity));
        double width = Math.Ceiling(element.ActualWidth > 0 ? element.ActualWidth : element.DesiredSize.Width);
        double height = Math.Ceiling(element.ActualHeight > 0 ? element.ActualHeight : element.DesiredSize.Height);

        const double dpi = 144.0;
        const double scale = dpi / 96.0;
        int pixelW = Math.Max(1, (int)Math.Ceiling(width * scale));
        int pixelH = Math.Max(1, (int)Math.Ceiling(height * scale));

        var rtb = new RenderTargetBitmap(pixelW, pixelH, dpi, dpi, PixelFormats.Pbgra32);
        var dv = new DrawingVisual();
        using (var ctx = dv.RenderOpen())
        {
            if (backdrop is not null)
            {
                ctx.DrawRectangle(backdrop, null, new Rect(0, 0, width, height));
            }
            ctx.DrawRectangle(new VisualBrush(element), null, new Rect(0, 0, width, height));
        }
        rtb.Render(dv);

        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(rtb));
        using var fs = File.Create(filePath);
        encoder.Save(fs);
    }
}
