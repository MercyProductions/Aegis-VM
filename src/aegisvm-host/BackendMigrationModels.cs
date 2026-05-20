using AegisVM.Backends;
using AegisVM.Core;

namespace AegisVM.Host;

public enum BackendOperatingMode
{
    QemuOnly,
    Hybrid,
    NativeExperimental,
    FallbackRecovery
}

public enum BackendSubsystem
{
    Lifecycle,
    CpuVirtualization,
    GuestMemory,
    DeviceModel,
    Storage,
    Networking,
    Display,
    Snapshots,
    Telemetry
}

public enum BackendSubsystemProvider
{
    Qemu,
    AegisNativeHost,
    AegisVMCore,
    Mock,
    Disabled
}

public enum SubsystemReplacementStage
{
    ContractOnly,
    ShadowMode,
    NativeCanary,
    HybridActive,
    NativePrimary,
    RolledBack
}

public enum BackendCompatibilityStatus
{
    Pass,
    Warning,
    Fail,
    Unknown
}

public enum RegressionRuleSeverity
{
    Info,
    Warning,
    Blocker
}

public sealed record HybridBackendRoute(
    BackendSubsystem Subsystem,
    BackendSubsystemProvider PrimaryProvider,
    BackendSubsystemProvider FallbackProvider,
    SubsystemReplacementStage Stage,
    bool FallbackRequired,
    IReadOnlyList<string> SafetyGates);

public sealed record SubsystemReplacementPlan(
    BackendSubsystem Subsystem,
    int Order,
    string Goal,
    SubsystemReplacementStage CurrentStage,
    IReadOnlyList<string> NativeDeliverables,
    IReadOnlyList<string> CompatibilityChecks,
    IReadOnlyList<string> RollbackTriggers);

public sealed record NativeVmLifecycleControllerPlan(
    IReadOnlyList<string> Responsibilities,
    IReadOnlyList<string> StateTransitions,
    IReadOnlyList<string> SafetyRules);

public sealed record NativeDeviceManagerPlan(
    IReadOnlyList<string> DeviceRegistry,
    IReadOnlyList<string> DispatchRules,
    IReadOnlyList<string> QemuCompatibilityTargets);

public sealed record NativeMemoryManagerPlan(
    IReadOnlyList<string> MemoryRegions,
    IReadOnlyList<string> MappingRules,
    IReadOnlyList<string> GuardRails);

public sealed record NativeStoragePipelinePlan(
    IReadOnlyList<string> Layers,
    IReadOnlyList<string> ConsistencyRules,
    IReadOnlyList<string> FallbackRules);

public sealed record NativeNetworkingPipelinePlan(
    IReadOnlyList<string> Modes,
    IReadOnlyList<string> PacketFlow,
    IReadOnlyList<string> Diagnostics);

public sealed record BackendComparisonMetric(
    string Id,
    BackendSubsystem Subsystem,
    string Measurement,
    double WarningThreshold,
    double BlockerThreshold,
    string Unit);

public sealed record BackendComparisonSuite(
    string Id,
    IReadOnlyList<string> TestProfiles,
    IReadOnlyList<BackendComparisonMetric> Metrics,
    IReadOnlyList<string> ReportSections);

public sealed record RegressionDetectionRule(
    string Id,
    BackendSubsystem Subsystem,
    RegressionRuleSeverity Severity,
    string Condition,
    string Action);

public sealed record BackendCompatibilityChecklistItem(
    string Id,
    BackendSubsystem Subsystem,
    BackendCompatibilityStatus Status,
    string Requirement,
    string Evidence);

public sealed record BackendMigrationPlan(
    string Name,
    string SchemaVersion,
    BackendOperatingMode DefaultMode,
    IReadOnlyList<HybridBackendRoute> Routes,
    IReadOnlyList<SubsystemReplacementPlan> ReplacementOrder,
    NativeVmLifecycleControllerPlan LifecycleController,
    NativeDeviceManagerPlan DeviceManager,
    NativeMemoryManagerPlan MemoryManager,
    NativeStoragePipelinePlan StoragePipeline,
    NativeNetworkingPipelinePlan NetworkingPipeline,
    BackendComparisonSuite ComparisonSuite,
    IReadOnlyList<RegressionDetectionRule> RegressionRules,
    IReadOnlyList<BackendCompatibilityChecklistItem> CompatibilityChecklist,
    IReadOnlyList<string> CodingOrder,
    IReadOnlyList<string> KnownBlockers);

public sealed record BackendMigrationValidation(
    string Path,
    bool Success,
    IReadOnlyList<string> Errors);

public sealed record BackendMigrationReadinessCheck(
    string Name,
    BackendCompatibilityStatus Status,
    string Detail);

public sealed record BackendMigrationReadinessReport(
    DateTimeOffset TimestampUtc,
    BackendOperatingMode Mode,
    IReadOnlyList<BackendMigrationReadinessCheck> Checks)
{
    public BackendCompatibilityStatus OverallStatus
    {
        get
        {
            if (Checks.Any(check => check.Status == BackendCompatibilityStatus.Fail))
            {
                return BackendCompatibilityStatus.Fail;
            }

            if (Checks.Any(check => check.Status == BackendCompatibilityStatus.Warning))
            {
                return BackendCompatibilityStatus.Warning;
            }

            return Checks.Count == 0 ? BackendCompatibilityStatus.Unknown : BackendCompatibilityStatus.Pass;
        }
    }
}
