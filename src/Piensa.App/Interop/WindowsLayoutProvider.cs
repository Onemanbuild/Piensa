using System.Windows.Threading;
using Piensa.Core.Models;
using Piensa.Core.Services;

namespace Piensa.App.Interop;

/// <summary>
/// Enumerates installed Windows keyboard layouts and observes external foreground layout switches
/// with a post-switch cooldown so Piensa switches never race with polling.
/// </summary>
internal sealed class WindowsLayoutProvider : IDisposable
{
    private readonly DispatcherTimer _pollTimer;
    private string? _lastObservedLayoutId;
    private long _suppressUntilTickMs;

    public event Action<string>? ExternalLayoutChanged;

    public WindowsLayoutProvider()
    {
        _pollTimer = new DispatcherTimer(DispatcherPriority.Background)
        {
            Interval = TimeSpan.FromMilliseconds(250)
        };
        _pollTimer.Tick += OnPollTick;
    }

    public bool IsMonitoring { get; private set; }

    public void SetMonitoring(bool enabled)
    {
        IsMonitoring = enabled;
        if (enabled)
        {
            _lastObservedLayoutId = GetForegroundLayoutId();
            _pollTimer.Start();
        }
        else
        {
            _pollTimer.Stop();
        }
    }

    public void SuppressObservationsFor(string activeLayoutId, int cooldownMs = 650)
    {
        _lastObservedLayoutId = activeLayoutId;
        _suppressUntilTickMs = Environment.TickCount64 + cooldownMs;
    }

    public IReadOnlyList<KeyboardLayoutInfo> GetInstalledLayouts()
    {
        int count = NativeMethods.GetKeyboardLayoutList(0, null);
        if (count <= 0)
        {
            return [];
        }

        var raw = new nint[count];
        int actual = NativeMethods.GetKeyboardLayoutList(count, raw);
        var result = new List<KeyboardLayoutInfo>(actual);
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        for (int i = 0; i < actual; i++)
        {
            var info = LayoutCatalog.FromHkl(raw[i]);
            if (seen.Add(info.Id))
            {
                result.Add(info);
            }
        }

        return result;
    }

    public string GetForegroundLayoutId()
    {
        nint fg = NativeMethods.GetForegroundWindow();
        if (fg == nint.Zero)
        {
            return GetLayoutIdFromHkl(NativeMethods.GetKeyboardLayout(0));
        }

        nint target = TsfProfileSwitcher.ResolveTargetWindow(fg);
        uint threadId = NativeMethods.GetWindowThreadProcessId(target, out _);
        if (threadId == 0)
        {
            threadId = NativeMethods.GetWindowThreadProcessId(fg, out _);
        }

        nint hkl = NativeMethods.GetKeyboardLayout(threadId);
        if (hkl == nint.Zero)
        {
            hkl = NativeMethods.GetKeyboardLayout(0);
        }

        return GetLayoutIdFromHkl(hkl);
    }

    private static string GetLayoutIdFromHkl(nint hkl) =>
        $"0x{(unchecked((ulong)hkl.ToInt64()) & 0xFFFFFFFFUL):X8}";

    private void OnPollTick(object? sender, EventArgs e)
    {
        if (Environment.TickCount64 < _suppressUntilTickMs)
        {
            return;
        }

        string current = GetForegroundLayoutId();
        if (string.IsNullOrEmpty(current) || string.Equals(current, _lastObservedLayoutId, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        _lastObservedLayoutId = current;
        ExternalLayoutChanged?.Invoke(current);
    }

    public void Dispose()
    {
        _pollTimer.Stop();
    }
}
