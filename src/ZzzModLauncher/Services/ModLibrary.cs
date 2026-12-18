using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ZzzModLauncher.Models;

namespace ZzzModLauncher.Services;

/// <summary>
/// Manages the XXMI-style Mods folder: one subfolder per mod, "DISABLED_" prefix convention
/// for toggling a mod off without deleting it (same convention XXMI itself understands).
/// </summary>
public class ModLibrary
{
    private const string DisabledPrefix = "DISABLED_";
    private readonly string _modsFolderPath;

    public ModLibrary(string modsFolderPath)
    {
        _modsFolderPath = modsFolderPath;
    }

    public List<InstalledMod> ListInstalledMods()
    {
        if (!Directory.Exists(_modsFolderPath))
            return new List<InstalledMod>();

        return Directory.GetDirectories(_modsFolderPath)
            .Select(path => new InstalledMod
            {
                FolderName = Path.GetFileName(path),
                FullPath = path,
            })
            .OrderBy(m => m.DisplayName, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public void SetEnabled(InstalledMod mod, bool enabled)
    {
        string targetName = enabled ? mod.DisplayName : DisabledPrefix + mod.DisplayName;
        if (targetName == mod.FolderName) return;

        string targetPath = Path.Combine(_modsFolderPath, targetName);
        Directory.Move(mod.FullPath, targetPath);
        mod.FolderName = targetName;
        mod.FullPath = targetPath;
    }

    public void Uninstall(InstalledMod mod)
    {
        Directory.Delete(mod.FullPath, recursive: true);
    }

    public bool FolderNameExists(string modDisplayName) =>
        Directory.Exists(Path.Combine(_modsFolderPath, modDisplayName)) ||
        Directory.Exists(Path.Combine(_modsFolderPath, DisabledPrefix + modDisplayName));
}
