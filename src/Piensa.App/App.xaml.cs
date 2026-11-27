using System.Windows;
using Piensa.App.Interop;
using Piensa.App.Services;

namespace Piensa.App;

public partial class App : System.Windows.Application
{
    private SingleInstanceManager? _singleInstance;
    private PiensaCoordinator? _coordinator;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        if (e.Args.Length >= 3 && string.Equals(e.Args[0], "--export-brand-assets", StringComparison.OrdinalIgnoreCase))
        {
            try
            {
                ScreenshotExporter.ExportBrandAssets(e.Args[1], e.Args[2]);
                Environment.Exit(0);
            }
            catch (Exception ex)
            {
                System.IO.File.WriteAllText("brand-export-error.txt", ex.ToString());
                Environment.Exit(1);
            }
            return;
        }

        if (e.Args.Length >= 2 && string.Equals(e.Args[0], "--capture-screenshots", StringComparison.OrdinalIgnoreCase))
        {
            try
            {
                ScreenshotExporter.CaptureAll(e.Args[1]);
                Environment.Exit(0);
            }
            catch (Exception ex)
            {
                System.IO.File.WriteAllText(System.IO.Path.Combine(e.Args[1], "capture-error.txt"), ex.ToString());
                Environment.Exit(1);
            }
            return;
        }

        _singleInstance = new SingleInstanceManager();
        if (!_singleInstance.IsPrimaryInstance)
        {
            SingleInstanceManager.SignalPrimaryInstance();
            Shutdown(0);
            return;
        }

        _coordinator = new PiensaCoordinator(Dispatcher);
        _singleInstance.OpenSettingsRequested += () => _coordinator.ShowSettings();
        _singleInstance.StartListening();

        bool startMinimized = e.Args.Any(a => string.Equals(a, "--minimized", StringComparison.OrdinalIgnoreCase));
        _coordinator.Start(showSettingsOnStart: !startMinimized);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _coordinator?.Dispose();
        _singleInstance?.Dispose();
        base.OnExit(e);
    }
}
