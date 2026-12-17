using AgentDock.Core.Configuration;
using AgentDock.Core.Routing;
using Xunit;

namespace AgentDock.Core.Tests;

public class ModelRouterTests
{
    private static AppConfig Config() => new()
    {
        Providers =
        [
            new() { Name = "openrouter", BaseUrl = "https://openrouter.ai/api/v1", Models = ["a", "b"] },
            new() { Name = "deepseek", BaseUrl = "https://api.deepseek.com", Models = ["deepseek-chat"] },
        ],
        Router = new()
        {
            Default = "openrouter,a",
            Background = "deepseek,deepseek-chat",
            LongContext = "openrouter,b",
            LongContextThreshold = 1000,
            Fallback = new() { Enabled = true, Models = ["deepseek,deepseek-chat"] },
        },
    };

    private static RouteRequest Req(string? model, int tokens = 10) =>
        new(model, new Dictionary<string, string>(), tokens);

    [Fact]
    public void Uses_default_route_with_fallback()
    {
        var d = new ModelRouter().Resolve(Config(), Req("claude-sonnet-4-5"));
        Assert.Equal("default", d.Source);
        Assert.Equal(["openrouter,a", "deepseek,deepseek-chat"], d.Attempts.Select(a => a.Selector));
    }

    [Fact]
    public void Haiku_goes_to_background_model()
    {
        var d = new ModelRouter().Resolve(Config(), Req("claude-haiku-4-5"));
        Assert.Equal("deepseek,deepseek-chat", d.Primary!.Selector);
        Assert.Single(d.Attempts); // fallback de-duplicated
    }

    [Fact]
    public void Long_context_wins_over_default()
    {
        var d = new ModelRouter().Resolve(Config(), Req("claude-sonnet-4-5", tokens: 5000));
        Assert.Equal("openrouter,b", d.Primary!.Selector);
    }

    [Fact]
    public void Explicit_selector_is_respected()
    {
        var d = new ModelRouter().Resolve(Config(), Req("deepseek,deepseek-chat"));
        Assert.Equal("explicit", d.Source);
    }

    [Fact]
    public void Unknown_provider_yields_no_attempts()
    {
        var cfg = Config();
        cfg.Router.Default = "nope,x";
        cfg.Router.Fallback.Enabled = false;
        Assert.Empty(new ModelRouter().Resolve(cfg, Req("claude-sonnet-4-5")).Attempts);
    }
}
