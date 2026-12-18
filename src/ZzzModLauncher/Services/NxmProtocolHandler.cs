using System;
using System.Collections.Generic;
using Microsoft.Win32;
using ZzzModLauncher.Models;

namespace ZzzModLauncher.Services;

/// <summary>
/// Registers this app as the OS handler for nxm:// links (what Nexus's
/// "Mod Manager Download" button fires), and parses incoming links.
///
/// nxm://{game_domain}/mods/{mod_id}/files/{file_id}?key={key}&expires={expires}&user_id={user_id}
/// </summary>
public static class NxmProtocolHandler
{
    private const string ProtocolKeyPath = @"Software\Classes\nxm";

    /// <summary>Registers nxm:// under HKCU (no admin rights required) to launch this exe with the link as argv[0].</summary>
    public static void RegisterForCurrentUser()
    {
        string exePath = Environment.ProcessPath
            ?? throw new InvalidOperationException("Could not resolve the running executable's path.");

        using var root = Registry.CurrentUser.CreateSubKey(ProtocolKeyPath);
        root.SetValue("", "URL:Nexus Mods Protocol");
        root.SetValue("URL Protocol", "");

        using var defaultIcon = root.CreateSubKey("DefaultIcon");
        defaultIcon.SetValue("", $"\"{exePath}\",0");

        using var command = root.CreateSubKey(@"shell\open\command");
        command.SetValue("", $"\"{exePath}\" \"%1\"");
    }

    public static bool IsRegisteredForCurrentUser()
    {
        using var command = Registry.CurrentUser.OpenSubKey(ProtocolKeyPath + @"\shell\open\command");
        string? exePath = Environment.ProcessPath;
        string? value = command?.GetValue("") as string;
        return exePath != null && value != null && value.Contains(exePath, StringComparison.OrdinalIgnoreCase);
    }

    public static NxmLink Parse(string nxmUri)
    {
        var uri = new Uri(nxmUri);
        // Host = game domain, path = /mods/{id}/files/{id}
        string[] segments = uri.AbsolutePath.Trim('/').Split('/');
        if (segments.Length < 4 || segments[0] != "mods" || segments[2] != "files")
            throw new FormatException($"Unrecognized nxm link shape: {nxmUri}");

        var query = ParseQueryString(uri.Query);

        return new NxmLink
        {
            GameDomain = uri.Host,
            ModId = int.Parse(segments[1]),
            FileId = int.Parse(segments[3]),
            Key = query.GetValueOrDefault("key", ""),
            Expires = long.TryParse(query.GetValueOrDefault("expires"), out var exp) ? exp : 0,
            UserId = long.TryParse(query.GetValueOrDefault("user_id"), out var uid) ? uid : 0,
        };
    }

    /// <summary>Minimal query-string parser so we don't need a System.Web/WebUtilities dependency for this alone.</summary>
    private static Dictionary<string, string> ParseQueryString(string query)
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (string.IsNullOrEmpty(query)) return result;

        foreach (string pair in query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            int eq = pair.IndexOf('=');
            if (eq < 0) continue;
            string key = Uri.UnescapeDataString(pair[..eq]);
            string value = Uri.UnescapeDataString(pair[(eq + 1)..]);
            result[key] = value;
        }
        return result;
    }
}
