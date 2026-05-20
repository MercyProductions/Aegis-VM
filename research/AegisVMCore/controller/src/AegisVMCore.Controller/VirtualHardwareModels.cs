namespace AegisVMCore.Controller;

public enum VirtualAddressSpace
{
    Pio,
    Mmio,
    PciConfig
}

public enum VirtualDeviceKind
{
    Motherboard,
    Serial,
    Timer,
    InterruptController,
    Acpi,
    PciHostBridge,
    Block,
    Virtio,
    Diagnostics
}

public enum VirtualDeviceStatus
{
    HarnessModel,
    Planned,
    ResearchOnly
}

public enum VirtualAccessKind
{
    Read,
    Write
}

public enum VirtualRouteResultKind
{
    Handled,
    Unhandled,
    Fault
}

public sealed record VirtualAddressRange(
    VirtualAddressSpace Space,
    ulong Base,
    ulong Length,
    string Name);

public sealed record VirtualInterruptLine(
    string Controller,
    uint Line,
    string Source,
    string DeliveryMode);

public sealed record VirtualDeviceDescriptor(
    string Id,
    string Name,
    VirtualDeviceKind Kind,
    VirtualDeviceStatus Status,
    IReadOnlyList<VirtualAddressRange> AddressRanges,
    IReadOnlyList<VirtualInterruptLine> Interrupts,
    IReadOnlyList<string> Capabilities,
    IReadOnlyList<string> LinuxDependencies,
    IReadOnlyList<string> TestCases);

public sealed record VirtualAcpiTablePlan(
    string Signature,
    string Purpose,
    string Producer,
    bool RequiredForLinuxBoot);

public sealed record VirtualPciFunctionPlan(
    string Bdf,
    ushort VendorId,
    ushort DeviceId,
    string ClassCode,
    string DeviceModel,
    IReadOnlyList<string> Bars);

public sealed record VirtualMotherboardPlan(
    string Name,
    string SchemaVersion,
    string MachineModel,
    IReadOnlyList<VirtualDeviceDescriptor> Devices,
    IReadOnlyList<VirtualAcpiTablePlan> AcpiTables,
    IReadOnlyList<VirtualPciFunctionPlan> PciFunctions,
    IReadOnlyList<string> InterruptRouting,
    IReadOnlyList<string> TimerPolicy,
    IReadOnlyList<string> BlockDevicePlan,
    IReadOnlyList<string> Diagnostics,
    IReadOnlyList<string> KnownLimitations);

public sealed record VirtualBusAccess(
    VirtualAddressSpace Space,
    ulong Address,
    byte Width,
    VirtualAccessKind AccessKind,
    ulong Value);

public sealed record VirtualBusRouteResult(
    VirtualRouteResultKind Result,
    string? DeviceId,
    string Handler,
    string Message);

public sealed record GuestFailureCapture(
    bool Detected,
    string? Code,
    string? MatchedText,
    string Severity);

public sealed record VirtualHardwareEvent(
    DateTimeOffset TimestampUtc,
    string DeviceId,
    string EventName,
    string Severity,
    IReadOnlyDictionary<string, object?> Fields);

public sealed record VirtualHardwareTestResult(
    string Name,
    bool Passed,
    string Detail);

public sealed record VirtualHardwareTestSuiteResult(
    string Name,
    IReadOnlyList<VirtualHardwareTestResult> Tests,
    IReadOnlyList<VirtualHardwareEvent> Events)
{
    public bool Passed => Tests.All(test => test.Passed);
}

