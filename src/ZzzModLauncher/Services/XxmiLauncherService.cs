using System;
using System.Diagnostics;
using System.IO;

namespace ZzzModLauncher.Services;

/// <summary>Starts the configured XXMI launcher executable, which in turn injects 3Dmigoto and launches ZZZ.</summary>
public static class XxmiLauncherService
{
    public static void Launch(string xxmiLauncherPath)
    {
        if (string.IsNullOrWhiteSpace(xxmiLauncherPath) || !File.Exists(xxmiLauncherPath))
        {
            throw new FileNotFoundException(
                "XXMI launcher path isn't set or doesn't exist. Set it in Settings first.", xxmiLauncherPath);
        }

        Process.Start(new ProcessStartInfo
        {
            FileName = xxmiLauncherPath,
            WorkingDirectory = Path.GetDirectoryName(xxmiLauncherPath),
            UseShellExecute = true,
        });
    }
}
