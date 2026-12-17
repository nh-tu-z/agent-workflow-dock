using System.Runtime.Versioning;

namespace AgentDock.Core.Platform;

/// <summary>Registers the app to start when the user logs in (HKCU Run key / LaunchAgent).</summary>
public static class LaunchAtLogin
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string MacLabel = "com.agentdock.app";

    public static void Set(bool enabled, string executablePath)
    {
        if (OperatingSystem.IsWindows()) SetWindows(enabled, executablePath);
        else if (OperatingSystem.IsMacOS()) SetMac(enabled, executablePath);
    }

    [SupportedOSPlatform("windows")]
    private static void SetWindows(bool enabled, string exe)
    {
        using var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(RunKey, writable: true)
                        ?? Microsoft.Win32.Registry.CurrentUser.CreateSubKey(RunKey);
        if (enabled) key.SetValue(AppPaths.AppName, $"\"{exe}\" --minimized");
        else key.DeleteValue(AppPaths.AppName, throwOnMissingValue: false);
    }

    private static void SetMac(bool enabled, string exe)
    {
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var plist = Path.Combine(home, "Library", "LaunchAgents", $"{MacLabel}.plist");
        if (!enabled)
        {
            if (File.Exists(plist)) File.Delete(plist);
            return;
        }

        Directory.CreateDirectory(Path.GetDirectoryName(plist)!);
        File.WriteAllText(plist, $"""
            <?xml version="1.0" encoding="UTF-8"?>
            <!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
            <plist version="1.0">
            <dict>
              <key>Label</key><string>{MacLabel}</string>
              <key>ProgramArguments</key>
              <array><string>{exe}</string><string>--minimized</string></array>
              <key>RunAtLoad</key><true/>
            </dict>
            </plist>
            """);
    }
}
