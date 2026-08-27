using VPS.Core.Interfaces;
using VPS.Core.Models;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace VPS.Services;

/// <summary>
/// 配置服务，负责加载和保存上位机本地运行参数。
/// </summary>
public sealed class ConfigService : IConfigService
{
    private readonly SemaphoreSlim _fileLock = new(1, 1);

    /// <summary>
    /// 当前通信参数配置。
    /// </summary>
    public CommunicationOptions Communication { get; private set; } = new();

    /// <summary>
    /// 从应用目录的配置文件加载通信参数。
    /// </summary>
    public async Task LoadAsync(CancellationToken cancellationToken)
    {
        var path = Path.Combine(AppContext.BaseDirectory, "appsettings.json");
        await _fileLock.WaitAsync(cancellationToken);
        try
        {
            if (!File.Exists(path))
                return;

            await using var stream = File.OpenRead(path);
            using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
            if (!document.RootElement.TryGetProperty("Communication", out var section))
                return;

            var options = section.Deserialize<CommunicationOptions>(new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            if (options is not null)
                Communication = options;
        }
        finally
        {
            _fileLock.Release();
        }
    }

    /// <summary>
    /// 保存通信参数到当前配置对象。
    /// </summary>
    public async Task SaveCommunicationAsync(CommunicationOptions options, CancellationToken cancellationToken)
    {
        Communication = options;
        await PersistAsync(cancellationToken);
    }

    private async Task PersistAsync(CancellationToken cancellationToken)
    {
        var path = Path.Combine(AppContext.BaseDirectory, "appsettings.json");
        var directory = Path.GetDirectoryName(path) ?? AppContext.BaseDirectory;
        var temporaryPath = Path.Combine(directory, $"{Path.GetFileName(path)}.tmp");

        await _fileLock.WaitAsync(cancellationToken);
        try
        {
            JsonObject root;
            if (File.Exists(path))
            {
                var text = await File.ReadAllTextAsync(path, cancellationToken);
                root = JsonNode.Parse(text)?.AsObject() ?? [];
            }
            else
            {
                root = [];
            }

            root["Communication"] = JsonNode.Parse(JsonSerializer.Serialize(Communication, new JsonSerializerOptions
            {
                WriteIndented = true
            }));

            var json = root.ToJsonString(new JsonSerializerOptions
            {
                WriteIndented = true
            });

            await File.WriteAllTextAsync(temporaryPath, json, cancellationToken);
            File.Move(temporaryPath, path, true);
        }
        finally
        {
            if (File.Exists(temporaryPath))
                File.Delete(temporaryPath);

            _fileLock.Release();
        }
    }
}
