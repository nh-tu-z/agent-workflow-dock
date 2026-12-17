using System.CommandLine;
using System.Diagnostics;
using AgentDock.Core;
using AgentDock.Core.Configuration;
using AgentDock.Core.Profiles;
using AgentDock.Core.Providers;
using AgentDock.Gateway;

var paths = new AppPaths();
var store = new ConfigStore(paths);

var root = new RootCommand("AgentDock – local model gateway & control plane for coding agents");

// agentdock start
var start = new Command("start", "Run the gateway in the foreground");
start.SetAction(async (_, ct) =>
{
    await using var host = new GatewayHost();
    await host.StartAsync(paths, ct);
    Console.WriteLine($"AgentDock gateway listening on {host.Url}  (Ctrl+C to stop)");
    await host.WaitForShutdownAsync(ct);
    return 0;
});
root.Subcommands.Add(start);

// agentdock status
var status = new Command("status", "Check whether the gateway is running");
status.SetAction(async (_, ct) =>
{
    var cfg = await store.LoadAsync(ct);
    using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(2) };
    try
    {
        var body = await http.GetStringAsync($"{cfg.Endpoint}/health", ct);
        Console.WriteLine($"running  {cfg.Endpoint}  {body}");
        return 0;
    }
    catch
    {
        Console.WriteLine($"stopped  ({cfg.Endpoint})");
        return 1;
    }
});
root.Subcommands.Add(status);

// agentdock config path
var config = new Command("config", "Configuration helpers");
var configPath = new Command("path", "Print the config file location");
configPath.SetAction(_ => Console.WriteLine(store.FilePath));
config.Subcommands.Add(configPath);
root.Subcommands.Add(config);

// agentdock provider add --preset openrouter --key sk-...
var provider = new Command("provider", "Manage providers");
var presetOpt = new Option<string>("--preset") { Description = "Preset id: " + string.Join(", ", ProviderPresets.All.Select(p => p.Id)), Required = true };
var keyOpt = new Option<string>("--key") { Description = "API key", Required = true };
var add = new Command("add", "Add a provider from a preset") { presetOpt, keyOpt };
add.SetAction(async (pr, ct) =>
{
    var preset = ProviderPresets.All.FirstOrDefault(p => p.Id == pr.GetValue(presetOpt));
    if (preset is null) { Console.Error.WriteLine("Unknown preset"); return 1; }
    var cfg = await store.LoadAsync(ct);
    cfg.Providers.RemoveAll(p => p.Name == preset.Id);
    cfg.Providers.Add(ProviderPresets.ToConfig(preset, pr.GetValue(keyOpt)!));
    if (string.IsNullOrEmpty(cfg.Router.Default))
        cfg.Router.Default = $"{preset.Id},{preset.SuggestedModels[0]}";
    await store.SaveAsync(cfg, ct);
    Console.WriteLine($"Added {preset.DisplayName}. Default route: {cfg.Router.Default}");
    return 0;
});
var list = new Command("list", "List providers");
list.SetAction(async (_, ct) =>
{
    var cfg = await store.LoadAsync(ct);
    foreach (var p in cfg.Providers)
        Console.WriteLine($"{p.Name,-12} {p.Protocol,-18} {p.BaseUrl}  [{string.Join(", ", p.Models)}]");
    return 0;
});
provider.Subcommands.Add(add);
provider.Subcommands.Add(list);
root.Subcommands.Add(provider);

// agentdock route default openrouter,anthropic/claude-sonnet-4.5
var route = new Command("route", "Routing");
var selectorArg = new Argument<string>("selector") { Description = "provider,model" };
var routeDefault = new Command("default", "Set the default route") { selectorArg };
routeDefault.SetAction(async (pr, ct) =>
{
    var cfg = await store.LoadAsync(ct);
    cfg.Router.Default = pr.GetValue(selectorArg)!;
    await store.SaveAsync(cfg, ct);
    Console.WriteLine($"Default route = {cfg.Router.Default}");
});
route.Subcommands.Add(routeDefault);
root.Subcommands.Add(route);

// agentdock profile apply claude-code
var profile = new Command("profile", "Agent profiles");
var apply = new Command("apply-claude-code", "Point ~/.claude/settings.json at the gateway");
apply.SetAction(async (_, ct) =>
{
    var cfg = await store.LoadAsync(ct);
    var p = cfg.Profiles.First(x => x.Agent == AgentKind.ClaudeCode);
    var writer = new ClaudeCodeProfileWriter(paths);
    await writer.ApplyAsync(cfg, p, ct);
    Console.WriteLine($"Updated {writer.SettingsFile}");
});
profile.Subcommands.Add(apply);
root.Subcommands.Add(profile);

// agentdock code [args...]  → launches `claude` with env pointing at the gateway
var passthrough = new Argument<string[]>("args") { Arity = ArgumentArity.ZeroOrMore };
var code = new Command("code", "Launch Claude Code through AgentDock") { passthrough };
code.SetAction(async (pr, ct) =>
{
    var cfg = await store.LoadAsync(ct);
    var psi = new ProcessStartInfo(OperatingSystem.IsWindows() ? "claude.cmd" : "claude") { UseShellExecute = false };
    foreach (var a in pr.GetValue(passthrough) ?? []) psi.ArgumentList.Add(a);
    foreach (var (k, v) in ClaudeCodeProfileWriter.BuildEnv(cfg, cfg.Profiles.First(x => x.Agent == AgentKind.ClaudeCode)))
        psi.Environment[k] = v;
    using var proc = Process.Start(psi)!;
    await proc.WaitForExitAsync(ct);
    return proc.ExitCode;
});
root.Subcommands.Add(code);

return await root.Parse(args).InvokeAsync();
