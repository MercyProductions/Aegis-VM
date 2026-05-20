# MVP Task 2: Persistent Profiles and Local Storage

MVP Task 2 hardens the mock VM manager shell with persistent local profiles, config validation, per-VM folders, per-VM logs, edit/delete, and basic profile import/export.

## Governance Classification

Track: MVP.

User value: fake VM profiles survive app restarts, corrupted configs do not crash startup, and profile data can be moved in or out of the app.

Existing technology reused: JSON files, existing `VmProfile` model, existing mock backend, existing WPF shell, local filesystem storage.

Postponed: QEMU disk files, snapshots, real VM runtime state, plugins, licensing, custom storage, cloud sync.

## Files Edited or Created

- `src/aegisvm-host/AegisPaths.cs`
- `src/aegisvm-host/VmProfileStore.cs`
- `src/aegisvm-host/AegisLogStore.cs`
- `src/aegisvm-host/MvpVmManager.cs`
- `src/aegisvm-ui/MainWindow.xaml`
- `src/aegisvm-ui/MainWindow.xaml.cs`
- `docs/specs/mvp-vm-profile.schema.json`
- `docs/30-mvp-task-2-persistent-profiles-storage.md`

## Storage Layout

Default root:

```text
%LOCALAPPDATA%\AegisVM\
```

Override:

```powershell
$env:AEGISVM_HOME="C:\Path\To\AegisVMData"
```

Layout:

```text
AegisVM/
  profiles/
    <vm-id>.aegisvm.json
    _corrupt/
      <bad-profile>.<timestamp>.corrupt.json
  logs/
    aegisvm-YYYYMMDD.jsonl
  vms/
    <vm-id>/
      config/
      disks/
      logs/
        vm-YYYYMMDD.jsonl
      runtime/
  runtime/
    <vm-id>/
```

The root profile file is the source of truth for MVP Task 2. Per-VM folders are created immediately when a profile is saved or loaded.

## Config Schema

Schema:

```text
docs/specs/mvp-vm-profile.schema.json
```

Required MVP fields:

- `id`
- `name`
- `guestOs`
- `hardware.cpuCount`
- `hardware.memoryMb`
- `networkMode`
- `state`
- `createdAt`
- `updatedAt`

The app still serializes the full shared `VmProfile` model, but the MVP schema documents the supported MVP subset.

## Error Handling Rules

- Invalid profile name blocks create/save.
- CPU count below `1` blocks create/save/import.
- memory below `512 MB` blocks create/save/import.
- Corrupt profile JSON is moved to `profiles/_corrupt`.
- Corrupt profile JSON is logged as a warning and does not crash startup.
- Corrupt log lines are skipped.
- Profile saves use a temporary file and atomic replace to reduce partial-write corruption.
- Deleting a profile removes only the profile JSON; per-VM folders and logs are preserved for inspection.
- Import creates a new VM ID to avoid overwriting existing profiles.
- Import preserves fake/mock state from the imported profile.
- Export writes only profile JSON, not disks, logs, or runtime files.

## Testing Checklist

1. Launch the app.
2. Create two fake VM profiles with different CPU/RAM values.
3. Select one profile, edit CPU/RAM/name, and click `Save`.
4. Start one profile and confirm it reaches `Running`.
5. Stop it and confirm it reaches `Stopped`.
6. Close the app.
7. Reopen the app.
8. Confirm profiles, settings, state, and logs are still visible.
9. Confirm `profiles/<vm-id>.aegisvm.json` exists.
10. Confirm `vms/<vm-id>/config`, `vms/<vm-id>/disks`, `vms/<vm-id>/logs`, and `runtime/<vm-id>` exist.
11. Confirm `vms/<vm-id>/logs/vm-YYYYMMDD.jsonl` exists after lifecycle actions.
12. Export a profile.
13. Import the exported profile.
14. Confirm a new imported profile appears with a new ID.
15. Manually corrupt a profile JSON file and relaunch.
16. Confirm the app starts and the bad file moves to `profiles/_corrupt`.
17. Delete a profile and confirm it disappears after refresh/restart.

## Next Task

MVP Task 3 should add automated tests and validation fixtures:

- profile store load/save test
- corrupt config quarantine test
- per-VM log write/read test
- import/export round-trip test
- mock backend state transition test
- UI smoke check if a desktop test harness is added
