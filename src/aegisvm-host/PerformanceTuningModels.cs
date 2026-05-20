using AegisVM.Core;

namespace AegisVM.Host;

public sealed class PerformanceProfileDefinition
{
    public PerformancePreset Preset { get; set; } = PerformancePreset.Balanced;
    public string DisplayName { get; set; } = "Balanced";
    public string Summary { get; set; } = string.Empty;
    public int RecommendedCpuCount { get; set; } = 2;
    public int RecommendedMemoryMb { get; set; } = 4096;
    public DiskCacheMode DiskCacheMode { get; set; } = DiskCacheMode.Writeback;
    public AccelerationMode AccelerationMode { get; set; } = AccelerationMode.Auto;
    public bool AllowTcgFallback { get; set; } = true;
    public List<string> Changes { get; set; } = [];

    public override string ToString() => DisplayName;
}

public sealed class HostResourceSnapshot
{
    public int LogicalProcessorCount { get; set; } = Environment.ProcessorCount;
    public long TotalMemoryMb { get; set; }
    public long AvailableMemoryMb { get; set; }
    public long RecommendedMaxMemoryMb { get; set; }
    public int RecommendedMaxCpuCount { get; set; }
}

public sealed class PerformanceTuningReport
{
    public Guid VmId { get; set; }
    public string VmName { get; set; } = string.Empty;
    public PerformancePreset Preset { get; set; } = PerformancePreset.Balanced;
    public int CpuCount { get; set; }
    public int MemoryMb { get; set; }
    public DiskCacheMode DiskCacheMode { get; set; } = DiskCacheMode.Writeback;
    public AccelerationMode AccelerationMode { get; set; } = AccelerationMode.Auto;
    public bool AllowTcgFallback { get; set; } = true;
    public HostResourceSnapshot Host { get; set; } = new();
    public List<PerformanceTuningItem> Items { get; set; } = [];

    public DiagnosticStatus OverallStatus
    {
        get
        {
            if (Items.Any(item => item.Status == DiagnosticStatus.Fail))
            {
                return DiagnosticStatus.Fail;
            }

            if (Items.Any(item => item.Status == DiagnosticStatus.Warning))
            {
                return DiagnosticStatus.Warning;
            }

            return Items.Count == 0 ? DiagnosticStatus.Unknown : DiagnosticStatus.Pass;
        }
    }
}

public sealed class PerformanceTuningItem
{
    public DiagnosticStatus Status { get; set; } = DiagnosticStatus.Unknown;
    public string Code { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string Recovery { get; set; } = string.Empty;
}
