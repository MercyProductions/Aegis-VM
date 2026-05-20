using System.Text.Json;

namespace AegisVMCore.Controller;

public sealed class JsonlLogWriter
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = false
    };

    private readonly string _path;

    public JsonlLogWriter(string path)
    {
        _path = path;
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
    }

    public string PathOnDisk => _path;

    public async Task WriteAsync(AegisHarnessEvent entry, CancellationToken cancellationToken = default)
    {
        var json = JsonSerializer.Serialize(entry, Options);
        await File.AppendAllTextAsync(_path, json + Environment.NewLine, cancellationToken);
    }

    public static JsonlLogWriter CreateDefault(string repositoryRoot, string runId)
    {
        var fileName = $"harness-{DateTimeOffset.UtcNow:yyyyMMdd-HHmmss}-{runId}.jsonl";
        return new JsonlLogWriter(Path.Combine(repositoryRoot, "logs", fileName));
    }
}

