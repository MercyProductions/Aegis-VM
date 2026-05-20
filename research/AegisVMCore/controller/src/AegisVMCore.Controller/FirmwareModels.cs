namespace AegisVMCore.Controller;

public enum FirmwareBootMode
{
    Uefi,
    Bios
}

public enum FirmwareMemoryRegionKind
{
    Reserved,
    Ram,
    FirmwareRom,
    FirmwareVars,
    Acpi,
    Mmio,
    Apic,
    PciMmio,
    BootPayload
}

public sealed record FirmwareMemoryRegion(
    string Name,
    FirmwareMemoryRegionKind Kind,
    ulong GuestPhysicalBase,
    ulong Length,
    string Attributes,
    string Purpose);

public sealed record FirmwareDeviceRequirement(
    string Name,
    string Category,
    string RequiredFor,
    string Phase8Status,
    IReadOnlyList<string> Notes);

public sealed record FirmwareExperimentConfig(
    string SchemaVersion,
    FirmwareBootMode BootMode,
    string FirmwareCodePath,
    string? FirmwareVarsTemplatePath,
    string? FirmwareVarsWorkingPath,
    uint GuestMemoryMb,
    string MachineModel,
    IReadOnlyList<string> BootDevices,
    bool EnableSerialLog,
    bool EnableDebugIoPort,
    bool ReadOnlyFirmwareCode);

public sealed record FirmwareBootEvent(
    DateTimeOffset TimestampUtc,
    string Stage,
    string Severity,
    string Code,
    string Message,
    IReadOnlyDictionary<string, object?> Fields);

public sealed record FirmwareExperimentPlan(
    string Name,
    FirmwareBootMode BootMode,
    IReadOnlyList<FirmwareMemoryRegion> MemoryMap,
    IReadOnlyList<FirmwareDeviceRequirement> RequiredDevices,
    IReadOnlyList<string> BootRoadmap,
    IReadOnlyList<string> EarlyDiagnostics,
    FirmwareExperimentConfig DefaultConfig);

public sealed record FirmwareValidationResult(
    bool Success,
    IReadOnlyList<string> Errors,
    IReadOnlyList<string> Warnings);

