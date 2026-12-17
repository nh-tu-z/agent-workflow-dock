using AgentDock.Core.Platform;
using Avalonia;
using Velopack;

namespace AgentDock.Desktop;

internal static class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        // MUST run first: handles Velopack install / update / uninstall hooks and exits early when needed.
        var velo = VelopackApp.Build();
        if (OperatingSystem.IsWindows())
        {
            velo.OnAfterInstallFastCallback(_ => CliShim.Install(AppContext.BaseDirectory))
                .OnAfterUpdateFastCallback(_ => CliShim.Install(AppContext.BaseDirectory))
                .OnBeforeUninstallFastCallback(_ =>
                {
                    CliShim.Uninstall(AppContext.BaseDirectory);
                    LaunchAtLogin.Set(false, Environment.ProcessPath ?? "");
                });
        }
        velo.Run();

        // On macOS (.pkg / .app bundle), Velopack fast callbacks don't run; ensure ~/.local/bin/agentdock symlink exists on launch.
        if (OperatingSystem.IsMacOS())
        {
            try { CliShim.Install(AppContext.BaseDirectory); } catch { /* best-effort */ }
        }

        BuildAvaloniaApp().StartWithClassicDesktopLifetime(args, Avalonia.Controls.ShutdownMode.OnExplicitShutdown);
    }

    // Also used by the Avalonia designer.
    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .LogToTrace();
}
