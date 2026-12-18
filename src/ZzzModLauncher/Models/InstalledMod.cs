namespace ZzzModLauncher.Models;

public class InstalledMod
{
    /// <summary>Folder name on disk, e.g. "Nicole_Over_Yvonne" or "DISABLED_Nicole_Over_Yvonne".</summary>
    public string FolderName { get; set; } = "";

    public string DisplayName => FolderName.StartsWith("DISABLED_")
        ? FolderName["DISABLED_".Length..]
        : FolderName;

    public bool IsEnabled => !FolderName.StartsWith("DISABLED_");

    public string FullPath { get; set; } = "";
}
