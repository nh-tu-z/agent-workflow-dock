using AgentDock.Core.Configuration;

namespace AgentDock.Core.Providers;

public sealed record ProviderPreset(string Id, string DisplayName, string BaseUrl, ProviderProtocol Protocol, string[] SuggestedModels);

/// <summary>Built-in provider presets (subset of CCR's list; extend in M1).</summary>
public static class ProviderPresets
{
    public static IReadOnlyList<ProviderPreset> All { get; } =
    [
        new("anthropic", "Anthropic", "https://api.anthropic.com", ProviderProtocol.AnthropicMessages,
            ["claude-sonnet-4-5", "claude-haiku-4-5"]),
        new("openai", "OpenAI", "https://api.openai.com/v1", ProviderProtocol.OpenAIChat,
            ["gpt-5", "gpt-5-mini"]),
        new("openrouter", "OpenRouter", "https://openrouter.ai/api/v1", ProviderProtocol.OpenAIChat,
            ["anthropic/claude-sonnet-4.5", "google/gemini-2.5-pro"]),
        new("deepseek", "DeepSeek", "https://api.deepseek.com", ProviderProtocol.OpenAIChat,
            ["deepseek-chat", "deepseek-reasoner"]),
        new("gemini", "Google Gemini", "https://generativelanguage.googleapis.com/v1beta/openai", ProviderProtocol.OpenAIChat,
            ["gemini-2.5-pro", "gemini-2.5-flash"]),
        new("moonshot", "Moonshot / Kimi", "https://api.moonshot.ai/anthropic", ProviderProtocol.AnthropicMessages,
            ["kimi-k2-turbo-preview"]),
        new("zai", "Z.AI", "https://api.z.ai/api/anthropic", ProviderProtocol.AnthropicMessages,
            ["glm-4.6"]),
        new("mistral", "Mistral", "https://api.mistral.ai/v1", ProviderProtocol.OpenAIChat,
            ["mistral-large-latest", "codestral-latest"]),
    ];

    public static ProviderConfig ToConfig(ProviderPreset preset, string apiKey) => new()
    {
        Name = preset.Id,
        BaseUrl = preset.BaseUrl,
        Protocol = preset.Protocol,
        ApiKeys = [apiKey],
        Models = [.. preset.SuggestedModels],
    };
}
