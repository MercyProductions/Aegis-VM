using AegisVM.Core;

namespace AegisVM.Backends;

public interface IBackendAdapter
{
    string Id { get; }
    string DisplayName { get; }

    event EventHandler<VmEvent>? EventEmitted;
    event EventHandler<VmLogEntry>? LogEmitted;

    Task<BackendHealth> ValidateEnvironment(CancellationToken cancellationToken = default);
    Task<BackendLaunchPlan> BuildLaunchPlan(VmProfile profile, CancellationToken cancellationToken = default);
    Task<BackendResult<BackendRuntimeInfo>> Start(VmProfile profile, CancellationToken cancellationToken = default);
    Task<BackendResult> Stop(Guid vmId, CancellationToken cancellationToken = default);
    Task<BackendResult> Restart(VmProfile profile, CancellationToken cancellationToken = default);
    Task<BackendResult> Pause(Guid vmId, CancellationToken cancellationToken = default);
    Task<BackendResult> Resume(Guid vmId, CancellationToken cancellationToken = default);
    Task<BackendResult> AttachISO(Guid vmId, string? isoPath, CancellationToken cancellationToken = default);
    Task<BackendResult> AttachDisk(Guid vmId, VirtualDiskDefinition disk, CancellationToken cancellationToken = default);
    Task<BackendResult<VirtualDiskDefinition>> CreateDisk(VmProfile profile, VirtualDiskDefinition disk, CancellationToken cancellationToken = default);
    Task<BackendResult<VirtualDiskDefinition>> ResizeDisk(VmProfile profile, VirtualDiskDefinition disk, long newCapacityGb, CancellationToken cancellationToken = default);
    Task<BackendResult<VirtualDiskDefinition>> CloneDisk(VmProfile profile, VirtualDiskDefinition disk, string targetPath, CancellationToken cancellationToken = default);
    Task<BackendResult<VirtualDiskDefinition>> CompactDisk(VmProfile profile, VirtualDiskDefinition disk, CancellationToken cancellationToken = default);
    Task<BackendResult<VmSnapshotDefinition>> CreateSnapshot(VmProfile profile, string name, string notes, CancellationToken cancellationToken = default);
    Task<BackendResult> RestoreSnapshot(VmProfile profile, VmSnapshotDefinition snapshot, CancellationToken cancellationToken = default);
    Task<BackendResult> DeleteSnapshot(VmProfile profile, VmSnapshotDefinition snapshot, CancellationToken cancellationToken = default);
    Task<BackendResult> SendCtrlAltDelete(Guid vmId, CancellationToken cancellationToken = default);
    Task<VmMetrics> QueryMetrics(Guid vmId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<VmLogEntry>> CaptureLogs(Guid? vmId = null, CancellationToken cancellationToken = default);
    Task<BackendCrashReport> DetectCrash(Guid vmId, CancellationToken cancellationToken = default);
}
