using System.IO;
using System.IO.Pipes;

namespace Piensa.App.Interop;

/// <summary>
/// Ensures a single Piensa instance runs per user session and forwards relaunch activations to Settings.
/// </summary>
internal sealed class SingleInstanceManager : IDisposable
{
    private const string MutexName = @"Local\Piensa_SingleInstance_v1";
    private const string PipeName = "Piensa_IPC_v1";

    private readonly Mutex _mutex;
    private readonly CancellationTokenSource _cts = new();

    public bool IsPrimaryInstance { get; }

    public event Action? OpenSettingsRequested;

    public SingleInstanceManager()
    {
        _mutex = new Mutex(initiallyOwned: true, MutexName, out bool createdNew);
        IsPrimaryInstance = createdNew;
    }

    public void StartListening()
    {
        if (!IsPrimaryInstance) return;
        _ = Task.Run(ListenLoopAsync);
    }

    public static void SignalPrimaryInstance()
    {
        try
        {
            using var client = new NamedPipeClientStream(".", PipeName, PipeDirection.Out);
            client.Connect(timeout: 600);
            using var writer = new StreamWriter(client);
            writer.WriteLine("OPEN_SETTINGS");
            writer.Flush();
        }
        catch
        {
            // Primary may be shutting down
        }
    }

    private async Task ListenLoopAsync()
    {
        while (!_cts.IsCancellationRequested)
        {
            try
            {
                await using var server = new NamedPipeServerStream(
                    PipeName,
                    PipeDirection.In,
                    maxNumberOfServerInstances: 1,
                    PipeTransmissionMode.Byte,
                    PipeOptions.Asynchronous);

                await server.WaitForConnectionAsync(_cts.Token);
                using var reader = new StreamReader(server);
                string? cmd = await reader.ReadLineAsync(_cts.Token);
                if (string.Equals(cmd, "OPEN_SETTINGS", StringComparison.Ordinal))
                {
                    OpenSettingsRequested?.Invoke();
                }
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch
            {
                await Task.Delay(100, _cts.Token).ConfigureAwait(false);
            }
        }
    }

    public void Dispose()
    {
        _cts.Cancel();
        _cts.Dispose();
        if (IsPrimaryInstance)
        {
            try { _mutex.ReleaseMutex(); } catch { /* ignore */ }
        }
        _mutex.Dispose();
    }
}
