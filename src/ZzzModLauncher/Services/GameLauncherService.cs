using System;
using System.Diagnostics;
using System.IO;

namespace ZzzModLauncher.Services;

/// <summary>Starts the game's own exe directly. ZZMI's d3d11.dll proxy, once installed next
/// to it, loads automatically — no separate launcher process needed.</summary>
public static class GameLauncherService
{
    public static void Launch(string gameExecutablePath)
    {
        if (string.IsNullOrWhiteSpace(gameExecutablePath) || !File.Exists(gameExecutablePath))
        {
            throw new FileNotFoundException(
                "Game exe path isn't set or doesn't exist. Set it in Settings first.", gameExecutablePath);
        }

        Process.Start(new ProcessStartInfo
        {
            FileName = gameExecutablePath,
            WorkingDirectory = Path.GetDirectoryName(gameExecutablePath),
            UseShellExecute = true,
        });
    }
}
