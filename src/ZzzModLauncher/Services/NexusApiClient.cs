using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Threading.Tasks;
using ZzzModLauncher.Models;

namespace ZzzModLauncher.Services;

/// <summary>
/// Thin wrapper around the public Nexus Mods API (https://app.swaggerhub.com/apis-docs/NexusMods/nexus-mods_public_api_params_in_form_data/1.0).
/// All of this works with a free personal API key. The one endpoint that is Premium-gated
/// (generating a download link directly from a mod/file id, with no nxm context) is intentionally
/// NOT called here — instead we resolve nxm:// links via GenerateDownloadUrlFromNxmAsync, which
/// Nexus allows for free accounts because the key/expiry prove the user clicked a real
/// "Mod Manager Download" button in their browser.
/// </summary>
public class NexusApiClient
{
    private const string BaseUrl = "https://api.nexusmods.com/v1";
    private readonly HttpClient _http;

    public NexusApiClient(string apiKey)
    {
        _http = new HttpClient();
        _http.DefaultRequestHeaders.Add("apikey", apiKey);
        _http.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        _http.DefaultRequestHeaders.UserAgent.ParseAdd("ZzzModLauncher/0.1 (+https://github.com/Grouper-lel/zzz-mod-launcher)");
    }

    /// <summary>Validates the key and returns whether the account has Premium (changes which download path is available).</summary>
    public async Task<(bool IsPremium, string Name)> ValidateKeyAsync()
    {
        using var resp = await _http.GetAsync($"{BaseUrl}/users/validate.json");
        resp.EnsureSuccessStatusCode();
        using var stream = await resp.Content.ReadAsStreamAsync();
        using var doc = await JsonDocument.ParseAsync(stream);
        var root = doc.RootElement;
        bool isPremium = root.TryGetProperty("is_premium", out var p) && p.GetBoolean();
        string name = root.TryGetProperty("name", out var n) ? n.GetString() ?? "" : "";
        return (isPremium, name);
    }

    public async Task<List<NexusMod>> SearchModsAsync(string gameDomain, string query)
    {
        // The public API's search is LiteSearch (served from a different host), used by the website itself.
        string url = $"https://search.nexusmods.com/mods?terms={Uri.EscapeDataString(query)}&game_id={Uri.EscapeDataString(gameDomain)}";
        using var resp = await _http.GetAsync(url);
        if (!resp.IsSuccessStatusCode) return new List<NexusMod>();
        using var stream = await resp.Content.ReadAsStreamAsync();
        using var doc = await JsonDocument.ParseAsync(stream);

        var results = new List<NexusMod>();
        if (doc.RootElement.TryGetProperty("results", out var arr))
        {
            foreach (var item in arr.EnumerateArray())
            {
                results.Add(new NexusMod
                {
                    ModId = item.TryGetProperty("mod_id", out var id) ? id.GetInt32() : 0,
                    Name = item.TryGetProperty("name", out var nm) ? nm.GetString() ?? "" : "",
                    Summary = item.TryGetProperty("description", out var d) ? d.GetString() ?? "" : "",
                    Author = item.TryGetProperty("username", out var a) ? a.GetString() ?? "" : "",
                });
            }
        }
        return results;
    }

    public async Task<List<NexusModFile>> GetModFilesAsync(string gameDomain, int modId)
    {
        string url = $"{BaseUrl}/games/{gameDomain}/mods/{modId}/files.json";
        using var resp = await _http.GetAsync(url);
        resp.EnsureSuccessStatusCode();
        using var stream = await resp.Content.ReadAsStreamAsync();
        var parsed = await JsonSerializer.DeserializeAsync<NexusModFilesResponse>(stream);
        return parsed?.Files ?? new List<NexusModFile>();
    }

    /// <summary>
    /// Resolves a parsed nxm:// link to an actual CDN download URL.
    /// Works for free accounts too, because the key/expires pair only exists after the user
    /// clicked the real "Mod Manager Download" button on the site while logged in.
    /// </summary>
    public async Task<string> GenerateDownloadUrlFromNxmAsync(NxmLink link)
    {
        string url = $"{BaseUrl}/games/{link.GameDomain}/mods/{link.ModId}/files/{link.FileId}/download_link.json"
                     + $"?key={Uri.EscapeDataString(link.Key)}&expires={link.Expires}&user_id={link.UserId}";
        using var resp = await _http.GetAsync(url);
        resp.EnsureSuccessStatusCode();
        using var stream = await resp.Content.ReadAsStreamAsync();
        var links = await JsonSerializer.DeserializeAsync<List<NexusDownloadLink>>(stream);
        if (links == null || links.Count == 0)
            throw new InvalidOperationException("Nexus returned no download mirrors for this file.");
        // Nexus returns one or more CDN mirrors; the first is generally the best/nearest one.
        return links[0].Uri;
    }
}
