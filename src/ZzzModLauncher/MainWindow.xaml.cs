using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using ZzzModLauncher.Models;
using ZzzModLauncher.Services;

namespace ZzzModLauncher;

public partial class MainWindow : Window
{
    private AppSettings _settings = AppSettings.Load();
    private ModLibrary? _modLibrary;
    private readonly ObservableCollection<InstalledMod> _installedMods = new();
    private readonly ObservableCollection<NexusMod> _searchResults = new();

    public MainWindow()
    {
        InitializeComponent();

        InstalledModsListView.ItemsSource = _installedMods;
        SearchResultsListView.ItemsSource = _searchResults;

        LoadSettingsIntoFields();
        RebuildModLibrary();
        RefreshInstalledMods();

        PendingNxmLink.Subscribe(uri => Dispatcher.Invoke(() => _ = HandleNxmLinkAsync(uri)));
    }

    private void LoadSettingsIntoFields()
    {
        ApiKeyBox.Text = _settings.NexusApiKey;
        GameDomainBox.Text = _settings.NexusGameDomain;
        GameExePathBox.Text = _settings.GameExecutablePath;
    }

    private void RebuildModLibrary()
    {
        _modLibrary = string.IsNullOrWhiteSpace(_settings.ModsFolderPath)
            ? null
            : new ModLibrary(_settings.ModsFolderPath!);
    }

    private void RefreshInstalledMods()
    {
        _installedMods.Clear();
        if (_modLibrary == null) return;
        foreach (var mod in _modLibrary.ListInstalledMods())
            _installedMods.Add(mod);
    }

    // ---------------------------------------------------------------- Mods tab

    private void RefreshModsButton_Click(object sender, RoutedEventArgs e) => RefreshInstalledMods();

    private void LaunchButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            GameLauncherService.Launch(_settings.GameExecutablePath);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Can't launch", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void ModEnabledCheckBox_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not CheckBox { Tag: InstalledMod mod } checkBox || _modLibrary == null) return;
        try
        {
            _modLibrary.SetEnabled(mod, checkBox.IsChecked == true);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"Couldn't toggle '{mod.DisplayName}': {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        RefreshInstalledMods();
    }

    private void InstallFromFileButton_Click(object sender, RoutedEventArgs e)
    {
        if (_modLibrary == null || string.IsNullOrWhiteSpace(_settings.ModsFolderPath))
        {
            MessageBox.Show(this, "Set and save the game exe path in Settings first.", "Game path needed",
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Title = "Select a downloaded mod archive",
            Filter = "Zip archives (*.zip)|*.zip",
        };
        if (dialog.ShowDialog(this) != true) return;

        // Nexus's manually-downloaded filenames are usually close enough to the mod's real
        // name to use as-is (e.g. "Nicole_Over_Yvonne-123-1-0.zip"); rename the installed
        // folder afterwards in the Mods tab if you want something tidier.
        string modDisplayName = System.IO.Path.GetFileNameWithoutExtension(dialog.FileName);

        try
        {
            var installer = new ModInstaller(_settings.ModsFolderPath);
            installer.InstallFromLocalArchive(dialog.FileName, modDisplayName);
            RefreshInstalledMods();
            MessageBox.Show(this, $"Installed '{modDisplayName}'.", "Mod installed", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"Couldn't install that archive: {ex.Message}", "Install failed", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void UninstallModButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: InstalledMod mod } || _modLibrary == null) return;
        var result = MessageBox.Show(this, $"Delete '{mod.DisplayName}' from the Mods folder?", "Uninstall mod",
            MessageBoxButton.YesNo, MessageBoxImage.Question);
        if (result != MessageBoxResult.Yes) return;

        _modLibrary.Uninstall(mod);
        RefreshInstalledMods();
    }

    // ---------------------------------------------------------------- Browse tab

    private async void SearchButton_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(_settings.NexusApiKey))
        {
            MessageBox.Show(this, "Set your Nexus API key in Settings first.", "API key needed", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        _searchResults.Clear();
        var client = new NexusApiClient(_settings.NexusApiKey);
        try
        {
            var results = await client.SearchModsAsync(_settings.NexusGameDomain, SearchBox.Text);
            foreach (var mod in results)
                _searchResults.Add(mod);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"Search failed: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void OpenModOnNexusButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: NexusMod mod }) return;
        string url = $"https://www.nexusmods.com/{_settings.NexusGameDomain}/mods/{mod.ModId}";
        Process.Start(new ProcessStartInfo { FileName = url, UseShellExecute = true });
    }

    // ---------------------------------------------------------------- Settings tab

    private void SaveSettingsButton_Click(object sender, RoutedEventArgs e)
    {
        _settings.NexusApiKey = ApiKeyBox.Text.Trim();
        _settings.NexusGameDomain = GameDomainBox.Text.Trim();
        _settings.GameExecutablePath = GameExePathBox.Text.Trim();
        _settings.Save();

        RebuildModLibrary();
        RefreshInstalledMods();
        SettingsStatusText.Text = "Saved.";
    }

    private void BrowseGameExeButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Title = "Select ZenlessZoneZero.exe",
            Filter = "Executable (*.exe)|*.exe",
        };
        if (dialog.ShowDialog(this) == true)
            GameExePathBox.Text = dialog.FileName;
    }

    private async void InstallZzmiButton_Click(object sender, RoutedEventArgs e)
    {
        string? installFolder = _settings.GameInstallFolder;
        if (installFolder == null)
        {
            MessageBox.Show(this, "Set and save the game exe path first.", "Game path needed", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        InstallZzmiButton.IsEnabled = false;
        var progress = new Progress<string>(msg => SettingsStatusText.Text = msg);
        try
        {
            var installer = new ZzmiInstallerService();
            string version = await installer.InstallOrUpdateAsync(installFolder, progress);
            SettingsStatusText.Text = $"ZZMI {version} installed into {installFolder}.";
            RebuildModLibrary();
            RefreshInstalledMods();
        }
        catch (Exception ex)
        {
            SettingsStatusText.Text = $"ZZMI install failed: {ex.Message}";
        }
        finally
        {
            InstallZzmiButton.IsEnabled = true;
        }
    }

    private async void ValidateKeyButton_Click(object sender, RoutedEventArgs e)
    {
        SettingsStatusText.Text = "Checking...";
        try
        {
            var client = new NexusApiClient(ApiKeyBox.Text.Trim());
            var (isPremium, name) = await client.ValidateKeyAsync();
            SettingsStatusText.Text = $"Key OK — logged in as {name} ({(isPremium ? "Premium" : "Free")} account).";
        }
        catch (Exception ex)
        {
            SettingsStatusText.Text = $"Key check failed: {ex.Message}";
        }
    }

    private void RegisterNxmButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            NxmProtocolHandler.RegisterForCurrentUser();
            SettingsStatusText.Text = "nxm:// links will now open in this app.";
        }
        catch (Exception ex)
        {
            SettingsStatusText.Text = $"Couldn't register the nxm:// handler: {ex.Message}";
        }
    }

    // ---------------------------------------------------------------- Incoming nxm:// links

    private async Task HandleNxmLinkAsync(string nxmUri)
    {
        if (_modLibrary == null)
        {
            MessageBox.Show(this, "Set and save the game exe path in Settings before installing mods.", "Game path needed",
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        if (string.IsNullOrWhiteSpace(_settings.NexusApiKey))
        {
            MessageBox.Show(this, "Set your Nexus API key in Settings before installing mods.", "API key needed",
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        try
        {
            var link = NxmProtocolHandler.Parse(nxmUri);
            var client = new NexusApiClient(_settings.NexusApiKey);
            var fileUrl = await client.GenerateDownloadUrlFromNxmAsync(link);

            // Nexus doesn't hand back the mod's display name in the nxm link itself, so
            // fall back to the mod id until the user renames the installed folder.
            string modDisplayName = $"mod_{link.ModId}";

            var installer = new ModInstaller(_settings.ModsFolderPath!); // non-null: _modLibrary == null check above already guards this
            await installer.DownloadAndInstallAsync(fileUrl, modDisplayName);

            RefreshInstalledMods();
            MessageBox.Show(this, $"Installed '{modDisplayName}'.", "Mod installed", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"Couldn't install that mod: {ex.Message}", "Install failed", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
