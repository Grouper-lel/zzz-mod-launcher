using System;
using System.IO;
using System.Text.Json;

namespace ZzzModLauncher.Services;

public class AppSettings
{
    /// <summary>Personal Nexus Mods API key, from https://next.nexusmods.com/settings/api-keys</summary>
    public string NexusApiKey { get; set; } = "";

    /// <summary>Nexus game domain slug this launcher targets (varies if ZZZ content lives under a different game's page).</summary>
    public string NexusGameDomain { get; set; } = "zenlesszonezero";

    /// <summary>Folder containing the XXMI launcher / the game's 3Dmigoto "Mods" directory.</summary>
    public string ModsFolderPath { get; set; } = "";

    /// <summary>Full path to the XXMI launcher executable used to start the game with mods injected.</summary>
    public string XxmiLauncherPath { get; set; } = "";

    private static string SettingsFilePath =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "ZzzModLauncher", "settings.json");

    public static AppSettings Load()
    {
        try
        {
            if (File.Exists(SettingsFilePath))
            {
                string json = File.ReadAllText(SettingsFilePath);
                var loaded = JsonSerializer.Deserialize<AppSettings>(json);
                if (loaded != null) return loaded;
            }
        }
        catch
        {
            // Corrupt or unreadable settings file: fall back to defaults rather than crash on startup.
        }
        return new AppSettings();
    }

    public void Save()
    {
        string dir = Path.GetDirectoryName(SettingsFilePath)!;
        Directory.CreateDirectory(dir);
        string json = JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(SettingsFilePath, json);
    }
}
