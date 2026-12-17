using System.Runtime.Versioning;

namespace AgentDock.Core.Platform;

/// <summary>
/// Makes the `agentdock` CLI available on PATH after install.
/// Windows: appends the install folder to the *user* PATH (no admin).
/// macOS:   symlinks ~/.local/bin/agentdock → bundled CLI binary.
/// Called from Velopack install/uninstall hooks.
/// </summary>
public static class CliShim
{
    public const string CliName = "agentdock";

    public static void Install(string appDirectory)
    {
        if (OperatingSystem.IsWindows()) AddToUserPath(appDirectory);
        else if (OperatingSystem.IsMacOS() || OperatingSystem.IsLinux()) Symlink(appDirectory);
    }

    public static void Uninstall(string appDirectory)
    {
        if (OperatingSystem.IsWindows()) RemoveFromUserPath(appDirectory);
        else
        {
            var link = LinkPath();
            if (File.Exists(link) || new FileInfo(link).LinkTarget is not null) File.Delete(link);
        }
    }

    private static string LinkPath() =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".local", "bin", CliName);

    private static void Symlink(string appDirectory)
    {
        var target = Path.Combine(appDirectory, CliName);
        if (!File.Exists(target)) return;
        var link = LinkPath();
        Directory.CreateDirectory(Path.GetDirectoryName(link)!);
        if (File.Exists(link) || new FileInfo(link).LinkTarget is not null) File.Delete(link);
        File.CreateSymbolicLink(link, target);
    }

    [SupportedOSPlatform("windows")]
    private static void AddToUserPath(string dir)
    {
        var current = Environment.GetEnvironmentVariable("PATH", EnvironmentVariableTarget.User) ?? "";
        var parts = current.Split(';', StringSplitOptions.RemoveEmptyEntries).ToList();
        if (parts.Any(p => string.Equals(p.TrimEnd('\\'), dir.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase)))
            return;
        parts.Add(dir);
        Environment.SetEnvironmentVariable("PATH", string.Join(';', parts), EnvironmentVariableTarget.User);
    }

    [SupportedOSPlatform("windows")]
    private static void RemoveFromUserPath(string dir)
    {
        var current = Environment.GetEnvironmentVariable("PATH", EnvironmentVariableTarget.User) ?? "";
        var parts = current.Split(';', StringSplitOptions.RemoveEmptyEntries)
            .Where(p => !string.Equals(p.TrimEnd('\\'), dir.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase));
        Environment.SetEnvironmentVariable("PATH", string.Join(';', parts), EnvironmentVariableTarget.User);
    }
}
