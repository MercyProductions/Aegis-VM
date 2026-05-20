namespace AegisVMCore.Controller;

public sealed record AegisHostCapabilityReport(
    string MachineName,
    string OperatingSystem,
    string ProcessArchitecture,
    bool IsWindows,
    bool IsElevated,
    string CpuVendor,
    bool? FirmwareVirtualizationEnabled,
    bool? SecondLevelAddressTranslation,
    bool? HypervisorPresent,
    bool? VbsEnabled,
    bool? HvciEnabled,
    string DriverStatus,
    IReadOnlyList<string> Warnings);

public sealed record AegisDriverVersion(
    uint AbiMajor,
    uint AbiMinor,
    uint DriverFlags,
    string BuildTag);

public sealed record AegisDriverHostCapabilities(
    uint CpuVendor,
    bool SupportsVmx,
    bool SupportsSvm,
    bool SupportsSlat,
    bool FirmwareVirtualizationEnabled,
    bool HypervisorPresent);

public sealed record AegisLabVmInfo(
    ulong VmHandle,
    uint GuestMemoryBytes,
    uint MaxGuestCodeBytes,
    ulong GuestPhysicalBase,
    ulong GuestCodeRip,
    int NativeStatus);

public sealed record AegisLabVcpuInfo(
    ulong VmHandle,
    ulong VcpuHandle,
    uint VcpuIndex,
    AegisLabRegisters Registers,
    int NativeStatus);

public sealed record AegisLabRegisters(
    ulong Rip,
    ulong Rsp,
    ulong Rflags,
    ulong Rax,
    ulong Rbx,
    ulong Rcx,
    ulong Rdx,
    ulong Rsi,
    ulong Rdi,
    ulong Rbp,
    ulong Cr0,
    ulong Cr3,
    ulong Cr4);

public sealed record AegisLabRunResult(
    ulong VmHandle,
    ulong VcpuHandle,
    uint ExitReason,
    uint ExitCount,
    ulong ExitQualification,
    ulong GuestPhysicalAddress,
    AegisLabRegisters Registers,
    int NativeStatus);

public sealed record TinyGuestProgram(
    string Name,
    ulong LoadRip,
    byte[] Bytes,
    IReadOnlyList<string> Instructions);

public sealed record AegisHarnessEvent(
    DateTimeOffset TimestampUtc,
    string RunId,
    string Component,
    string EventName,
    string Severity,
    IReadOnlyDictionary<string, object?> Fields);

public sealed record DriverCommandResult(
    bool Success,
    int ExitCode,
    string StandardOutput,
    string StandardError);

public sealed record DriverLoadUnloadOptions(
    string DriverPath,
    string ServiceName,
    int Repeat,
    bool ReplaceExistingService,
    bool ConfirmKernelCode,
    bool ConfirmDedicatedTestMachine);
