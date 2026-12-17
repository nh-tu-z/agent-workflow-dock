using System.Collections.ObjectModel;
using AgentDock.Core;
using AgentDock.Core.Configuration;
using AgentDock.Core.Platform;
using AgentDock.Core.Profiles;
using AgentDock.Gateway;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Velopack;
using Velopack.Sources;

namespace AgentDock.Desktop.ViewModels;

public partial class MainWindowViewModel(AppPaths paths, GatewayHost gateway) : ObservableObject
{
    // Change to your repository before the first release.
    private const string UpdateRepoUrl = "https://github.com/your-org/agentdock";

    private readonly ConfigStore _store = new(paths);
    private AppConfig _config = new();

    [ObservableProperty] private string _gatewayStatus = "Stopped";
    [ObservableProperty] private string _endpoint = "";
    [ObservableProperty] private string _defaultRoute = "";
    [ObservableProperty] private bool _launchAtLogin;
    [ObservableProperty] private string _statusMessage = "";
    [ObservableProperty] private string _version = VersionString();

    public ObservableCollection<string> Providers { get; } = [];
    public string ConfigPath => _store.FilePath;

    public async Task InitializeAsync()
    {
        _config = await _store.LoadAsync();
        Endpoint = _config.Endpoint;
        DefaultRoute = _config.Router.Default;
        LaunchAtLogin = _config.LaunchAtLogin;
        Providers.Clear();
        foreach (var p in _config.Providers) Providers.Add($"{p.Name}  ·  {p.Protocol}  ·  {p.BaseUrl}");

        if (_config.AutoStartGateway) await StartGatewayAsync();
    }

    [RelayCommand]
    private async Task ToggleGateway()
    {
        if (gateway.IsRunning)
        {
            await gateway.StopAsync();
            GatewayStatus = "Stopped";
        }
        else
        {
            await StartGatewayAsync();
        }
    }

    private async Task StartGatewayAsync()
    {
        try
        {
            await gateway.StartAsync(paths);
            GatewayStatus = $"Running on {gateway.Url}";
        }
        catch (Exception ex)
        {
            GatewayStatus = "Failed";
            StatusMessage = $"Could not start gateway: {ex.Message}";
        }
    }

    [RelayCommand]
    private async Task SaveRouting()
    {
        _config.Router.Default = DefaultRoute.Trim();
        _config.LaunchAtLogin = LaunchAtLogin;
        await _store.SaveAsync(_config);
        Core.Platform.LaunchAtLogin.Set(LaunchAtLogin, Environment.ProcessPath ?? "");
        StatusMessage = "Saved.";
    }

    [RelayCommand]
    private async Task ApplyClaudeCodeProfile()
    {
        var writer = new ClaudeCodeProfileWriter(paths);
        await writer.ApplyAsync(_config, _config.Profiles.First(p => p.Agent == AgentKind.ClaudeCode));
        StatusMessage = $"Claude Code now points to {_config.Endpoint} ({writer.SettingsFile})";
    }

    [RelayCommand]
    private async Task CheckForUpdates()
    {
        try
        {
            var mgr = new UpdateManager(new GithubSource(UpdateRepoUrl, null, prerelease: false));
            if (!mgr.IsInstalled)
            {
                StatusMessage = "Updates are only available in the installed app.";
                return;
            }
            var update = await mgr.CheckForUpdatesAsync();
            if (update is null)
            {
                StatusMessage = "You are on the latest version.";
                return;
            }
            StatusMessage = $"Downloading {update.TargetFullRelease.Version}…";
            await mgr.DownloadUpdatesAsync(update);
            mgr.ApplyUpdatesAndRestart(update);
        }
        catch (Exception ex)
        {
            StatusMessage = $"Update check failed: {ex.Message}";
        }
    }

    private static string VersionString() =>
        "v" + (typeof(MainWindowViewModel).Assembly.GetName().Version?.ToString(3) ?? "0.0.0");
}
