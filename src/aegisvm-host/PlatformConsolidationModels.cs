namespace AegisVM.Host;

public enum PlatformReadinessStatus
{
    Pass,
    Warning,
    Fail,
    Blocked
}

public enum PlatformAuditArea
{
    Architecture,
    BackendAbstraction,
    AegisVMCore,
    Storage,
    Networking,
    UI,
    Telemetry,
    Release,
    Support,
    Plugins
}

public enum ThreatCategory
{
    HostCompromise,
    GuestEscape,
    DataLoss,
    PrivacyLeak,
    SupplyChain,
    PluginAbuse,
    DriverFault,
    BackendTampering,
    Misconfiguration
}

public enum ThreatSeverity
{
    Low,
    Medium,
    High,
    Critical
}

public enum SecurityBoundary
{
    HostProcess,
    BackendProcess,
    GuestVm,
    VirtualDisk,
    Plugin,
    Driver,
    SupportBundle,
    UpdateChannel
}

public enum PluginPermissionKind
{
    ReadVmMetadata,
    ModifyVmProfiles,
    StartStopVm,
    ReadLogs,
    ExportSupportBundle,
    NetworkConfiguration,
    DiskManagement,
    ExperimentalBackend,
    NativeDriverAccess
}

public enum RoadmapHorizon
{
    ThreeMonths,
    SixMonths,
    TwelveMonths,
    Future
}

public sealed record ArchitectureAuditFinding(
    PlatformAuditArea Area,
    PlatformReadinessStatus Status,
    string Finding,
    string RequiredAction);

public sealed record ThreatModelItem(
    string Id,
    ThreatCategory Category,
    ThreatSeverity Severity,
    SecurityBoundary Boundary,
    string Scenario,
    IReadOnlyList<string> Mitigations,
    IReadOnlyList<string> Verification);

public sealed record DriverSafetyChecklistItem(
    string Id,
    PlatformReadinessStatus Status,
    string Requirement,
    string Evidence,
    string ReleaseGate);

public sealed record IsolationRule(
    string Id,
    SecurityBoundary Boundary,
    string Rule,
    IReadOnlyList<string> Enforcement,
    IReadOnlyList<string> Evidence);

public sealed record PluginPermissionRule(
    PluginPermissionKind Permission,
    bool DefaultAllowed,
    bool RequiresUserConsent,
    bool RequiresSignedPlugin,
    string Scope,
    IReadOnlyList<string> DenyWhen);

public sealed record BackendFallbackPolicyRule(
    string Id,
    BackendOperatingMode Mode,
    bool RequiresQemuFallback,
    IReadOnlyList<string> TriggerConditions,
    IReadOnlyList<string> RecoveryActions);

public sealed record ConfigMigrationPolicyRule(
    string Id,
    bool BackupBeforeRun,
    bool SupportsDryRun,
    bool RequiresSchemaVersion,
    IReadOnlyList<string> ValidationRules);

public sealed record FailureResponsePolicy(
    string Id,
    string FailureType,
    IReadOnlyList<string> ImmediateActions,
    IReadOnlyList<string> EvidenceToCapture,
    IReadOnlyList<string> UserVisibleOutcome);

public sealed record ReleaseQualityGateItem(
    string Id,
    PlatformReadinessStatus Status,
    string Gate,
    IReadOnlyList<string> RequiredEvidence,
    bool BlocksStableRelease);

public sealed record TestingMatrixEntry(
    string Id,
    string Layer,
    string Scenario,
    IReadOnlyList<string> RequiredModes,
    IReadOnlyList<string> Evidence);

public sealed record MaintenancePolicyItem(
    string Id,
    string Cadence,
    string Owner,
    IReadOnlyList<string> Actions);

public sealed record RoadmapItem(
    RoadmapHorizon Horizon,
    string Theme,
    IReadOnlyList<string> Goals,
    IReadOnlyList<string> ExitCriteria);

public sealed record PlatformConsolidationPlan(
    string Name,
    string SchemaVersion,
    IReadOnlyList<ArchitectureAuditFinding> ArchitectureAudit,
    IReadOnlyList<ThreatModelItem> ThreatModel,
    IReadOnlyList<DriverSafetyChecklistItem> DriverSafetyChecklist,
    IReadOnlyList<IsolationRule> IsolationModel,
    IReadOnlyList<PluginPermissionRule> PluginPermissionRules,
    IReadOnlyList<BackendFallbackPolicyRule> BackendFallbackPolicy,
    IReadOnlyList<ConfigMigrationPolicyRule> ConfigMigrationPolicy,
    IReadOnlyList<FailureResponsePolicy> CrashFailureResponsePolicy,
    IReadOnlyList<ReleaseQualityGateItem> ReleaseQualityGates,
    IReadOnlyList<TestingMatrixEntry> TestingMatrix,
    IReadOnlyList<MaintenancePolicyItem> MaintenancePlan,
    IReadOnlyList<RoadmapItem> Roadmap,
    IReadOnlyList<string> KnownRemainingRisks);

public sealed record PlatformConsolidationValidation(
    string Path,
    bool Success,
    IReadOnlyList<string> Errors);

public sealed record PlatformConsolidationReadinessReport(
    DateTimeOffset TimestampUtc,
    IReadOnlyList<ArchitectureAuditFinding> AuditFindings,
    IReadOnlyList<ReleaseQualityGateItem> BlockingReleaseGates,
    IReadOnlyList<ThreatModelItem> CriticalThreats,
    IReadOnlyList<string> Recommendations)
{
    public PlatformReadinessStatus OverallStatus
    {
        get
        {
            if (BlockingReleaseGates.Any(gate => gate.BlocksStableRelease && gate.Status is PlatformReadinessStatus.Fail or PlatformReadinessStatus.Blocked) ||
                CriticalThreats.Any(threat => threat.Severity == ThreatSeverity.Critical))
            {
                return PlatformReadinessStatus.Blocked;
            }

            if (AuditFindings.Any(finding => finding.Status == PlatformReadinessStatus.Fail) ||
                BlockingReleaseGates.Any(gate => gate.Status == PlatformReadinessStatus.Fail))
            {
                return PlatformReadinessStatus.Fail;
            }

            if (AuditFindings.Any(finding => finding.Status == PlatformReadinessStatus.Warning) ||
                BlockingReleaseGates.Any(gate => gate.Status == PlatformReadinessStatus.Warning))
            {
                return PlatformReadinessStatus.Warning;
            }

            return PlatformReadinessStatus.Pass;
        }
    }
}
