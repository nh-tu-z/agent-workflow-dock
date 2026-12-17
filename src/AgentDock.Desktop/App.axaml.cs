using AgentDock.Core;
using AgentDock.Desktop.ViewModels;
using AgentDock.Desktop.Views;
using AgentDock.Gateway;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;

namespace AgentDock.Desktop;

public partial class App : Application
{
    private readonly AppPaths _paths = new();
    private readonly GatewayHost _gateway = new();
    private MainWindowViewModel? _vm;
    private MainWindow? _window;

    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            _vm = new MainWindowViewModel(_paths, _gateway);
            var minimized = desktop.Args?.Contains("--minimized") == true;
            if (!minimized) ShowMainWindow();

            _ = _vm.InitializeAsync();
            desktop.ShutdownRequested += async (_, _) => await _gateway.StopAsync();
        }

        base.OnFrameworkInitializationCompleted();
    }

    private void ShowMainWindow()
    {
        if (_window is null)
        {
            _window = new MainWindow { DataContext = _vm };
            _window.Closed += (_, _) => _window = null; // closing hides to tray; gateway keeps running
        }
        _window.Show();
        _window.Activate();
    }

    private void OnTrayClicked(object? sender, EventArgs e) => ShowMainWindow();
    private void OnOpenClicked(object? sender, EventArgs e) => ShowMainWindow();
    private void OnToggleGatewayClicked(object? sender, EventArgs e) => _vm?.ToggleGatewayCommand.Execute(null);
    private void OnCheckUpdatesClicked(object? sender, EventArgs e) => _vm?.CheckForUpdatesCommand.Execute(null);

    private async void OnQuitClicked(object? sender, EventArgs e)
    {
        await _gateway.StopAsync();
        (ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.Shutdown();
    }
}
