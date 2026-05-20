using System.Text.Json;
using AegisVM.Core;
using AegisVM.Core.Serialization;

namespace AegisVM.Host;

public sealed class AegisLogStore
{
    private readonly AegisPaths _paths;
    private readonly object _gate = new();

    public AegisLogStore(AegisPaths paths)
    {
        _paths = paths;
    }

    public void Append(VmLogEntry entry)
    {
        _paths.EnsureCreated();
        var file = Path.Combine(_paths.LogDirectory, $"aegisvm-{DateTimeOffset.Now:yyyyMMdd}.jsonl");
        var line = JsonSerializer.Serialize(entry, AegisJson.Options);
        var cleanLine = line.Replace(Environment.NewLine, string.Empty) + Environment.NewLine;

        lock (_gate)
        {
            File.AppendAllText(file, cleanLine);
            if (entry.VmId is { } vmId)
            {
                _paths.EnsureVmDirectories(vmId);
                var vmLog = Path.Combine(_paths.GetVmLogDirectory(vmId), $"vm-{DateTimeOffset.Now:yyyyMMdd}.jsonl");
                File.AppendAllText(vmLog, cleanLine);
            }
        }
    }

    public IReadOnlyList<VmLogEntry> ReadRecent(int count = 400)
    {
        _paths.EnsureCreated();
        var files = Directory.GetFiles(_paths.LogDirectory, "aegisvm-*.jsonl")
            .OrderByDescending(File.GetLastWriteTimeUtc)
            .Take(5);

        var entries = new List<VmLogEntry>();
        foreach (var file in files)
        {
            foreach (var line in File.ReadLines(file).Reverse().Take(count))
            {
                try
                {
                    var entry = JsonSerializer.Deserialize<VmLogEntry>(line, AegisJson.Options);
                    if (entry is not null)
                    {
                        entries.Add(entry);
                    }
                }
                catch (JsonException)
                {
                    // Corrupt log lines should not stop the desktop app from opening.
                }
            }
        }

        return entries
            .OrderByDescending(entry => entry.Timestamp)
            .Take(count)
            .ToList();
    }

    public IReadOnlyList<VmLogEntry> ReadRecentForVm(Guid vmId, int count = 200)
    {
        _paths.EnsureVmDirectories(vmId);
        var files = Directory.GetFiles(_paths.GetVmLogDirectory(vmId), "vm-*.jsonl")
            .OrderByDescending(File.GetLastWriteTimeUtc)
            .Take(5);

        var entries = new List<VmLogEntry>();
        foreach (var file in files)
        {
            foreach (var line in File.ReadLines(file).Reverse().Take(count))
            {
                try
                {
                    var entry = JsonSerializer.Deserialize<VmLogEntry>(line, AegisJson.Options);
                    if (entry is not null)
                    {
                        entries.Add(entry);
                    }
                }
                catch (JsonException)
                {
                    // Corrupt per-VM log lines should not stop the desktop app from opening.
                }
            }
        }

        return entries
            .OrderByDescending(entry => entry.Timestamp)
            .Take(count)
            .ToList();
    }
}
