using System.Text.Json;
using System.Text.Json.Nodes;
using AgentDock.Core.Configuration;

namespace AgentDock.Core.Profiles;

/// <summary>
/// Points Claude Code at the gateway by merging an "env" block into ~/.claude/settings.json.
/// Existing keys are preserved; a backup is written the first time.
/// </summary>
public sealed class ClaudeCodeProfileWriter(AppPaths paths)
{
    public string SettingsFile => paths.Expand("~/.claude/settings.json");

    public static Dictionary<string, string> BuildEnv(AppConfig config, AgentProfile profile)
    {
        var env = new Dictionary<string, string>
        {
            ["ANTHROPIC_BASE_URL"] = config.Endpoint,
            ["ANTHROPIC_AUTH_TOKEN"] = string.IsNullOrEmpty(config.ApiKey) ? "agentdock" : config.ApiKey,
            ["API_TIMEOUT_MS"] = config.ApiTimeoutMs.ToString(),
            ["DISABLE_TELEMETRY"] = "1",
        };
        if (!string.IsNullOrEmpty(profile.Model)) env["ANTHROPIC_MODEL"] = profile.Model;
        if (!string.IsNullOrEmpty(profile.SmallFastModel)) env["ANTHROPIC_SMALL_FAST_MODEL"] = profile.SmallFastModel;
        foreach (var (k, v) in profile.Env) env[k] = v;
        return env;
    }

    public async Task ApplyAsync(AppConfig config, AgentProfile profile, CancellationToken ct = default)
    {
        var file = SettingsFile;
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);

        JsonObject root = [];
        if (File.Exists(file))
        {
            var backup = file + ".agentdock.bak";
            if (!File.Exists(backup)) File.Copy(file, backup);
            var text = await File.ReadAllTextAsync(file, ct);
            root = JsonNode.Parse(text) as JsonObject ?? [];
        }

        var envNode = root["env"] as JsonObject ?? [];
        foreach (var (k, v) in BuildEnv(config, profile)) envNode[k] = v;
        root["env"] = envNode;

        await File.WriteAllTextAsync(file, root.ToJsonString(new JsonSerializerOptions { WriteIndented = true }), ct);
    }
}
