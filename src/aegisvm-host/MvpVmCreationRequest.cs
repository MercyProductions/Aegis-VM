using AegisVM.Core;

namespace AegisVM.Host;

public sealed class MvpVmCreationRequest
{
    public string Name { get; set; } = string.Empty;
    public OsType OsType { get; set; } = OsType.Windows11;
    public string? IsoPath { get; set; }
    public int CpuCount { get; set; } = 2;
    public int MemoryMb { get; set; } = 4096;
    public long DiskSizeGb { get; set; } = 64;
    public NetworkMode NetworkMode { get; set; } = NetworkMode.Nat;
    public string BackendId { get; set; } = "mock";
    public string TemplateId { get; set; } = "windows-11";
    public PerformancePreset Preset { get; set; } = PerformancePreset.Balanced;
    public FirmwareMode FirmwareMode { get; set; } = FirmwareMode.Uefi;
}
