namespace AegisVMCore.Controller;

public enum AegisDiskFormat
{
    Raw,
    Qcow2,
    AegisSparseV0
}

public enum AegisDiskAccessMode
{
    ReadOnly,
    ReadWrite
}

public enum AegisDiskCachePolicy
{
    WriteThrough,
    WriteBack,
    UnsafeTestingOnly
}

public enum AegisBlockOperationKind
{
    Read,
    Write,
    Flush,
    Barrier
}

public enum AegisBlockOperationStatus
{
    Queued,
    Completed,
    Failed
}

public enum AegisSnapshotMode
{
    MetadataOnly,
    FullCopy,
    FutureCopyOnWrite
}

public enum AegisSnapshotRestoreStage
{
    ValidateVmStopped,
    ValidateSnapshotMetadata,
    FlushAndCloseDisk,
    CreateSafetyBackup,
    RestoreDiskState,
    ValidateRestoredIntegrity,
    ReattachDisk
}

public sealed record AegisDiskDefinition(
    string Id,
    string Path,
    AegisDiskFormat Format,
    ulong VirtualSizeBytes,
    uint LogicalBlockSize,
    AegisDiskAccessMode AccessMode,
    AegisDiskCachePolicy CachePolicy,
    bool SupportsSnapshots,
    bool RequiresExclusiveWrite);

public sealed record AegisDiskIntegrity(
    string DiskId,
    bool Exists,
    long ActualSizeBytes,
    ulong VirtualSizeBytes,
    uint LogicalBlockSize,
    string Sha256,
    IReadOnlyList<string> Warnings);

public sealed record AegisBlockRequest(
    string RequestId,
    AegisBlockOperationKind Operation,
    ulong Lba,
    uint BlockCount,
    int PayloadBytes);

public sealed record AegisBlockResult(
    string RequestId,
    AegisBlockOperationKind Operation,
    AegisBlockOperationStatus Status,
    int BytesTransferred,
    string Message);

public sealed record AegisStorageControllerPlan(
    string Id,
    string Model,
    string QueueModel,
    uint QueueDepth,
    IReadOnlyList<string> SupportedOperations,
    IReadOnlyList<string> FailureRules);

public sealed record AegisSnapshotMetadata(
    string SnapshotId,
    string VmId,
    string DiskId,
    string Name,
    string Notes,
    DateTimeOffset CreatedUtc,
    AegisSnapshotMode Mode,
    string? ParentSnapshotId,
    string DiskPath,
    ulong VirtualSizeBytes,
    long ActualSizeBytes,
    string DiskSha256,
    IReadOnlyDictionary<string, string> Tags);

public sealed record AegisSnapshotRestorePlan(
    string SnapshotId,
    string VmId,
    string DiskId,
    IReadOnlyList<AegisSnapshotRestoreStage> Stages,
    IReadOnlyList<string> SafetyChecks,
    IReadOnlyList<string> RollbackRules);

public sealed record AegisStoragePlan(
    string Name,
    string SchemaVersion,
    AegisDiskFormat InitialFormatDecision,
    IReadOnlyList<string> FormatDecisionNotes,
    IReadOnlyList<AegisDiskDefinition> DiskDefinitions,
    AegisStorageControllerPlan Controller,
    IReadOnlyList<string> ReadWriteQueueRules,
    IReadOnlyList<string> SnapshotDesign,
    IReadOnlyList<string> SuspendResumeResearch,
    IReadOnlyList<string> Diagnostics,
    IReadOnlyList<string> KnownLimitations);

public sealed record AegisStorageEvent(
    DateTimeOffset TimestampUtc,
    string Component,
    string EventName,
    string Severity,
    IReadOnlyDictionary<string, object?> Fields);

public sealed record AegisStorageTestResult(
    string Name,
    bool Passed,
    string Detail);

public sealed record AegisStorageSmokeResult(
    string Name,
    AegisDiskDefinition Disk,
    AegisDiskIntegrity Integrity,
    AegisSnapshotMetadata Snapshot,
    AegisSnapshotRestorePlan RestorePlan,
    IReadOnlyList<AegisBlockResult> Operations,
    IReadOnlyList<AegisStorageTestResult> Tests,
    IReadOnlyList<AegisStorageEvent> Events)
{
    public bool Passed => Tests.All(test => test.Passed) && Operations.All(operation => operation.Status == AegisBlockOperationStatus.Completed);
}

