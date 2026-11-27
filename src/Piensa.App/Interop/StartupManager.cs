using System.Diagnostics;
using System.IO;
using System.Security.Principal;
using System.Text;
using Microsoft.Win32;
using Piensa.Core.Services;

namespace Piensa.App.Interop;

/// <summary>
/// Registers Piensa in Windows Task Scheduler with HighestAvailable privileges so elevated startup
/// runs automatically at user logon without a UAC prompt (since Windows blocks HKCU\Run for elevated apps).
/// </summary>
internal static class StartupManager
{
    private const string TaskName = "PiensaAutoStart";
    private const string RunSubKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string AppValueName = "Piensa";

    public static void SetStartWithWindows(bool enabled)
    {
        RemoveLegacyRunEntry();

        if (enabled)
        {
            RegisterElevatedStartupTask();
        }
        else
        {
            UnregisterElevatedStartupTask();
        }
    }

    private static void RegisterElevatedStartupTask()
    {
        try
        {
            string? exePath = Environment.ProcessPath;
            if (string.IsNullOrWhiteSpace(exePath)) return;

            string userId = WindowsIdentity.GetCurrent().Name;
            string xml = StartupTaskXmlBuilder.BuildLogonTaskXml(exePath, userId);

            string tempXml = Path.Combine(Path.GetTempPath(), $"piensa_task_{Guid.NewGuid():N}.xml");
            File.WriteAllText(tempXml, xml, Encoding.Unicode);

            try
            {
                RunSchtasks($"/Create /TN \"{TaskName}\" /XML \"{tempXml}\" /F");
            }
            finally
            {
                if (File.Exists(tempXml)) File.Delete(tempXml);
            }
        }
        catch
        {
            // Silently ignore restricted environments
        }
    }

    private static void UnregisterElevatedStartupTask()
    {
        try
        {
            RunSchtasks($"/Delete /TN \"{TaskName}\" /F");
        }
        catch
        {
            // Task may not exist
        }
    }

    private static void RunSchtasks(string arguments)
    {
        using var proc = Process.Start(new ProcessStartInfo
        {
            FileName = "schtasks.exe",
            Arguments = arguments,
            CreateNoWindow = true,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        });
        proc?.WaitForExit(4000);
    }

    private static void RemoveLegacyRunEntry()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunSubKey, writable: true);
            key?.DeleteValue(AppValueName, throwOnMissingValue: false);
        }
        catch
        {
            // Ignore registry restrictions
        }
    }
}
