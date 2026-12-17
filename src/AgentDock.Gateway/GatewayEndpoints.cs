using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using AgentDock.Core.Configuration;
using AgentDock.Core.Routing;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Logging;

namespace AgentDock.Gateway;

public sealed record ErrorBody(string Type, string Message);
public sealed record HealthBody(string Status, string Version);
public sealed record ModelItem(string Id, string Object, string OwnedBy);
public sealed record ModelList(string Object, List<ModelItem> Data);

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.SnakeCaseLower)]
[JsonSerializable(typeof(ErrorBody))]
[JsonSerializable(typeof(HealthBody))]
[JsonSerializable(typeof(ModelList))]
internal sealed partial class GatewayJsonContext : JsonSerializerContext;

public static class GatewayEndpoints
{
    private static readonly string Version =
        typeof(GatewayEndpoints).Assembly.GetName().Version?.ToString(3) ?? "0.0.0";

    public static IEndpointRouteBuilder MapGatewayEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/health", () => new HealthBody("ok", Version));

        // OpenAI-style model list: every "provider,model" the router can target.
        app.MapGet("/v1/models", (ConfigHolder cfg) => new ModelList("list",
            [.. cfg.Current.Providers.Where(p => p.Enabled)
                .SelectMany(p => p.Models.Select(m => new ModelItem($"{p.Name},{m}", "model", p.Name)))]));

        app.MapPost("/v1/messages", HandleAnthropicMessages);
        app.MapPost("/v1/chat/completions", (HttpContext ctx) =>
            NotYet(ctx, "OpenAI Chat ingress is planned for milestone M1."));

        return app;
    }

    /// <summary>
    /// Anthropic Messages ingress (what Claude Code speaks).
    /// M0: passthrough + streaming to Anthropic-compatible providers, with ordered fallback.
    /// M1: Anthropic ⇄ OpenAI protocol adapter for OpenAI-compatible providers.
    /// </summary>
    private static async Task HandleAnthropicMessages(
        HttpContext ctx, ConfigHolder cfg, ModelRouter router, IHttpClientFactory http, ILoggerFactory lf)
    {
        var log = lf.CreateLogger("Gateway");
        using var reader = new StreamReader(ctx.Request.Body, Encoding.UTF8);
        var raw = await reader.ReadToEndAsync(ctx.RequestAborted);

        using var doc = JsonDocument.Parse(raw);
        var requestedModel = doc.RootElement.TryGetProperty("model", out var m) ? m.GetString() : null;
        var thinking = doc.RootElement.TryGetProperty("thinking", out _);

        var headers = ctx.Request.Headers.ToDictionary(h => h.Key.ToLowerInvariant(), h => h.Value.ToString());
        var decision = router.Resolve(cfg.Current, new RouteRequest(
            requestedModel, headers, EstimatedTokens: raw.Length / 4, IsThinking: thinking, RawBody: raw));

        if (decision.Attempts.Count == 0)
        {
            ctx.Response.StatusCode = StatusCodes.Status400BadRequest;
            await ctx.Response.WriteAsJsonAsync(new ErrorBody("invalid_request_error",
                "No route configured. Add a provider and set Router.Default to \"provider,model\"."),
                GatewayJsonContext.Default.ErrorBody);
            return;
        }

        var client = http.CreateClient("upstream");
        foreach (var target in decision.Attempts)
        {
            if (target.Provider.Protocol != ProviderProtocol.AnthropicMessages)
            {
                log.LogWarning("Skipping {Selector}: protocol {Protocol} adapter arrives in M1", target.Selector, target.Provider.Protocol);
                continue;
            }

            var body = RewriteModel(doc.RootElement, target.Model);
            using var upstream = new HttpRequestMessage(HttpMethod.Post,
                target.Provider.BaseUrl.TrimEnd('/') + "/v1/messages")
            {
                Content = new StringContent(body, Encoding.UTF8, "application/json"),
            };
            upstream.Headers.Add("x-api-key", target.Provider.ApiKeys.FirstOrDefault() ?? "");
            upstream.Headers.Add("anthropic-version",
                headers.GetValueOrDefault("anthropic-version", "2023-06-01"));
            if (headers.TryGetValue("anthropic-beta", out var beta)) upstream.Headers.Add("anthropic-beta", beta);

            try
            {
                using var resp = await client.SendAsync(upstream, HttpCompletionOption.ResponseHeadersRead, ctx.RequestAborted);
                if ((int)resp.StatusCode >= 500 || (int)resp.StatusCode == 429)
                {
                    log.LogWarning("{Selector} failed with {Status}, trying next", target.Selector, (int)resp.StatusCode);
                    continue;
                }

                log.LogInformation("{Source}: {Requested} → {Selector} ({Reason})",
                    decision.Source, requestedModel, target.Selector, decision.Reason);
                ctx.Response.StatusCode = (int)resp.StatusCode;
                ctx.Response.ContentType = resp.Content.Headers.ContentType?.ToString() ?? "application/json";
                ctx.Response.Headers["x-agentdock-route"] = target.Selector;
                await using var stream = await resp.Content.ReadAsStreamAsync(ctx.RequestAborted);
                await stream.CopyToAsync(ctx.Response.Body, ctx.RequestAborted); // streams SSE chunks as they arrive
                return;
            }
            catch (HttpRequestException ex)
            {
                log.LogWarning(ex, "{Selector} unreachable, trying next", target.Selector);
            }
        }

        ctx.Response.StatusCode = StatusCodes.Status502BadGateway;
        await ctx.Response.WriteAsJsonAsync(new ErrorBody("api_error", "All routed providers failed."),
            GatewayJsonContext.Default.ErrorBody);
    }

    private static string RewriteModel(JsonElement root, string model)
    {
        using var ms = new MemoryStream();
        using (var w = new Utf8JsonWriter(ms))
        {
            w.WriteStartObject();
            foreach (var p in root.EnumerateObject())
            {
                if (p.NameEquals("model")) continue;
                p.WriteTo(w);
            }
            w.WriteString("model", model);
            w.WriteEndObject();
        }
        return Encoding.UTF8.GetString(ms.ToArray());
    }

    private static Task NotYet(HttpContext ctx, string message)
    {
        ctx.Response.StatusCode = StatusCodes.Status501NotImplemented;
        return ctx.Response.WriteAsJsonAsync(new ErrorBody("not_implemented", message), GatewayJsonContext.Default.ErrorBody);
    }
}
