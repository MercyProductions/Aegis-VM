# MVP Task 1 Implementation

MVP Task 1 builds only the backend-agnostic VM manager shell. It uses the mock backend and does not start QEMU or any real virtualization engine.

## Governance Classification

Track: MVP.

User value: create fake VM profiles, exercise lifecycle actions, see state changes, and inspect logs/events before adding real virtualization.

Existing technology reused: .NET 8 WPF, existing core data types, existing profile store, existing log store, existing mock backend.

Postponed: QEMU, WHPX, snapshots, disk image creation, advanced networking, plugins, licensing, AegisVMCore, embedded console.

## Files

- `src/aegisvm-core/Models.cs`: existing VM profile, state, log, event, and hardware models.
- `docs/specs/mvp-vm-profile.schema.json`: MVP profile schema.
- `src/aegisvm-hv/IVirtualizationBackend.cs`: backend-neutral VM lifecycle contract.
- `src/aegisvm-hv/MockVirtualizationBackend.cs`: fake backend used by the shell.
- `src/aegisvm-host/VmProfileStore.cs`: JSON profile persistence.
- `src/aegisvm-host/AegisLogStore.cs`: JSON Lines log persistence.
- `src/aegisvm-host/MvpVmManager.cs`: MVP orchestration boundary.
- `src/aegisvm-ui/MainWindow.xaml`: MVP dashboard UI.
- `src/aegisvm-ui/MainWindow.xaml.cs`: UI event handling and mock lifecycle wiring.

## Build

```powershell
dotnet build AegisVM.slnx -m:1
```

## Run

```powershell
dotnet run --project "src\aegisvm-ui\AegisVM.Desktop.csproj"
```

## Testing Checklist

1. Launch the app.
2. Confirm the backend label says `Mock backend`.
3. Enter a VM name, guest OS, CPU count, memory, and network mode.
4. Click `Create`.
5. Confirm the profile appears in the grid as `Stopped`.
6. Select the profile and click `Start`.
7. Confirm state changes through `Starting` to `Running`.
8. Confirm lifecycle events appear in the event timeline.
9. Confirm logs appear in the log table.
10. Click `Stop`.
11. Confirm state changes through `Stopping` to `Stopped`.
12. Close and reopen the app.
13. Confirm the profile reloads from the config store.
14. Click `Delete` and confirm the profile is removed.

## Next Task

After this passes, MVP Task 2 should add validation hardening and tests:

- reject invalid profile names
- reject invalid CPU/RAM values
- add unit tests for profile creation
- add unit tests for mock lifecycle transitions
- add tests for profile persistence and log persistence
