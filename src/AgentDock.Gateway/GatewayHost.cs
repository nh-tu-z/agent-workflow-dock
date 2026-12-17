using AgentDock.Core;
using AgentDock.Core.Configuration;
using AgentDock.Core.Routing;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace AgentDock.Gateway;

/// <summary>
/// Hosts the local model gateway. Used in-process by the desktop app and by `agentdock start`.
/// </summary>
public sealed class GatewayHost : IAsyncDisposable
{
    private WebApplication? _app;

    public bool IsRunning => _app is not null;
    public string? Url { get; private set; }

    public async Task StartAsync(AppPaths paths, CancellationToken ct = default)
    {
        if (_app is not null) return;

        var store = new ConfigStore(paths);
        var config = await store.LoadAsync(ct);

        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders().AddSimpleConsole(o => o.SingleLine = true);
        builder.WebHost.UseUrls(config.Endpoint);

        builder.Services.AddSingleton(paths);
        builder.Services.AddSingleton(store);
        builder.Services.AddSingleton(new ConfigHolder(config, store));
        builder.Services.AddSingleton<ModelRouter>();
        builder.Services.AddHttpClient("upstream", c => c.Timeout = TimeSpan.FromMilliseconds(config.ApiTimeoutMs));
        builder.Services.ConfigureHttpJsonOptions(o =>
            o.SerializerOptions.TypeInfoResolverChain.Insert(0, GatewayJsonContext.Default));

        var app = builder.Build();
        app.UseMiddleware<ApiKeyMiddleware>();
        app.MapGatewayEndpoints();
        app.MapManagementEndpoints();

        await app.StartAsync(ct);
        _app = app;
        Url = config.Endpoint;
    }

    public async Task StopAsync(CancellationToken ct = default)
    {
        if (_app is null) return;
        await _app.StopAsync(ct);
        await _app.DisposeAsync();
        _app = null;
        Url = null;
    }

    public async Task WaitForShutdownAsync(CancellationToken ct = default)
    {
        if (_app is not null) await _app.WaitForShutdownAsync(ct);
    }

    public async ValueTask DisposeAsync() => await StopAsync();
}

/// <summary>Live config snapshot that reloads when the file is saved.</summary>
public sealed class ConfigHolder
{
    public AppConfig Current { get; private set; }

    public ConfigHolder(AppConfig initial, ConfigStore store)
    {
        Current = initial;
        store.Changed += (_, cfg) => Current = cfg;
    }
}
