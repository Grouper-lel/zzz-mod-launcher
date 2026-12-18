using System.Text.Json.Serialization;

namespace ZzzModLauncher.Models;

public class NexusMod
{
    [JsonPropertyName("mod_id")]
    public int ModId { get; set; }

    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("summary")]
    public string Summary { get; set; } = "";

    [JsonPropertyName("picture_url")]
    public string? PictureUrl { get; set; }

    [JsonPropertyName("author")]
    public string Author { get; set; } = "";

    [JsonPropertyName("version")]
    public string Version { get; set; } = "";
}

public class NexusModFile
{
    [JsonPropertyName("file_id")]
    public int FileId { get; set; }

    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("file_name")]
    public string FileName { get; set; } = "";

    [JsonPropertyName("version")]
    public string Version { get; set; } = "";

    [JsonPropertyName("size_kb")]
    public long SizeKb { get; set; }
}

public class NexusModFilesResponse
{
    [JsonPropertyName("files")]
    public List<NexusModFile> Files { get; set; } = new();
}

public class NexusDownloadLink
{
    [JsonPropertyName("URI")]
    public string Uri { get; set; } = "";

    [JsonPropertyName("name")]
    public string Name { get; set; } = "";
}

/// <summary>Parsed fields from an incoming nxm://game/mods/{mod}/files/{file}?key=...&expires=...&user_id=... link.</summary>
public class NxmLink
{
    public string GameDomain { get; set; } = "";
    public int ModId { get; set; }
    public int FileId { get; set; }
    public string Key { get; set; } = "";
    public long Expires { get; set; }
    public long UserId { get; set; }
}
