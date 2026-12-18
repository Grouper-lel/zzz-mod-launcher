using System;
using System.IO;
using System.IO.Pipes;
using System.Threading;
using System.Threading.Tasks;

namespace ZzzModLauncher.Services;

/// <summary>
/// If the launcher is already running when the user clicks another "Mod Manager Download"
/// button, Windows starts a second process with the nxm:// link as its arg. That second
/// process has nowhere to show progress, so instead of opening its own window it forwards
/// the link to the first instance over a local named pipe, then exits immediately.
/// </summary>
public static class NxmIpc
{
    private const string PipeName = "ZzzModLauncher_NxmPipe";
    private static CancellationTokenSource? _listenerCts;

    public static void StartListening(Action<string> onLinkReceived)
    {
        _listenerCts = new CancellationTokenSource();
        var token = _listenerCts.Token;

        _ = Task.Run(async () =>
        {
            while (!token.IsCancellationRequested)
            {
                try
                {
                    using var server = new NamedPipeServerStream(PipeName, PipeDirection.In, 1,
                        PipeTransmissionMode.Byte, PipeOptions.Asynchronous);
                    await server.WaitForConnectionAsync(token);
                    using var reader = new StreamReader(server);
                    string? line = await reader.ReadLineAsync();
                    if (!string.IsNullOrWhiteSpace(line))
                        onLinkReceived(line);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch
                {
                    // A dropped/broken pipe connection shouldn't kill the listener loop.
                }
            }
        }, token);
    }

    public static void StopListening() => _listenerCts?.Cancel();

    public static void SendToRunningInstance(string nxmUri)
    {
        try
        {
            using var client = new NamedPipeClientStream(".", PipeName, PipeDirection.Out);
            client.Connect(timeout: 2000);
            using var writer = new StreamWriter(client) { AutoFlush = true };
            writer.WriteLine(nxmUri);
        }
        catch
        {
            // If the running instance can't be reached, there's nothing more a second,
            // about-to-exit process can usefully do here.
        }
    }
}
