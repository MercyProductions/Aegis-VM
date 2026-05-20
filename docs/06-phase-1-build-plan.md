# Phase 1 Build Plan: VM Manager and Control Platform

Phase 1 creates the control platform shell before any real hypervisor work begins. The desktop app, profile store, backend contract, lifecycle model, logs, telemetry, and mock backend should all work before WHP, Hyper-V, QEMU, or a future custom AegisVMCore backend is connected.

## 1. Exact Project Structure

```text
VM/
  AegisVM.slnx
  README.md
  docs/
    06-phase-1-build-plan.md
    specs/
      vm-profile.schema.json
  src/
    aegisvm-core/
      AegisVM.Core.csproj
      Models.cs
      Serialization/
        AegisJson.cs
    aegisvm-hv/
      AegisVM.Backends.csproj
      BackendResult.cs
      IVirtualizationBackend.cs
      MockVirtualizationBackend.cs
    aegisvm-host/
      AegisVM.Host.csproj
      AegisPaths.cs
      AegisLogStore.cs
      VmProfileStore.cs
      AegisPlatformController.cs
    aegisvm-ui/
      AegisVM.Desktop.csproj
      App.xaml
      App.xaml.cs
      MainWindow.xaml
      MainWindow.xaml.cs
```

The existing lower-level engine folders remain reserved for future C++ runtime work:

```text
src/aegisvm-vmm
src/aegisvm-devices
src/aegisvm-storage
src/aegisvm-network
src/aegisvm-telemetry
src/aegisvm-debug
src/aegisvm-plugin-api
drivers/
plugins/
tools/
tests/
```

## 2. Chosen Language and Framework

Phase 1 uses C#/.NET 8 WPF.

Reasons:

- Native Windows desktop app with no browser wrapper.
- Fast iteration for dashboard, forms, logs, state, persistence, and management workflow.
- Strong async and JSON support.
- Clean separation from the future C++ virtualization core.
- Easy to swap the mock backend with a WHP, Hyper-V, QEMU, remote, or custom backend later.

Future split:

- Manager/control plane: C# WPF or future WinUI/custom shell.
- VM engine: C++.
- Host service and backend adapters: C# or C++ depending on privilege and performance needs.
- Kernel components: WDK only when unavoidable.

## 3. UI Layout

The Phase 1 UI is a native WPF desktop dashboard:

- Left rail: app identity, navigation, active backend, config root.
- Dashboard: VM list, selected VM details, lifecycle actions, metrics bars, recent events, recent logs.
- Configure: create/edit VM profile form, ISO selection, CPU/memory settings, disk metadata, network mode, UEFI options, live JSON preview.
- Timeline: telemetry/event timeline.
- Logs: logging console with persisted backend logs.
- Settings: backend provider, profile/disk/log directories, backend contract reference.

The UI is intentionally operational rather than marketing-like. It is built for scanning VM state, selecting a VM, changing config, running lifecycle actions, and seeing what the backend says.

## 4. Backend Interface Design

The backend contract lives in:

```text
src/aegisvm-hv/IVirtualizationBackend.cs
```

Current interface:

```csharp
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
```

This maps directly to the requested backend shape while staying idiomatic for async desktop control.

Backend implementations should be replaceable:

- `mock`: current Phase 1 backend.
- `whp`: future Windows Hypervisor Platform backend.
- `hyperv`: future Hyper-V management backend.
- `qemu`: optional adapter for compatibility tests, not the product core.
- `aegis-core`: future custom engine.
- `remote`: future remote host backend.

## 5. Config Schema

VM profiles are stored as JSON files:

```text
%LOCALAPPDATA%/AegisVM/profiles/{vm-id}.aegisvm.json
```

Schema file:

```text
docs/specs/vm-profile.schema.json
```

Main objects:

- `VmProfile`: identity, name, guest OS, hardware, disks, ISO path, network mode, state, snapshots, metadata.
- `VmHardwareProfile`: CPU count, memory MB, UEFI, secure boot metadata.
- `VirtualDiskDefinition`: display name, path, capacity GB, bus type, sparse metadata.
- `VmSnapshotDefinition`: ID, name, timestamp, kind, notes.

Phase 1 intentionally stores disk metadata only. It does not create a real virtual disk image yet.

## 6. VM State Machine

Phase 1 states:

```text
Stopped -> Starting -> Running
Running -> Paused
Paused -> Running
Running -> Stopping -> Stopped
Paused -> Stopping -> Stopped
Starting -> Crashed
Running -> Crashed
Crashed -> Stopped
```

Implemented states:

- `Stopped`
- `Starting`
- `Running`
- `Paused`
- `Stopping`
- `Crashed`

The mock backend currently exercises the normal lifecycle paths. The `Crashed` state is reserved for the next mock fault injection pass and later real backend crash handling.

## 7. Logging System

Log model:

```csharp
public sealed class VmLogEntry
{
    public Guid Id { get; set; }
    public DateTimeOffset Timestamp { get; set; }
    public LogLevel Level { get; set; }
    public Guid? VmId { get; set; }
    public string Source { get; set; }
    public string Message { get; set; }
}
```

Backend logs are:

- emitted through `IVirtualizationBackend.LogEmitted`
- shown in the UI logging console
- persisted as JSON lines under:

```text
%LOCALAPPDATA%/AegisVM/logs/aegisvm-yyyyMMdd.jsonl
```

Event model:

```csharp
public sealed class VmEvent
{
    public Guid Id { get; set; }
    public DateTimeOffset Timestamp { get; set; }
    public Guid? VmId { get; set; }
    public string Category { get; set; }
    public string Name { get; set; }
    public string Detail { get; set; }
}
```

Events drive the timeline and will become the basis for deeper telemetry later.

## 8. Mock Backend Implementation

The mock backend lives in:

```text
src/aegisvm-hv/MockVirtualizationBackend.cs
```

It supports:

- VM profile registration.
- Start/stop/pause/resume lifecycle transitions.
- Delete profile from backend.
- Attach disk metadata.
- Attach ISO metadata.
- Create and restore mock snapshots.
- Query state.
- Generate live fake metrics.
- Emit structured logs and timeline events.

This lets the entire app be tested before real virtualization exists.

## 9. Development Checklist

Completed in this prototype:

- Create solution and project structure.
- Create VM domain model.
- Create backend abstraction interface.
- Implement mock backend.
- Persist VM profile JSON files.
- Persist backend logs.
- Build native desktop UI.
- Add VM dashboard.
- Add create/edit/delete profile flow.
- Add CPU/memory/disk/network/ISO settings.
- Add lifecycle buttons.
- Add metrics panel.
- Add event timeline.
- Add logs page.
- Add settings page.
- Build successfully.

Next work:

- Add unit tests for profile persistence and state transitions.
- Add command objects instead of UI code-behind event handlers.
- Add backend discovery/registration.
- Add plugin manifest discovery from `%LOCALAPPDATA%/AegisVM/plugins`.
- Add fault injection to mock backend, including crash state.
- Add profile import/export.
- Add real disk metadata validation.
- Add first WHP capability probe backend.

## 10. First Working Prototype Milestone

The first working milestone is:

1. Launch `AegisVM.Desktop`.
2. See the seeded `Windows 11 Lab` profile.
3. Create a second VM profile.
4. Select an ISO path.
5. Adjust CPU, memory, disk size, disk bus, and network mode.
6. Save the profile and verify the JSON config preview.
7. Start the VM through the mock backend.
8. Watch state transition from `Starting` to `Running`.
9. Watch fake metrics update.
10. Pause, resume, stop.
11. Create a mock snapshot.
12. See logs and timeline events.
13. Inspect persisted files under `%LOCALAPPDATA%/AegisVM`.

Run:

```powershell
dotnet run --project "src\aegisvm-ui\AegisVM.Desktop.csproj"
```

Build:

```powershell
dotnet build AegisVM.slnx
```

