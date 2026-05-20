using AegisVM.Core;

namespace AegisVM.Backends;

public sealed class AdapterVirtualizationBackend : IVirtualizationBackend
{
    private readonly Dictionary<Guid, VmProfile> _profiles = [];
    private readonly object _gate = new();

    public AdapterVirtualizationBackend(IBackendAdapter adapter)
    {
        Adapter = adapter;
        Adapter.EventEmitted += (_, evt) => EventEmitted?.Invoke(this, evt);
        Adapter.LogEmitted += (_, entry) => LogEmitted?.Invoke(this, entry);
    }

    public IBackendAdapter Adapter { get; }
    public string Id => Adapter.Id;
    public string DisplayName => Adapter.DisplayName;

    public event EventHandler<VmEvent>? EventEmitted;
    public event EventHandler<VmLogEntry>? LogEmitted;

    public Task<BackendResult> CreateVMAsync(VmProfile profile, CancellationToken cancellationToken = default)
    {
        lock (_gate)
        {
            _profiles[profile.Id] = profile;
        }

        return Task.FromResult(BackendResult.Ok("VM profile registered with backend adapter."));
    }

    public async Task<BackendResult> StartVMAsync(Guid vmId, CancellationToken cancellationToken = default)
    {
        var profile = GetProfile(vmId);
        if (profile is null)
        {
            return BackendResult.Fail("VM profile is not registered.");
        }

        foreach (var disk in profile.Disks)
        {
            var diskResult = await Adapter.CreateDisk(profile, disk, cancellationToken);
            if (!diskResult.Succeeded)
            {
                return BackendResult.Fail(diskResult.Message);
            }
        }

        var result = await Adapter.Start(profile, cancellationToken);
        if (result.Succeeded && result.Value is not null)
        {
            profile.State = result.Value.State;
        }

        return result.Succeeded ? BackendResult.Ok(result.Message) : BackendResult.Fail(result.Message);
    }

    public Task<BackendResult> StopVMAsync(Guid vmId, CancellationToken cancellationToken = default) => Adapter.Stop(vmId, cancellationToken);
    public Task<BackendResult> PauseVMAsync(Guid vmId, CancellationToken cancellationToken = default) => Adapter.Pause(vmId, cancellationToken);
    public Task<BackendResult> ResumeVMAsync(Guid vmId, CancellationToken cancellationToken = default) => Adapter.Resume(vmId, cancellationToken);
    public Task<BackendResult> DeleteVMAsync(Guid vmId, CancellationToken cancellationToken = default) => Adapter.Stop(vmId, cancellationToken);
    public Task<BackendResult> AttachDiskAsync(Guid vmId, VirtualDiskDefinition disk, CancellationToken cancellationToken = default) => Adapter.AttachDisk(vmId, disk, cancellationToken);
    public Task<BackendResult> AttachISOAsync(Guid vmId, string? isoPath, CancellationToken cancellationToken = default) => Adapter.AttachISO(vmId, isoPath, cancellationToken);

    public Task<BackendResult<VmSnapshotDefinition>> CreateSnapshotAsync(Guid vmId, string name, CancellationToken cancellationToken = default)
    {
        var profile = GetProfile(vmId);
        return profile is null
            ? Task.FromResult(BackendResult<VmSnapshotDefinition>.Fail("VM profile is not registered."))
            : Adapter.CreateSnapshot(profile, name, string.Empty, cancellationToken);
    }

    public Task<BackendResult> RestoreSnapshotAsync(Guid vmId, Guid snapshotId, CancellationToken cancellationToken = default)
    {
        var profile = GetProfile(vmId);
        var snapshot = profile?.Snapshots.FirstOrDefault(item => item.Id == snapshotId);
        return profile is null || snapshot is null
            ? Task.FromResult(BackendResult.Fail("Snapshot does not exist."))
            : Adapter.RestoreSnapshot(profile, snapshot, cancellationToken);
    }

    public async Task<VmPowerState> QueryStateAsync(Guid vmId, CancellationToken cancellationToken = default)
    {
        var crash = await Adapter.DetectCrash(vmId, cancellationToken);
        if (crash.HasCrashed)
        {
            return VmPowerState.Crashed;
        }

        var metrics = await Adapter.QueryMetrics(vmId, cancellationToken);
        return metrics.State;
    }

    public Task<VmMetrics> GetMetricsAsync(Guid vmId, CancellationToken cancellationToken = default) => Adapter.QueryMetrics(vmId, cancellationToken);
    public Task<IReadOnlyList<VmLogEntry>> GetLogsAsync(Guid? vmId = null, CancellationToken cancellationToken = default) => Adapter.CaptureLogs(vmId, cancellationToken);

    private VmProfile? GetProfile(Guid vmId)
    {
        lock (_gate)
        {
            return _profiles.GetValueOrDefault(vmId);
        }
    }
}
