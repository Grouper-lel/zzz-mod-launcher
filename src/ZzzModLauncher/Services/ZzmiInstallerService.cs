using System;
using System.IO;
using System.IO.Compression;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;

namespace ZzzModLauncher.Services;

/// <summary>
/// Downloads and unpacks ZZMI (github.com/leotorrez/ZZ-Model-Importer) — the modified
/// 3Dmigoto build that lets ZZZ load mods — directly into the game's own folder.
///
/// ZZMI ships as a d3d11.dll proxy + d3dx.ini + a "Mods" folder, all meant to sit right
/// next to the game's exe. Windows' normal DLL search order means the game loads that
/// proxy DLL instead of (and on behalf of) the real one automatically on launch — there's
/// no separate launcher process needed once it's in place, which is what lets us start
/// the game exe directly instead of going through XXMI Launcher.
/// </summary>
public class ZzmiInstallerService
{
    private const string LatestReleaseApiUrl = "https://api.github.com/repos/leotorrez/ZZ-Model-Importer/releases/latest";
    private readonly HttpClient _http;

    public ZzmiInstallerService()
    {
        _http = new HttpClient();
        _http.DefaultRequestHeaders.UserAgent.ParseAdd("ZzzModLauncher/0.1 (+https://github.com/Grouper-lel/zzz-mod-launcher)");
        // GitHub's API requires *some* Accept header to behave predictably.
        _http.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
    }

    public async Task<string> InstallOrUpdateAsync(string gameInstallFolder, IProgress<string>? status = null)
    {
        if (string.IsNullOrWhiteSpace(gameInstallFolder))
            throw new InvalidOperationException("Set the game's exe path in Settings first.");

        status?.Report("Checking latest ZZMI release...");
        using var releaseResp = await _http.GetAsync(LatestReleaseApiUrl);
        releaseResp.EnsureSuccessStatusCode();
        using var releaseStream = await releaseResp.Content.ReadAsStreamAsync();
        using var releaseDoc = await JsonDocument.ParseAsync(releaseStream);

        string tagName = releaseDoc.RootElement.TryGetProperty("tag_name", out var tag)
            ? tag.GetString() ?? "unknown"
            : "unknown";

        string? zipUrl = null;
        if (releaseDoc.RootElement.TryGetProperty("assets", out var assets))
        {
            foreach (var asset in assets.EnumerateArray())
            {
                string name = asset.TryGetProperty("name", out var n) ? n.GetString() ?? "" : "";
                if (name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
                {
                    zipUrl = asset.TryGetProperty("browser_download_url", out var u) ? u.GetString() : null;
                    break;
                }
            }
        }

        if (zipUrl == null)
            throw new InvalidOperationException($"Couldn't find a .zip asset on ZZMI release {tagName}.");

        string tempZipPath = Path.Combine(Path.GetTempPath(), $"zzmi_{Guid.NewGuid():N}.zip");
        try
        {
            status?.Report($"Downloading ZZMI {tagName}...");
            byte[] zipBytes = await _http.GetByteArrayAsync(zipUrl);
            await File.WriteAllBytesAsync(tempZipPath, zipBytes);

            status?.Report("Installing into game folder...");
            Directory.CreateDirectory(gameInstallFolder);

            using var archive = ZipFile.OpenRead(tempZipPath);
            foreach (var entry in archive.Entries)
            {
                // Directory entries have an empty Name (just a FullName ending in '/').
                if (string.IsNullOrEmpty(entry.Name)) continue;

                string destinationPath = Path.Combine(gameInstallFolder, entry.FullName);
                Directory.CreateDirectory(Path.GetDirectoryName(destinationPath)!);
                entry.ExtractToFile(destinationPath, overwrite: true);
            }
        }
        finally
        {
            if (File.Exists(tempZipPath))
                File.Delete(tempZipPath);
        }

        return tagName;
    }
}
