using AegisVM.Core;

namespace AegisVM.Backends;

public interface IVirtualizationBackend
{
    string Id { get; }
    string DisplayName { get; }

    event EventHandler<VmEvent>? EventEmitted;
    event EventHandler<VmLogEntry>? LogEmitted;

    Task<BackendResult> CreateVMAsync(VmProfile profile, CancellationToken cancellationToken = default);
    Task<BackendResult> StartVMAsync(Guid vmId, CancellationToken cancellationToken = default);
    Task<BackendResult> StopVMAsync(Guid vmId, CancellationToken cancellationToken = default);
    Task<BackendResult> PauseVMAsync(Guid vmId, CancellationToken cancellationToken = default);
    Task<BackendResult> ResumeVMAsync(Guid vmId, CancellationToken cancellationToken = default);
    Task<BackendResult> DeleteVMAsync(Guid vmId, CancellationToken cancellationToken = default);
    Task<BackendResult> AttachDiskAsync(Guid vmId, VirtualDiskDefinition disk, CancellationToken cancellationToken = default);
    Task<BackendResult> AttachISOAsync(Guid vmId, string? isoPath, CancellationToken cancellationToken = default);
    Task<BackendResult<VmSnapshotDefinition>> CreateSnapshotAsync(Guid vmId, string name, CancellationToken cancellationToken = default);
    Task<BackendResult> RestoreSnapshotAsync(Guid vmId, Guid snapshotId, CancellationToken cancellationToken = default);
    Task<VmPowerState> QueryStateAsync(Guid vmId, CancellationToken cancellationToken = default);
    Task<VmMetrics> GetMetricsAsync(Guid vmId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<VmLogEntry>> GetLogsAsync(Guid? vmId = null, CancellationToken cancellationToken = default);
}

