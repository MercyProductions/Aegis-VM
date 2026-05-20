namespace AegisVMCore.Controller;

public sealed record LinuxBootConfig(
    string SchemaVersion,
    string BootProtocol,
    string KernelPath,
    string? InitramfsPath,
    string KernelCommandLine,
    uint GuestMemoryMb,
    ulong BootParamsAddress,
    ulong RealModeSetupAddress,
    ulong KernelLoadAddress,
    ulong CommandLineAddress,
    ulong? InitramfsLoadAddress,
    LinuxSerialConfig Serial,
    LinuxTimerConfig Timer,
    bool EnablePanicCapture,
    bool StopOnTripleFault);

public sealed record LinuxSerialConfig(
    bool Enabled,
    ushort IoBase,
    byte Irq,
    uint Baud);

public sealed record LinuxTimerConfig(
    string Mode,
    bool PitEnabled,
    bool LocalApicTimerEnabled);

public sealed record LinuxMemoryRegion(
    string Name,
    ulong GuestPhysicalBase,
    ulong Length,
    string Attributes,
    string Purpose);

public sealed record BzImageInspectionResult(
    string Path,
    bool Exists,
    long FileSize,
    bool HasBootFlag,
    bool HasHdrSMagic,
    byte SetupSectors,
    ushort ProtocolVersion,
    bool IsBzImage,
    byte LoadFlags,
    uint Code32Start,
    uint InitrdAddressMax,
    uint KernelAlignment,
    bool Relocatable,
    uint CommandLineSize,
    uint PayloadOffset,
    uint PayloadLength,
    ulong PreferredAddress,
    uint InitSize,
    IReadOnlyList<string> Warnings);

public sealed record LinuxBootPlan(
    string Name,
    LinuxBootConfig Config,
    BzImageInspectionResult? KernelInspection,
    IReadOnlyList<LinuxMemoryRegion> MemoryMap,
    IReadOnlyList<string> LoaderSteps,
    IReadOnlyList<string> RequiredVirtualHardware,
    IReadOnlyList<string> Diagnostics);

public sealed record LinuxBootValidationResult(
    bool Success,
    IReadOnlyList<string> Errors,
    IReadOnlyList<string> Warnings);

public sealed record LinuxBootEvent(
    DateTimeOffset TimestampUtc,
    string Stage,
    string Severity,
    string Code,
    string Message,
    IReadOnlyDictionary<string, object?> Fields);

