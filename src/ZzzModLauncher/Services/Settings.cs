using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ZzzModLauncher.Services;

public class AppSettings
{
    /// <summary>Personal Nexus Mods API key, from https://next.nexusmods.com/settings/api-keys</summary>
    public string NexusApiKey { get; set; } = "";

    /// <summary>Nexus game domain slug this launcher targets (varies if ZZZ content lives under a different game's page).</summary>
    public string NexusGameDomain { get; set; } = "zenlesszonezero";

    /// <summary>Full path to the game's own exe, e.g. "...\ZenlessZoneZero Game\ZenlessZoneZero.exe".
    /// ZZMI's d3d11.dll proxy lives right next to it and loads automatically on launch,
    /// so we start the game directly instead of a separate launcher app.</summary>
    public string GameExecutablePath { get; set; } = "";

    /// <summary>Folder the game's exe lives in. ZZMI's files and the "Mods" folder both go here.</summary>
    [JsonIgnore]
    public string? GameInstallFolder =>
        string.IsNullOrWhiteSpace(GameExecutablePath) ? null : Path.GetDirectoryName(GameExecutablePath);

    /// <summary>ZZMI's mod folder convention: a "Mods" subfolder next to the game exe / d3d11.dll.</summary>
    [JsonIgnore]
    public string? ModsFolderPath =>
        GameInstallFolder == null ? null : Path.Combine(GameInstallFolder, "Mods");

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
