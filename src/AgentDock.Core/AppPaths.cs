namespace AgentDock.Core;

/// <summary>
/// Platform specific locations.
/// Windows: %APPDATA%\AgentDock  ·  macOS: ~/Library/Application Support/AgentDock  ·  Linux: $XDG_CONFIG_HOME/agentdock
/// Override with AGENTDOCK_HOME.
/// </summary>
public sealed class AppPaths
{
    public const string AppName = "AgentDock";

    public string ConfigDir { get; }
    public string ConfigFile => Path.Combine(ConfigDir, "config.json");
    public string LogsDir => Path.Combine(ConfigDir, "logs");
    public string RequestLogDb => Path.Combine(ConfigDir, "request-logs.sqlite");
    public string PidFile => Path.Combine(ConfigDir, "gateway.pid");
    public string UserHome { get; }

    public AppPaths(string? overrideHome = null)
    {
        UserHome = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        ConfigDir = overrideHome
                    ?? Environment.GetEnvironmentVariable("AGENTDOCK_HOME")
                    ?? DefaultConfigDir(UserHome);
    }

    private static string DefaultConfigDir(string home)
    {
        if (OperatingSystem.IsWindows())
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), AppName);
        if (OperatingSystem.IsMacOS())
            return Path.Combine(home, "Library", "Application Support", AppName);

        var xdg = Environment.GetEnvironmentVariable("XDG_CONFIG_HOME");
        return Path.Combine(string.IsNullOrEmpty(xdg) ? Path.Combine(home, ".config") : xdg, "agentdock");
    }

    /// <summary>Expands a leading "~" to the user home directory.</summary>
    public string Expand(string path) =>
        path.StartsWith('~') ? Path.Combine(UserHome, path.TrimStart('~', '/', '\\')) : path;
}
