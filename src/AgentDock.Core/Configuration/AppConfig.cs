using System.Text.Json.Serialization;

namespace AgentDock.Core.Configuration;

/// <summary>Wire protocol spoken by an upstream provider.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<ProviderProtocol>))]
public enum ProviderProtocol
{
    OpenAIChat,
    OpenAIResponses,
    AnthropicMessages,
    GeminiGenerateContent,
}

public sealed class AppConfig
{
    public string Host { get; set; } = "127.0.0.1";
    public int Port { get; set; } = 3456;

    /// <summary>Optional key that agents must send (x-api-key / Bearer) to use the gateway.</summary>
    public string ApiKey { get; set; } = "";
    public int ApiTimeoutMs { get; set; } = 600_000;

    public List<ProviderConfig> Providers { get; set; } = [];
    public RouterConfig Router { get; set; } = new();
    public List<AgentProfile> Profiles { get; set; } =
    [
        new() { Id = "default-claude-code", Agent = AgentKind.ClaudeCode, Name = "Claude Code" },
        new() { Id = "default-codex", Agent = AgentKind.Codex, Name = "Codex" },
    ];

    public bool LaunchAtLogin { get; set; }
    public bool AutoStartGateway { get; set; } = true;
    public string Theme { get; set; } = "system";

    public string Endpoint => $"http://{Host}:{Port}";
}

public sealed class ProviderConfig
{
    public string Name { get; set; } = "";
    public string BaseUrl { get; set; } = "";
    public ProviderProtocol Protocol { get; set; } = ProviderProtocol.OpenAIChat;

    /// <summary>
    /// Secret reference (e.g. "secret:openrouter") resolved via <see cref="Secrets.ISecretStore"/>,
    /// or a literal key for development.
    /// </summary>
    public List<string> ApiKeys { get; set; } = [];
    public List<string> Models { get; set; } = [];
    public bool Enabled { get; set; } = true;
}

public sealed class RouterConfig
{
    /// <summary>Default target as "provider,model".</summary>
    public string Default { get; set; } = "";
    public string Background { get; set; } = "";
    public string Think { get; set; } = "";
    public string LongContext { get; set; } = "";
    public int LongContextThreshold { get; set; } = 60_000;

    public FallbackConfig Fallback { get; set; } = new();
    public List<RouteRule> Rules { get; set; } = [];
}

public sealed class FallbackConfig
{
    public bool Enabled { get; set; }
    public int RetryCount { get; set; } = 1;
    /// <summary>Ordered list of "provider,model" fallbacks.</summary>
    public List<string> Models { get; set; } = [];
}

public sealed class RouteRule
{
    public string Id { get; set; } = Guid.NewGuid().ToString("n");
    public bool Enabled { get; set; } = true;
    /// <summary>Header name to match (case-insensitive). Empty = ignore.</summary>
    public string Header { get; set; } = "";
    /// <summary>Requested model prefix to match, e.g. "claude-3-5-haiku". Empty = ignore.</summary>
    public string ModelPrefix { get; set; } = "";
    public string Contains { get; set; } = "";
    public string Target { get; set; } = "";
}

[JsonConverter(typeof(JsonStringEnumConverter<AgentKind>))]
public enum AgentKind { ClaudeCode, Codex, OpenCode, KimiCli }

public sealed class AgentProfile
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public AgentKind Agent { get; set; }
    public bool Enabled { get; set; } = true;
    public string Model { get; set; } = "";
    public string SmallFastModel { get; set; } = "";
    public Dictionary<string, string> Env { get; set; } = [];
}
