using AegisVM.Core;

namespace AegisVM.Backends;

public sealed class MockVirtualizationBackend : IVirtualizationBackend
{
    private readonly Dictionary<Guid, VmProfile> _profiles = [];
    private readonly List<VmLogEntry> _logs = [];
    private readonly object _gate = new();

    public string Id => "mock";
    public string DisplayName => "Mock backend";

    public event EventHandler<VmEvent>? EventEmitted;
    public event EventHandler<VmLogEntry>? LogEmitted;

    public Task<BackendResult> CreateVMAsync(VmProfile profile, CancellationToken cancellationToken = default)
    {
        lock (_gate)
        {
            _profiles[profile.Id] = profile;
        }

        Emit(profile.Id, "config", "vm.profile.registered", $"Profile '{profile.Name}' registered with mock backend.");
        Log(LogLevel.Info, profile.Id, "mock", $"Registered VM profile '{profile.Name}'.");
        return Task.FromResult(BackendResult.Ok("VM profile registered."));
    }

    public async Task<BackendResult> StartVMAsync(Guid vmId, CancellationToken cancellationToken = default)
    {
        var profile = TryGetProfile(vmId);
        if (profile is null)
        {
            return BackendResult.Fail("VM profile does not exist in backend.");
        }

        if (profile.State is VmPowerState.Running or VmPowerState.Starting)
        {
            return BackendResult.Ok("VM is already running or starting.");
        }

        SetState(profile, VmPowerState.Starting, "vm.starting", "Start requested.");
        await Task.Delay(850, cancellationToken);
        SetState(profile, VmPowerState.Running, "vm.running", "Mock backend entered running state.");
        return BackendResult.Ok("VM started.");
    }

    public async Task<BackendResult> StopVMAsync(Guid vmId, CancellationToken cancellationToken = default)
    {
        var profile = TryGetProfile(vmId);
        if (profile is null)
        {
            return BackendResult.Fail("VM profile does not exist in backend.");
        }

        if (profile.State == VmPowerState.Stopped)
        {
            return BackendResult.Ok("VM is already stopped.");
        }

        SetState(profile, VmPowerState.Stopping, "vm.stopping", "Stop requested.");
        await Task.Delay(500, cancellationToken);
        SetState(profile, VmPowerState.Stopped, "vm.stopped", "Mock backend stopped VM.");
        return BackendResult.Ok("VM stopped.");
    }

    public Task<BackendResult> PauseVMAsync(Guid vmId, CancellationToken cancellationToken = default)
    {
        var profile = TryGetProfile(vmId);
        if (profile is null)
        {
            return Task.FromResult(BackendResult.Fail("VM profile does not exist in backend."));
        }

        if (profile.State != VmPowerState.Running)
        {
            return Task.FromResult(BackendResult.Fail("Only a running VM can be paused."));
        }

        SetState(profile, VmPowerState.Paused, "vm.paused", "Pause requested.");
        return Task.FromResult(BackendResult.Ok("VM paused."));
    }

    public Task<BackendResult> ResumeVMAsync(Guid vmId, CancellationToken cancellationToken = default)
    {
        var profile = TryGetProfile(vmId);
        if (profile is null)
        {
            return Task.FromResult(BackendResult.Fail("VM profile does not exist in backend."));
        }

        if (profile.State != VmPowerState.Paused)
        {
            return Task.FromResult(BackendResult.Fail("Only a paused VM can be resumed."));
        }

        SetState(profile, VmPowerState.Running, "vm.resumed", "Resume requested.");
        return Task.FromResult(BackendResult.Ok("VM resumed."));
    }

    public Task<BackendResult> DeleteVMAsync(Guid vmId, CancellationToken cancellationToken = default)
    {
        lock (_gate)
        {
            _profiles.Remove(vmId);
        }

        Emit(vmId, "lifecycle", "vm.deleted", "Mock backend removed VM profile.");
        Log(LogLevel.Warning, vmId, "mock", "Deleted VM from mock backend.");
        return Task.FromResult(BackendResult.Ok("VM deleted."));
    }

    public Task<BackendResult> AttachDiskAsync(Guid vmId, VirtualDiskDefinition disk, CancellationToken cancellationToken = default)
    {
        var profile = TryGetProfile(vmId);
        if (profile is null)
        {
            return Task.FromResult(BackendResult.Fail("VM profile does not exist in backend."));
        }

        if (profile.Disks.All(existing => existing.Id != disk.Id))
        {
            profile.Disks.Add(disk);
        }

        Emit(vmId, "storage", "disk.attached", $"{disk.DisplayName} ({disk.CapacityGb} GB) attached.");
        Log(LogLevel.Info, vmId, "storage", $"Attached disk '{disk.DisplayName}'.");
        return Task.FromResult(BackendResult.Ok("Disk attached."));
    }

    public Task<BackendResult> AttachISOAsync(Guid vmId, string? isoPath, CancellationToken cancellationToken = default)
    {
        var profile = TryGetProfile(vmId);
        if (profile is null)
        {
            return Task.FromResult(BackendResult.Fail("VM profile does not exist in backend."));
        }

        profile.IsoPath = isoPath;
        var label = string.IsNullOrWhiteSpace(isoPath) ? "No ISO attached." : $"ISO attached: {Path.GetFileName(isoPath)}.";
        Emit(vmId, "media", "iso.attached", label);
        Log(LogLevel.Info, vmId, "media", label);
        return Task.FromResult(BackendResult.Ok("ISO updated."));
    }

    public Task<BackendResult<VmSnapshotDefinition>> CreateSnapshotAsync(Guid vmId, string name, CancellationToken cancellationToken = default)
    {
        var profile = TryGetProfile(vmId);
        if (profile is null)
        {
            return Task.FromResult(BackendResult<VmSnapshotDefinition>.Fail("VM profile does not exist in backend."));
        }

        var snapshot = new VmSnapshotDefinition
        {
            Name = name,
            Kind = "MockMetadata",
            SourceState = profile.State,
            Notes = $"Captured mock state while VM was {profile.State}."
        };

        profile.Snapshots.Add(snapshot);
        Emit(vmId, "snapshot", "snapshot.created", $"Snapshot '{snapshot.Name}' created.");
        Log(LogLevel.Info, vmId, "snapshot", $"Created snapshot '{snapshot.Name}'.");
        return Task.FromResult(BackendResult<VmSnapshotDefinition>.Ok(snapshot, "Snapshot created."));
    }

    public Task<BackendResult> RestoreSnapshotAsync(Guid vmId, Guid snapshotId, CancellationToken cancellationToken = default)
    {
        var profile = TryGetProfile(vmId);
        var snapshot = profile?.Snapshots.FirstOrDefault(item => item.Id == snapshotId);
        if (profile is null || snapshot is null)
        {
            return Task.FromResult(BackendResult.Fail("Snapshot does not exist."));
        }

        Emit(vmId, "snapshot", "snapshot.restored", $"Snapshot '{snapshot.Name}' restored.");
        Log(LogLevel.Warning, vmId, "snapshot", $"Restored snapshot '{snapshot.Name}'.");
        return Task.FromResult(BackendResult.Ok("Snapshot restored."));
    }

    public Task<VmPowerState> QueryStateAsync(Guid vmId, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(TryGetProfile(vmId)?.State ?? VmPowerState.Stopped);
    }

    public Task<VmMetrics> GetMetricsAsync(Guid vmId, CancellationToken cancellationToken = default)
    {
        var profile = TryGetProfile(vmId);
        var state = profile?.State ?? VmPowerState.Stopped;
        var runningFactor = state == VmPowerState.Running ? 1.0 : state == VmPowerState.Paused ? 0.12 : 0.0;
        var memoryMb = profile?.Hardware.MemoryMb ?? 0;

        var metrics = new VmMetrics
        {
            VmId = vmId,
            State = state,
            CpuUsagePercent = Math.Round(Random.Shared.NextDouble() * 55 * runningFactor, 1),
            MemoryUsagePercent = Math.Round((35 + Random.Shared.NextDouble() * 30) * runningFactor, 1),
            MemoryUsedMb = (long)(memoryMb * (0.35 + Random.Shared.NextDouble() * 0.3) * runningFactor),
            DiskReadMbps = Math.Round(Random.Shared.NextDouble() * 120 * runningFactor, 1),
            DiskWriteMbps = Math.Round(Random.Shared.NextDouble() * 70 * runningFactor, 1),
            NetworkRxMbps = Math.Round(Random.Shared.NextDouble() * 18 * runningFactor, 1),
            NetworkTxMbps = Math.Round(Random.Shared.NextDouble() * 10 * runningFactor, 1)
        };

        return Task.FromResult(metrics);
    }

    public Task<IReadOnlyList<VmLogEntry>> GetLogsAsync(Guid? vmId = null, CancellationToken cancellationToken = default)
    {
        lock (_gate)
        {
            var logs = _logs
                .Where(item => vmId is null || item.VmId == vmId)
                .OrderByDescending(item => item.Timestamp)
                .Take(500)
                .ToList();
            return Task.FromResult<IReadOnlyList<VmLogEntry>>(logs);
        }
    }

    private VmProfile? TryGetProfile(Guid vmId)
    {
        lock (_gate)
        {
            return _profiles.GetValueOrDefault(vmId);
        }
    }

    private void SetState(VmProfile profile, VmPowerState state, string eventName, string detail)
    {
        profile.State = state;
        profile.UpdatedAt = DateTimeOffset.UtcNow;
        Emit(profile.Id, "lifecycle", eventName, detail);
        Log(LogLevel.Info, profile.Id, "lifecycle", $"{profile.Name}: {state}.");
    }

    private void Emit(Guid? vmId, string category, string name, string detail)
    {
        var evt = new VmEvent
        {
            VmId = vmId,
            Category = category,
            Name = name,
            Detail = detail
        };

        EventEmitted?.Invoke(this, evt);
    }

    private void Log(LogLevel level, Guid? vmId, string source, string message)
    {
        var entry = new VmLogEntry
        {
            Level = level,
            VmId = vmId,
            Source = source,
            Message = message
        };

        lock (_gate)
        {
            _logs.Add(entry);
        }

        LogEmitted?.Invoke(this, entry);
    }
}
