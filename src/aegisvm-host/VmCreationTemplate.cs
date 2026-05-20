using AegisVM.Core;

namespace AegisVM.Host;

public sealed class VmCreationTemplate
{
    public string Id { get; init; } = "custom";
    public string DisplayName { get; init; } = "Custom VM";
    public OsType OsType { get; init; } = OsType.Other;
    public PerformancePreset Preset { get; init; } = PerformancePreset.Balanced;
    public int RecommendedCpuCount { get; init; } = 2;
    public int RecommendedMemoryMb { get; init; } = 4096;
    public long RecommendedDiskSizeGb { get; init; } = 64;
    public NetworkMode RecommendedNetworkMode { get; init; } = NetworkMode.Nat;
    public FirmwareMode RecommendedFirmwareMode { get; init; } = FirmwareMode.Uefi;
    public string Description { get; init; } = string.Empty;
    public string IsoHint { get; init; } = "Choose a bootable installer ISO.";
}
