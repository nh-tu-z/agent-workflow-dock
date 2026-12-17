using System.Text.Json;
using System.Text.Json.Serialization;

namespace AgentDock.Core.Configuration;

[JsonSourceGenerationOptions(
    WriteIndented = true,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.Never,
    ReadCommentHandling = JsonCommentHandling.Skip,
    AllowTrailingCommas = true)]
[JsonSerializable(typeof(AppConfig))]
public sealed partial class ConfigJsonContext : JsonSerializerContext;

/// <summary>Loads and saves <c>config.json</c> in the platform data directory.</summary>
public sealed class ConfigStore(AppPaths paths)
{
    private readonly SemaphoreSlim _gate = new(1, 1);

    public string FilePath => paths.ConfigFile;

    public event EventHandler<AppConfig>? Changed;

    public async Task<AppConfig> LoadAsync(CancellationToken ct = default)
    {
        if (!File.Exists(paths.ConfigFile))
        {
            var fresh = new AppConfig();
            await SaveAsync(fresh, ct);
            return fresh;
        }

        await using var stream = File.OpenRead(paths.ConfigFile);
        return await JsonSerializer.DeserializeAsync(stream, ConfigJsonContext.Default.AppConfig, ct)
               ?? new AppConfig();
    }

    public async Task SaveAsync(AppConfig config, CancellationToken ct = default)
    {
        await _gate.WaitAsync(ct);
        try
        {
            Directory.CreateDirectory(paths.ConfigDir);
            var tmp = paths.ConfigFile + ".tmp";
            await using (var stream = File.Create(tmp))
            {
                await JsonSerializer.SerializeAsync(stream, config, ConfigJsonContext.Default.AppConfig, ct);
            }
            File.Move(tmp, paths.ConfigFile, overwrite: true);
        }
        finally
        {
            _gate.Release();
        }
        Changed?.Invoke(this, config);
    }
}
