using AgentDock.Core.Configuration;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace AgentDock.Gateway;

/// <summary>Management API used by the desktop UI / CLI (and a future web UI).</summary>
public static class ManagementEndpoints
{
    public static IEndpointRouteBuilder MapManagementEndpoints(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("/api");

        api.MapGet("/config", (ConfigHolder cfg) => Results.Json(Redact(cfg.Current), ConfigJsonContext.Default.AppConfig));

        api.MapPost("/config/reload", async (ConfigStore store, CancellationToken ct) =>
        {
            var cfg = await store.LoadAsync(ct);
            await store.SaveAsync(cfg, ct); // raises Changed → ConfigHolder refresh
            return Results.NoContent();
        });

        return app;
    }

    private static AppConfig Redact(AppConfig c)
    {
        // Never return raw API keys over HTTP.
        var json = System.Text.Json.JsonSerializer.Serialize(c, ConfigJsonContext.Default.AppConfig);
        var copy = System.Text.Json.JsonSerializer.Deserialize(json, ConfigJsonContext.Default.AppConfig)!;
        foreach (var p in copy.Providers)
            p.ApiKeys = [.. p.ApiKeys.Select(k => k.Length <= 8 ? "****" : $"{k[..4]}…{k[^4..]}")];
        if (!string.IsNullOrEmpty(copy.ApiKey)) copy.ApiKey = "****";
        return copy;
    }
}
