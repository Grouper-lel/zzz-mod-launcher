using System;
using System.Threading;
using System.Windows;
using ZzzModLauncher.Services;

namespace ZzzModLauncher;

/// <summary>
/// Entry point. Handles:
///  - being invoked with an nxm:// URI as argv[0] (OS protocol handler launch)
///  - forwarding that URI to an already-running instance via a named pipe,
///    so clicking "Mod Manager Download" while the app is already open
///    still lands the download in the same window instead of opening a second app.
/// </summary>
public partial class App : Application
{
    private const string SingleInstanceMutexName = "ZzzModLauncher_SingleInstance_Mutex";
    private Mutex? _singleInstanceMutex;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        string? nxmUri = e.Args.Length > 0 && e.Args[0].StartsWith("nxm://", StringComparison.OrdinalIgnoreCase)
            ? e.Args[0]
            : null;

        _singleInstanceMutex = new Mutex(initiallyOwned: true, SingleInstanceMutexName, out bool isFirstInstance);

        if (!isFirstInstance)
        {
            // Another instance owns the window. Hand off the nxm:// link (if any) and exit.
            if (nxmUri != null)
            {
                NxmIpc.SendToRunningInstance(nxmUri);
            }
            Shutdown();
            return;
        }

        if (nxmUri != null)
        {
            // Queue it so MainWindow picks it up once it's loaded and ready to show progress.
            PendingNxmLink.Queue(nxmUri);
        }

        // Start listening for links handed off from any future second instance.
        NxmIpc.StartListening(uri => PendingNxmLink.Queue(uri));
    }

    protected override void OnExit(ExitEventArgs e)
    {
        NxmIpc.StopListening();
        _singleInstanceMutex?.ReleaseMutex();
        base.OnExit(e);
    }
}
