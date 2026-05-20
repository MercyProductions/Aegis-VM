using System.Text.Json;
using AegisVM.Backends;
using AegisVM.Core;
using AegisVM.Core.Serialization;

namespace AegisVM.Host;

public sealed class MonitoringHistoryStore
{
    private readonly AegisPaths _paths;
    private readonly object _gate = new();

    public MonitoringHistoryStore(AegisPaths paths)
    {
        _paths = paths;
    }

    public void AppendMetric(VmMetricsHistoryRecord record)
    {
        _paths.EnsureVmDirectories(record.VmId);
        AppendJsonLine(GetGlobalMetricPath(), record);
        AppendJsonLine(GetVmMetricPath(record.VmId), record);
    }

    public void AppendEvent(VmEvent evt)
    {
        _paths.EnsureCreated();
        AppendJsonLine(GetGlobalEventPath(), evt);
        if (evt.VmId is { } vmId)
        {
            _paths.EnsureVmDirectories(vmId);
            AppendJsonLine(GetVmEventPath(vmId), evt);
        }
    }

    public void AppendDiagnostics(VmDiagnosticsHistoryEntry entry)
    {
        _paths.EnsureVmDirectories(entry.VmId);
        AppendJsonLine(GetGlobalDiagnosticsPath(), entry);
        AppendJsonLine(GetVmDiagnosticsPath(entry.VmId), entry);
    }

    public void AppendCrash(VmCrashHistoryEntry entry)
    {
        _paths.EnsureVmDirectories(entry.VmId);
        AppendJsonLine(GetGlobalCrashPath(), entry);
        AppendJsonLine(GetVmCrashPath(entry.VmId), entry);
    }

    public IReadOnlyList<VmMetricsHistoryRecord> ReadRecentMetrics(Guid? vmId = null, int count = 500)
    {
        var files = vmId.HasValue
            ? ExistingFiles(GetVmMetricPath(vmId.Value))
            : Directory.GetFiles(EnsureMetricsDirectory(), "metrics-*.jsonl")
                .OrderByDescending(File.GetLastWriteTimeUtc)
                .Take(7);

        return ReadJsonLines<VmMetricsHistoryRecord>(files, count)
            .Where(record => vmId is null || record.VmId == vmId.Value)
            .OrderByDescending(record => record.Timestamp)
            .Take(count)
            .ToList();
    }

    public IReadOnlyList<VmEvent> ReadRecentEvents(Guid? vmId = null, int count = 300)
    {
        var files = vmId.HasValue
            ? ExistingFiles(GetVmEventPath(vmId.Value))
            : Directory.GetFiles(EnsureEventsDirectory(), "events-*.jsonl")
                .OrderByDescending(File.GetLastWriteTimeUtc)
                .Take(7);

        return ReadJsonLines<VmEvent>(files, count)
            .Where(evt => vmId is null || evt.VmId == vmId.Value)
            .OrderByDescending(evt => evt.Timestamp)
            .Take(count)
            .ToList();
    }

    public IReadOnlyList<VmDiagnosticsHistoryEntry> ReadDiagnosticsHistory(Guid? vmId = null, int count = 100)
    {
        var files = vmId.HasValue
            ? ExistingFiles(GetVmDiagnosticsPath(vmId.Value))
            : Directory.GetFiles(EnsureDiagnosticsHistoryDirectory(), "diagnostics-*.jsonl")
                .OrderByDescending(File.GetLastWriteTimeUtc)
                .Take(7);

        return ReadJsonLines<VmDiagnosticsHistoryEntry>(files, count)
            .Where(entry => vmId is null || entry.VmId == vmId.Value)
            .OrderByDescending(entry => entry.Timestamp)
            .Take(count)
            .ToList();
    }

    public IReadOnlyList<VmCrashHistoryEntry> ReadCrashHistory(Guid? vmId = null, int count = 100)
    {
        var files = vmId.HasValue
            ? ExistingFiles(GetVmCrashPath(vmId.Value))
            : Directory.GetFiles(EnsureCrashHistoryDirectory(), "crashes-*.jsonl")
                .OrderByDescending(File.GetLastWriteTimeUtc)
                .Take(7);

        return ReadJsonLines<VmCrashHistoryEntry>(files, count)
            .Where(entry => vmId is null || entry.VmId == vmId.Value)
            .OrderByDescending(entry => entry.Timestamp)
            .Take(count)
            .ToList();
    }

    private void AppendJsonLine<T>(string path, T value)
    {
        var line = JsonSerializer.Serialize(value, AegisJson.Options).Replace(Environment.NewLine, string.Empty) + Environment.NewLine;
        lock (_gate)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.AppendAllText(path, line);
        }
    }

    private static IReadOnlyList<T> ReadJsonLines<T>(IEnumerable<string> files, int count)
    {
        var items = new List<T>();
        foreach (var file in files.Where(File.Exists))
        {
            foreach (var line in File.ReadLines(file).Reverse().Take(count))
            {
                try
                {
                    var item = JsonSerializer.Deserialize<T>(line, AegisJson.Options);
                    if (item is not null)
                    {
                        items.Add(item);
                    }
                }
                catch (JsonException)
                {
                    // Corrupt history lines are ignored so monitoring never blocks app startup.
                }
            }
        }

        return items;
    }

    private static IEnumerable<string> ExistingFiles(string path)
    {
        if (File.Exists(path))
        {
            yield return path;
        }
    }

    private string EnsureMetricsDirectory()
    {
        var path = Path.Combine(_paths.DiagnosticsDirectory, "metrics");
        Directory.CreateDirectory(path);
        return path;
    }

    private string EnsureEventsDirectory()
    {
        var path = Path.Combine(_paths.DiagnosticsDirectory, "events");
        Directory.CreateDirectory(path);
        return path;
    }

    private string EnsureDiagnosticsHistoryDirectory()
    {
        var path = Path.Combine(_paths.DiagnosticsDirectory, "history");
        Directory.CreateDirectory(path);
        return path;
    }

    private string EnsureCrashHistoryDirectory()
    {
        var path = Path.Combine(_paths.DiagnosticsDirectory, "crashes");
        Directory.CreateDirectory(path);
        return path;
    }

    private string GetGlobalMetricPath() => Path.Combine(EnsureMetricsDirectory(), $"metrics-{DateTimeOffset.UtcNow:yyyyMMdd}.jsonl");
    private string GetGlobalEventPath() => Path.Combine(EnsureEventsDirectory(), $"events-{DateTimeOffset.UtcNow:yyyyMMdd}.jsonl");
    private string GetGlobalDiagnosticsPath() => Path.Combine(EnsureDiagnosticsHistoryDirectory(), $"diagnostics-{DateTimeOffset.UtcNow:yyyyMMdd}.jsonl");
    private string GetGlobalCrashPath() => Path.Combine(EnsureCrashHistoryDirectory(), $"crashes-{DateTimeOffset.UtcNow:yyyyMMdd}.jsonl");
    private string GetVmMetricPath(Guid vmId) => Path.Combine(_paths.GetVmLogDirectory(vmId), "metrics.jsonl");
    private string GetVmEventPath(Guid vmId) => Path.Combine(_paths.GetVmLogDirectory(vmId), "events.jsonl");
    private string GetVmDiagnosticsPath(Guid vmId) => Path.Combine(_paths.GetVmLogDirectory(vmId), "diagnostics-history.jsonl");
    private string GetVmCrashPath(Guid vmId) => Path.Combine(_paths.GetVmLogDirectory(vmId), "crash-history.jsonl");
}

public sealed class VmMetricsHistoryRecord
{
    public Guid VmId { get; set; }
    public string VmName { get; set; } = string.Empty;
    public string BackendId { get; set; } = string.Empty;
    public VmPowerState State { get; set; } = VmPowerState.Stopped;
    public DateTimeOffset Timestamp { get; set; } = DateTimeOffset.UtcNow;
    public double CpuUsagePercent { get; set; }
    public double MemoryUsagePercent { get; set; }
    public long MemoryUsedMb { get; set; }
    public int AssignedMemoryMb { get; set; }
    public int CpuCount { get; set; }
    public double DiskReadMbps { get; set; }
    public double DiskWriteMbps { get; set; }
    public double NetworkRxMbps { get; set; }
    public double NetworkTxMbps { get; set; }
    public string BootProgress { get; set; } = string.Empty;
    public string LastError { get; set; } = string.Empty;
}

public sealed class VmDiagnosticsHistoryEntry
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid VmId { get; set; }
    public string BackendId { get; set; } = string.Empty;
    public VmPowerState ObservedState { get; set; } = VmPowerState.Stopped;
    public DateTimeOffset Timestamp { get; set; } = DateTimeOffset.UtcNow;
    public BackendDiagnosticSeverity Severity { get; set; } = BackendDiagnosticSeverity.Info;
    public int ErrorCount { get; set; }
    public int WarningCount { get; set; }
    public int InfoCount { get; set; }
    public int? ProcessId { get; set; }
    public bool HasRunningProcess { get; set; }
    public bool BootTimeoutDetected { get; set; }
    public string Summary { get; set; } = string.Empty;
}

public sealed class VmCrashHistoryEntry
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid VmId { get; set; }
    public string BackendId { get; set; } = string.Empty;
    public DateTimeOffset Timestamp { get; set; } = DateTimeOffset.UtcNow;
    public BackendCrashKind Kind { get; set; } = BackendCrashKind.None;
    public string Message { get; set; } = string.Empty;
    public int? ExitCode { get; set; }
    public string LogTail { get; set; } = string.Empty;
}

public sealed class VmMetricsSummary
{
    public Guid VmId { get; set; }
    public string VmName { get; set; } = string.Empty;
    public string BackendId { get; set; } = string.Empty;
    public VmPowerState CurrentState { get; set; } = VmPowerState.Stopped;
    public TimeSpan TotalUptime { get; set; }
    public TimeSpan CurrentSessionUptime { get; set; }
    public TimeSpan LastBootDuration { get; set; }
    public int CrashCount { get; set; }
    public DateTimeOffset? LastCrashAt { get; set; }
    public int SampleCount { get; set; }
    public double AverageCpuPercent { get; set; }
    public double PeakCpuPercent { get; set; }
    public double AverageMemoryPercent { get; set; }
    public double PeakMemoryPercent { get; set; }
    public double PeakDiskWriteMbps { get; set; }
    public double PeakNetworkMbps { get; set; }
    public DateTimeOffset? LastMetricAt { get; set; }
}

public sealed class VmMetricsReport
{
    public string SchemaVersion { get; set; } = "1.0";
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public string AppVersion { get; set; } = string.Empty;
    public string Scope { get; set; } = "all";
    public List<VmMetricsSummary> Summaries { get; set; } = [];
    public List<VmMetricsHistoryRecord> Samples { get; set; } = [];
    public List<VmDiagnosticsHistoryEntry> DiagnosticsHistory { get; set; } = [];
    public List<VmCrashHistoryEntry> CrashHistory { get; set; } = [];
    public List<VmEvent> Events { get; set; } = [];
}
