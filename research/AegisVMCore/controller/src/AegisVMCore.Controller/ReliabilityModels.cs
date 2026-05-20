namespace AegisVMCore.Controller;

public enum AegisReliabilityMetricKind
{
    VmExitRate,
    CpuOverhead,
    MemoryWorkingSet,
    DiskLatency,
    NetworkLatency,
    DisplayLatency,
    BootDuration,
    ShutdownDuration,
    CrashFrequency,
    LeakGrowth
}

public enum AegisVmExitCategory
{
    Cpuid,
    MsrRead,
    MsrWrite,
    IoPort,
    Mmio,
    EptViolation,
    Hlt,
    InterruptWindow,
    TripleFault,
    Unknown
}

public enum AegisLatencyChannel
{
    DiskRead,
    DiskWrite,
    NetworkTx,
    NetworkRx,
    DisplayPresent,
    InputInject,
    SnapshotRestore,
    VmStart,
    VmStop
}

public enum AegisWatchdogCondition
{
    NoHeartbeat,
    VcpuNoProgress,
    StorageQueueStalled,
    NetworkQueueStalled,
    DisplayNoPresent,
    ProcessExited,
    MemoryGrowthExceeded,
    DeadlockSuspected
}

public enum AegisWatchdogAction
{
    RecordWarning,
    CaptureDiagnostics,
    RequestGracefulStop,
    ForceStopAfterTimeout,
    BlockRestartUntilReviewed
}

public enum AegisStressTestKind
{
    RepeatedBootShutdown,
    SnapshotRestoreLoop,
    DiskIoPressure,
    NetworkLatencySweep,
    DisplayResizeLoop,
    GuestToolsHeartbeatLoss,
    CrashRecoveryLoop
}

public enum AegisReliabilityStatus
{
    Pass,
    Warning,
    Fail
}

public sealed record AegisProfilerPlan(
    string Id,
    TimeSpan SampleInterval,
    IReadOnlyList<AegisReliabilityMetricKind> Metrics,
    IReadOnlyList<string> Providers,
    IReadOnlyList<string> SamplingRules,
    IReadOnlyList<string> ExportFormats);

public sealed record AegisVmExitCounter(
    AegisVmExitCategory Category,
    ulong Count,
    double AverageHandlingTimeUs,
    double MaxHandlingTimeUs);

public sealed record AegisVmExitAnalytics(
    TimeSpan Window,
    ulong TotalExits,
    double ExitsPerSecond,
    IReadOnlyList<AegisVmExitCounter> Counters,
    IReadOnlyList<string> HotspotRules);

public sealed record AegisHostResourceSnapshot(
    DateTimeOffset TimestampUtc,
    double HostCpuPercent,
    double VmProcessCpuPercent,
    ulong WorkingSetBytes,
    ulong PrivateBytes,
    ulong CommittedGuestMemoryBytes,
    ulong DiskReadBytesPerSecond,
    ulong DiskWriteBytesPerSecond,
    ulong NetworkRxBytesPerSecond,
    ulong NetworkTxBytesPerSecond);

public sealed record AegisGuestResourceReport(
    DateTimeOffset TimestampUtc,
    bool GuestToolsAvailable,
    double? GuestCpuPercent,
    ulong? GuestMemoryUsedBytes,
    ulong? GuestDiskReadBytesPerSecond,
    ulong? GuestDiskWriteBytesPerSecond,
    string Source);

public sealed record AegisLatencySample(
    AegisLatencyChannel Channel,
    double P50Ms,
    double P95Ms,
    double P99Ms,
    double MaxMs,
    ulong SampleCount);

public sealed record AegisStressTestDefinition(
    string Id,
    AegisStressTestKind Kind,
    uint Iterations,
    TimeSpan TimeoutPerIteration,
    IReadOnlyList<string> SuccessCriteria,
    IReadOnlyList<string> StopConditions);

public sealed record AegisWatchdogRule(
    string Id,
    AegisWatchdogCondition Condition,
    TimeSpan Timeout,
    AegisWatchdogAction Action,
    string DiagnosticBundle,
    bool Enabled);

public sealed record AegisCrashRecoveryStep(
    string Id,
    string Description,
    bool Required,
    TimeSpan Timeout);

public sealed record AegisCrashReportFormat(
    string SchemaVersion,
    IReadOnlyList<string> RequiredFields,
    IReadOnlyList<string> Attachments,
    IReadOnlyList<AegisCrashRecoveryStep> RecoverySteps,
    IReadOnlyList<string> RedactionRules);

public sealed record AegisLeakDetectionRule(
    string Id,
    string Resource,
    ulong WarningThresholdBytes,
    ulong FailThresholdBytes,
    TimeSpan Window,
    string Diagnostic);

public sealed record AegisReliabilityFinding(
    string Id,
    AegisReliabilityStatus Status,
    string Detail);

public sealed record AegisReliabilityReport(
    string ReportId,
    DateTimeOffset StartedUtc,
    DateTimeOffset CompletedUtc,
    IReadOnlyList<AegisVmExitAnalytics> ExitWindows,
    IReadOnlyList<AegisHostResourceSnapshot> HostSnapshots,
    IReadOnlyList<AegisGuestResourceReport> GuestReports,
    IReadOnlyList<AegisLatencySample> Latencies,
    IReadOnlyList<AegisReliabilityFinding> Findings);

public sealed record AegisReliabilityPlan(
    string Name,
    string SchemaVersion,
    AegisProfilerPlan Profiler,
    AegisVmExitAnalytics VmExitAnalytics,
    IReadOnlyList<string> HostResourceMonitor,
    IReadOnlyList<string> GuestResourceReporting,
    IReadOnlyList<AegisLatencySample> LatencyTargets,
    IReadOnlyList<AegisStressTestDefinition> StressTests,
    AegisCrashReportFormat CrashReport,
    IReadOnlyList<AegisLeakDetectionRule> LeakDetection,
    IReadOnlyList<AegisWatchdogRule> Watchdogs,
    IReadOnlyList<string> AutomatedReportSections,
    IReadOnlyList<string> StabilityTestPlan,
    IReadOnlyList<string> CodingOrder,
    IReadOnlyList<string> TestingChecklist,
    IReadOnlyList<string> KnownLimitations);

public sealed record AegisReliabilityEvent(
    DateTimeOffset TimestampUtc,
    string Component,
    string EventName,
    string Severity,
    IReadOnlyDictionary<string, object?> Fields);

public sealed record AegisReliabilityTestResult(
    string Name,
    bool Passed,
    string Detail);

public sealed record AegisReliabilityConfigValidation(
    string Path,
    bool Success,
    IReadOnlyList<string> Errors);

public sealed record AegisReliabilitySmokeResult(
    string Name,
    AegisReliabilityPlan Plan,
    AegisReliabilityReport Report,
    IReadOnlyList<AegisWatchdogRule> TriggeredWatchdogs,
    IReadOnlyList<AegisReliabilityTestResult> Tests,
    IReadOnlyList<AegisReliabilityEvent> Events)
{
    public bool Passed => Tests.All(test => test.Passed) &&
                          Report.Findings.All(finding => finding.Status is AegisReliabilityStatus.Pass or AegisReliabilityStatus.Warning);
}
