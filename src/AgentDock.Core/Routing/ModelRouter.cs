using AgentDock.Core.Configuration;

namespace AgentDock.Core.Routing;

public sealed record ModelTarget(ProviderConfig Provider, string Model)
{
    public string Selector => $"{Provider.Name},{Model}";
}

public sealed record RouteRequest(
    string? RequestedModel,
    IReadOnlyDictionary<string, string> Headers,
    int EstimatedTokens = 0,
    bool IsThinking = false,
    string? RawBody = null);

public sealed record RouteDecision(
    IReadOnlyList<ModelTarget> Attempts,
    string Source,
    string Reason)
{
    public ModelTarget? Primary => Attempts.Count > 0 ? Attempts[0] : null;
}

/// <summary>
/// Resolves which provider/model should serve a request.
/// Order: explicit "provider,model" → custom rules → built-in Claude Code scenarios → default.
/// Then appends ordered fallbacks.
/// </summary>
public sealed class ModelRouter
{
    public RouteDecision Resolve(AppConfig config, RouteRequest request)
    {
        var router = config.Router;
        var (selector, source, reason) = Pick(config, request);

        var attempts = new List<ModelTarget>();
        if (TryParseSelector(config, selector, out var primary))
            attempts.Add(primary);

        if (router.Fallback.Enabled)
        {
            foreach (var fb in router.Fallback.Models)
            {
                if (TryParseSelector(config, fb, out var t) && !attempts.Any(a => a.Selector == t.Selector))
                    attempts.Add(t);
            }
        }

        return new RouteDecision(attempts, source, reason);
    }

    private static (string selector, string source, string reason) Pick(AppConfig config, RouteRequest request)
    {
        var router = config.Router;
        var model = request.RequestedModel ?? "";

        // 1. Agent explicitly asked for "provider,model".
        if (model.Contains(',') && TryParseSelector(config, model, out _))
            return (model, "explicit", "requested provider,model selector");

        // 2. Custom rules.
        foreach (var rule in router.Rules.Where(r => r.Enabled && !string.IsNullOrWhiteSpace(r.Target)))
        {
            if (!string.IsNullOrEmpty(rule.ModelPrefix) &&
                !model.StartsWith(rule.ModelPrefix, StringComparison.OrdinalIgnoreCase))
                continue;
            if (!string.IsNullOrEmpty(rule.Header) && !request.Headers.ContainsKey(rule.Header.ToLowerInvariant()))
                continue;
            if (!string.IsNullOrEmpty(rule.Contains) &&
                (request.RawBody is null || !request.RawBody.Contains(rule.Contains, StringComparison.Ordinal)))
                continue;
            return (rule.Target, "rule", $"rule {rule.Id}");
        }

        // 3. Built-in Claude Code scenarios.
        if (!string.IsNullOrEmpty(router.LongContext) && request.EstimatedTokens > router.LongContextThreshold)
            return (router.LongContext, "builtin", $"long context ({request.EstimatedTokens} tokens)");
        if (!string.IsNullOrEmpty(router.Background) && model.Contains("haiku", StringComparison.OrdinalIgnoreCase))
            return (router.Background, "builtin", "background (haiku) request");
        if (!string.IsNullOrEmpty(router.Think) && request.IsThinking)
            return (router.Think, "builtin", "thinking enabled");

        // 4. Default.
        return (router.Default, "default", "default route");
    }

    public static bool TryParseSelector(AppConfig config, string? selector, out ModelTarget target)
    {
        target = null!;
        if (string.IsNullOrWhiteSpace(selector)) return false;

        var parts = selector.Split(',', 2, StringSplitOptions.TrimEntries);
        if (parts.Length != 2) return false;

        var provider = config.Providers.FirstOrDefault(p =>
            p.Enabled && string.Equals(p.Name, parts[0], StringComparison.OrdinalIgnoreCase));
        if (provider is null) return false;

        target = new ModelTarget(provider, parts[1]);
        return true;
    }
}
