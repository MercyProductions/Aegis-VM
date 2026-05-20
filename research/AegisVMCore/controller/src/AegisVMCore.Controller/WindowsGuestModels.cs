namespace AegisVMCore.Controller;

public enum AegisWindowsGuestTarget
{
    WindowsPe,
    Windows10,
    Windows11,
    WindowsServer
}

public enum AegisWindowsFirmwareMode
{
    UefiOnly
}

public enum AegisWindowsSecureBootMode
{
    DisabledForEarlyResearch,
    MicrosoftUefiCaResearch,
    RequiredLater
}

public enum AegisWindowsInterruptMode
{
    XApicFirst,
    X2ApicResearch,
    HypervSynicResearch
}

public enum AegisWindowsTimerSource
{
    AcpiPmTimer,
    Hpet,
    LocalApicTimer,
    TscDeadlineResearch,
    HypervSyntheticTimerResearch
}

public enum AegisWindowsStorageControllerModel
{
    AhciSataFallback,
    NvmeResearch,
    VirtioScsiWithDriverIso,
    VirtioBlkWithDriverIso
}

public enum AegisWindowsNetworkAdapterModel
{
    E1000Fallback,
    VirtioNetWithDriverIso,
    HypervSyntheticNetResearch
}

public enum AegisWindowsDisplayAdapterModel
{
    UefiGopFramebuffer,
    BasicVgaFallback,
    VirtioGpuResearch,
    DxBackedSyntheticResearch
}

public enum AegisWindowsBootStage
{
    FirmwareEntry,
    BootManager,
    Winload,
    KernelInit,
    PnpEnumeration,
    SessionInit,
    LoginUi
}

public enum AegisWindowsFailureKind
{
    MissingBootDevice,
    AcpiValidationFailure,
    InterruptTimerHang,
    DriverMissing,
    DisplayBlank,
    BugCheck,
    BootLoop,
    Unknown
}

public enum AegisWindowsCompatibilityStatus
{
    Pass,
    Warning,
    Fail,
    Unknown
}

public sealed record AegisWindowsCompatibilityChecklistItem(
    string Id,
    string Category,
    AegisWindowsCompatibilityStatus Status,
    string Requirement,
    string Diagnostic);

public sealed record AegisWindowsUefiBootConfig(
    AegisWindowsFirmwareMode FirmwareMode,
    string FirmwareCodePath,
    string FirmwareVarsPath,
    AegisWindowsSecureBootMode SecureBootMode,
    bool RequiresTpmForWindows11Research,
    string BootManagerPath,
    IReadOnlyList<string> RequiredUefiServices,
    IReadOnlyList<string> RequiredUefiProtocols,
    IReadOnlyList<string> EarlyDiagnostics);

public sealed record AegisWindowsAcpiTableRequirement(
    string Signature,
    bool RequiredForInitialBoot,
    IReadOnlyList<string> ValidationRules,
    string FailureImpact);

public sealed record AegisWindowsAcpiValidationPlan(
    IReadOnlyList<AegisWindowsAcpiTableRequirement> Tables,
    IReadOnlyList<string> NamespaceRules,
    IReadOnlyList<string> ChecksumRules,
    IReadOnlyList<string> PciOscRules);

public sealed record AegisWindowsInterruptTimerCompatibilityPlan(
    AegisWindowsInterruptMode InitialInterruptMode,
    IReadOnlyList<AegisWindowsInterruptMode> ResearchModes,
    IReadOnlyList<AegisWindowsTimerSource> TimerSources,
    IReadOnlyList<string> CompatibilityRules,
    IReadOnlyList<string> Diagnostics);

public sealed record AegisWindowsHypervEnlightenmentPlan(
    bool AdvertiseHvVendorInitially,
    IReadOnlyList<string> CandidateFeatures,
    IReadOnlyList<string> GatingRules,
    IReadOnlyList<string> Diagnostics);

public sealed record AegisWindowsStorageCompatibilityPlan(
    AegisWindowsStorageControllerModel InitialModel,
    bool BootableWithoutExtraDriver,
    string DriverRequirement,
    string DriverIsoPolicy,
    IReadOnlyList<string> CompatibilityRules,
    IReadOnlyList<string> FailureSignals);

public sealed record AegisWindowsNetworkCompatibilityPlan(
    AegisWindowsNetworkAdapterModel InitialModel,
    bool NetworkOptionalForFirstBoot,
    string DriverRequirement,
    IReadOnlyList<string> CompatibilityRules,
    IReadOnlyList<string> FailureSignals);

public sealed record AegisWindowsDisplayFallbackPlan(
    AegisWindowsDisplayAdapterModel InitialModel,
    string ResolutionPolicy,
    IReadOnlyList<string> CompatibilityRules,
    IReadOnlyList<string> FailureSignals);

public sealed record AegisWindowsBootLoggingStrategy(
    IReadOnlyList<string> FirmwareLogs,
    IReadOnlyList<string> BootManagerLogs,
    IReadOnlyList<string> KernelDebugOptions,
    IReadOnlyList<string> GuestArtifacts,
    IReadOnlyList<string> HostCorrelationFields);

public sealed record AegisWindowsBugCheckCapturePlan(
    IReadOnlyList<string> DetectionSignals,
    IReadOnlyList<string> CapturedFields,
    IReadOnlyList<string> DumpStrategy,
    IReadOnlyList<string> SafetyRules);

public sealed record AegisWindowsGuestCompatibilityPlan(
    string Name,
    string SchemaVersion,
    IReadOnlyList<AegisWindowsGuestTarget> TargetOrder,
    IReadOnlyList<AegisWindowsCompatibilityChecklistItem> Checklist,
    AegisWindowsUefiBootConfig Uefi,
    AegisWindowsAcpiValidationPlan Acpi,
    AegisWindowsInterruptTimerCompatibilityPlan InterruptsAndTimers,
    AegisWindowsHypervEnlightenmentPlan HypervEnlightenments,
    AegisWindowsStorageCompatibilityPlan Storage,
    AegisWindowsNetworkCompatibilityPlan Network,
    AegisWindowsDisplayFallbackPlan Display,
    AegisWindowsBootLoggingStrategy BootLogging,
    AegisWindowsBugCheckCapturePlan BugCheckCapture,
    IReadOnlyList<string> RequiredVirtualHardware,
    IReadOnlyList<string> CodingOrder,
    IReadOnlyList<string> TestingChecklist,
    IReadOnlyList<string> KnownBlockers);

public sealed record AegisWindowsGuestEvent(
    DateTimeOffset TimestampUtc,
    string Component,
    string EventName,
    string Severity,
    IReadOnlyDictionary<string, object?> Fields);

public sealed record AegisWindowsGuestTestResult(
    string Name,
    bool Passed,
    string Detail);

public sealed record AegisWindowsGuestConfigValidation(
    string Path,
    bool Success,
    IReadOnlyList<string> Errors);

public sealed record AegisWindowsGuestSmokeResult(
    string Name,
    AegisWindowsGuestCompatibilityPlan Plan,
    IReadOnlyList<AegisWindowsGuestTestResult> Tests,
    IReadOnlyList<AegisWindowsGuestEvent> Events)
{
    public bool Passed => Tests.All(test => test.Passed);
}
