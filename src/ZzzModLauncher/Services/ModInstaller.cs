using System;
using System.IO;
using System.IO.Compression;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace ZzzModLauncher.Services;

public class DownloadProgress
{
    public long BytesReceived { get; init; }
    public long? TotalBytes { get; init; }
    public double? PercentComplete => TotalBytes.HasValue && TotalBytes > 0
        ? (double)BytesReceived / TotalBytes.Value * 100
        : null;
}

/// <summary>
/// Downloads a resolved mod archive URL and unpacks it straight into the Mods folder as its
/// own subfolder, named after the mod, so ModLibrary / XXMI can see it immediately.
/// </summary>
public class ModInstaller
{
    private readonly HttpClient _http = new();
    private readonly string _modsFolderPath;

    public ModInstaller(string modsFolderPath)
    {
        _modsFolderPath = modsFolderPath;
    }

    public async Task<string> DownloadAndInstallAsync(
        string downloadUrl,
        string modDisplayName,
        IProgress<DownloadProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        string tempArchivePath = Path.Combine(Path.GetTempPath(), $"zzzmod_{Guid.NewGuid():N}.zip");
        try
        {
            await DownloadFileAsync(downloadUrl, tempArchivePath, progress, cancellationToken);
            return InstallFromArchive(tempArchivePath, modDisplayName);
        }
        finally
        {
            if (File.Exists(tempArchivePath))
                File.Delete(tempArchivePath);
        }
    }

    /// <summary>
    /// Installs a mod archive you already have on disk — the fallback for mods whose authors
    /// don't enable Nexus's "Mod Manager Download" button, which is a fairly common per-file
    /// toggle, not something tied to login or Premium status. Those still have to be downloaded
    /// manually in the browser; this just takes it from there.
    /// </summary>
    public string InstallFromLocalArchive(string archivePath, string modDisplayName)
    {
        if (!File.Exists(archivePath))
            throw new FileNotFoundException("That file doesn't exist.", archivePath);
        return InstallFromArchive(archivePath, modDisplayName);
    }

    private string InstallFromArchive(string archivePath, string modDisplayName)
    {
        Directory.CreateDirectory(_modsFolderPath);

        string destinationFolder = Path.Combine(_modsFolderPath, SanitizeFolderName(modDisplayName));
        if (Directory.Exists(destinationFolder))
            Directory.Delete(destinationFolder, recursive: true);

        ZipFile.ExtractToDirectory(archivePath, destinationFolder);
        FlattenIfSingleWrapperFolder(destinationFolder);

        return destinationFolder;
    }

    private async Task DownloadFileAsync(string url, string destinationPath, IProgress<DownloadProgress>? progress, CancellationToken ct)
    {
        using var response = await _http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct);
        response.EnsureSuccessStatusCode();

        long? totalBytes = response.Content.Headers.ContentLength;
        await using var contentStream = await response.Content.ReadAsStreamAsync(ct);
        await using var fileStream = new FileStream(destinationPath, FileMode.Create, FileAccess.Write, FileShare.None, 81920, useAsync: true);

        var buffer = new byte[81920];
        long totalRead = 0;
        int read;
        while ((read = await contentStream.ReadAsync(buffer, ct)) > 0)
        {
            await fileStream.WriteAsync(buffer.AsMemory(0, read), ct);
            totalRead += read;
            progress?.Report(new DownloadProgress { BytesReceived = totalRead, TotalBytes = totalBytes });
        }
    }

    /// <summary>Many mod archives wrap everything in one top-level folder; unwrap that so the
    /// mod's actual .ini/textures sit directly under its Mods subfolder, where XXMI expects them.</summary>
    private static void FlattenIfSingleWrapperFolder(string destinationFolder)
    {
        var topEntries = Directory.GetFileSystemEntries(destinationFolder);
        if (topEntries.Length == 1 && Directory.Exists(topEntries[0]))
        {
            string wrapperFolder = topEntries[0];
            foreach (string entry in Directory.GetFileSystemEntries(wrapperFolder))
            {
                string target = Path.Combine(destinationFolder, Path.GetFileName(entry));
                if (Directory.Exists(entry))
                    Directory.Move(entry, target);
                else
                    File.Move(entry, target);
            }
            Directory.Delete(wrapperFolder, recursive: true);
        }
    }

    private static string SanitizeFolderName(string name)
    {
        foreach (char c in Path.GetInvalidFileNameChars())
            name = name.Replace(c, '_');
        return name;
    }
}
