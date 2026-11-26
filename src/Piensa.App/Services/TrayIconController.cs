using System.Drawing;
using System.Windows.Forms;
using Piensa.Core.Services;

namespace Piensa.App.Services;

/// <summary>
/// Manages the Windows notification area tray icon and localized context menu.
/// </summary>
internal sealed class TrayIconController : IDisposable
{
    private readonly LocalizationService _localization;
    private readonly NotifyIcon _notifyIcon;
    private readonly ContextMenuStrip _menu;
    private readonly ToolStripMenuItem _openSettingsItem;
    private readonly ToolStripMenuItem _previewHudItem;
    private readonly ToolStripMenuItem _aboutItem;
    private readonly ToolStripMenuItem _pauseItem;
    private readonly ToolStripMenuItem _quitItem;
    private Icon? _icon;
    private bool _isPaused;

    public event Action? OpenSettingsRequested;
    public event Action? PreviewHudRequested;
    public event Action? OpenAboutRequested;
    public event Action? TogglePauseRequested;
    public event Action? QuitRequested;

    public TrayIconController(LocalizationService localization)
    {
        _localization = localization;
        _menu = new ContextMenuStrip();

        _openSettingsItem = new ToolStripMenuItem();
        _openSettingsItem.Click += (_, _) => OpenSettingsRequested?.Invoke();

        _previewHudItem = new ToolStripMenuItem();
        _previewHudItem.Click += (_, _) => PreviewHudRequested?.Invoke();

        _aboutItem = new ToolStripMenuItem();
        _aboutItem.Click += (_, _) => OpenAboutRequested?.Invoke();

        _pauseItem = new ToolStripMenuItem();
        _pauseItem.Click += (_, _) => TogglePauseRequested?.Invoke();

        _quitItem = new ToolStripMenuItem();
        _quitItem.Click += (_, _) => QuitRequested?.Invoke();

        _menu.Items.Add(_openSettingsItem);
        _menu.Items.Add(_previewHudItem);
        _menu.Items.Add(_aboutItem);
        _menu.Items.Add(new ToolStripSeparator());
        _menu.Items.Add(_pauseItem);
        _menu.Items.Add(new ToolStripSeparator());
        _menu.Items.Add(_quitItem);

        _icon = LoadAppIcon();
        _notifyIcon = new NotifyIcon
        {
            Icon = _icon,
            Text = "Piensa",
            Visible = true,
            ContextMenuStrip = _menu
        };
        _notifyIcon.MouseClick += (_, args) =>
        {
            if (args.Button == MouseButtons.Left)
            {
                OpenSettingsRequested?.Invoke();
            }
        };

        _localization.LanguageChanged += (_, _) => RefreshMenuText();
        RefreshMenuText();
    }

    public void UpdateState(bool isPaused, string activeBadgeCode)
    {
        _isPaused = isPaused;
        _notifyIcon.Text = isPaused
            ? $"Piensa ({_localization.Get("PausedBadge")})"
            : $"Piensa • {activeBadgeCode}";
        RefreshMenuText();
    }

    private void RefreshMenuText()
    {
        _openSettingsItem.Text = _localization.Get("TrayOpenSettings");
        _previewHudItem.Text = _localization.Get("TrayPreviewHud");
        _aboutItem.Text = _localization.Get("TrayAbout");
        _pauseItem.Text = _localization.Get(_isPaused ? "TrayResume" : "TrayPause");
        _quitItem.Text = _localization.Get("TrayQuit");
    }

    private static Icon LoadAppIcon()
    {
        try
        {
            var streamInfo = System.Windows.Application.GetResourceStream(new Uri("pack://application:,,,/Assets/piensa.ico"));
            if (streamInfo is not null)
            {
                return new Icon(streamInfo.Stream);
            }
        }
        catch
        {
            // Fallback to system icon if resource unavailable
        }
        return SystemIcons.Application;
    }

    public void Dispose()
    {
        _notifyIcon.Visible = false;
        _notifyIcon.Dispose();
        _menu.Dispose();
        _icon?.Dispose();
    }
}
