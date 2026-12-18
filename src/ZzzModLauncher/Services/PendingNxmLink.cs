using System;
using System.Collections.Concurrent;

namespace ZzzModLauncher.Services;

/// <summary>
/// Small hand-off point between "an nxm:// link arrived" (at startup, or via NxmIpc from a
/// second process) and "MainWindow is loaded and ready to act on it". Subscribers set after
/// links are already queued get them delivered immediately.
/// </summary>
public static class PendingNxmLink
{
    private static readonly ConcurrentQueue<string> _queue = new();
    private static Action<string>? _subscriber;
    private static readonly object _lock = new();

    public static void Queue(string nxmUri)
    {
        lock (_lock)
        {
            if (_subscriber != null)
                _subscriber(nxmUri);
            else
                _queue.Enqueue(nxmUri);
        }
    }

    public static void Subscribe(Action<string> handler)
    {
        lock (_lock)
        {
            _subscriber = handler;
            while (_queue.TryDequeue(out var uri))
                handler(uri);
        }
    }
}
