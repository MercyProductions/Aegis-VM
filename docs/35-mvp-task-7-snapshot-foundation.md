# MVP Task 7 - Snapshot Foundation

## Scope

Task 7 adds snapshot metadata workflows to the MVP desktop app. It intentionally does not perform disk rollback, memory restore, QEMU internal snapshots, or live snapshots.

The MVP value is a safe foundation:

- Create snapshot metadata.
- List snapshots per VM.
- Edit snapshot name and notes.
- Delete metadata-only snapshots.
- Record a restore placeholder after explicit confirmation.
- Persist snapshot metadata in the VM profile and a per-snapshot manifest.

## Files Created

- `docs/35-mvp-task-7-snapshot-foundation.md`

## Files Edited

- `src/aegisvm-host/AegisPaths.cs`
- `src/aegisvm-host/MvpVmManager.cs`
- `src/aegisvm-ui/MainWindow.xaml`
- `src/aegisvm-ui/MainWindow.xaml.cs`
- `docs/specs/mvp-vm-profile.schema.json`
- `README.md`

## Snapshot Data Model

Snapshots use the existing `VmSnapshotDefinition` model:

- `id`
- `name`
- `createdAt`
- `kind`
- `state`
- `sourceState`
- `notes`
- `directory`
- `disks`

MVP Task 7 creates only:

- `kind`: `MetadataOnly`
- `state`: `Ready`
- `disks`: empty array

Disk-backed snapshots remain a later backend-specific feature.

## Storage Layout

Profile-level snapshot metadata is stored inside the VM profile JSON:

```text
%LOCALAPPDATA%\AegisVM\profiles\<vm-id>.aegisvm.json
```

Each snapshot also gets an isolated manifest folder:

```text
%LOCALAPPDATA%\AegisVM\vms\<vm-id>\snapshots\<snapshot-id>\snapshot.json
```

The manifest is written through a temporary file and moved into place to reduce partial-write risk.

## UI Updates

The main dashboard bottom row now includes a `Snapshots` panel beside the event timeline and logs.

Controls:

- `Create`: create metadata-only snapshot.
- `Save`: rename/update notes for the selected snapshot.
- `Restore`: records a restore placeholder after a warning confirmation.
- `Delete`: deletes metadata-only snapshot metadata.

The panel displays snapshot name, creation time, source VM state, and snapshot kind.

## Safety Rules

- MVP snapshots do not capture disk state.
- MVP snapshots do not capture memory state.
- Restore is a placeholder and never overwrites disks.
- Restore placeholder requires the VM to be stopped, matching future safe rollback behavior.
- Delete only removes metadata-only snapshots created by this MVP flow.
- Disk-backed snapshot deletion is refused by the MVP UI.
- Snapshot folders are deleted only if they are inside the selected VM snapshot root.

## Test Checklist

1. Build with `dotnet build AegisVM.slnx -m:1`.
2. Run the app.
3. Select a VM profile.
4. Enter a snapshot name and notes.
5. Click `Create`.
6. Confirm the snapshot appears in the snapshot timeline.
7. Close and reopen the app.
8. Confirm the snapshot persists.
9. Select the snapshot, edit name/notes, and click `Save`.
10. Confirm profile JSON and `vms/<vm-id>/snapshots/<snapshot-id>/snapshot.json` are updated.
11. Click `Restore`, confirm the warning, and verify logs say no disk rollback occurred.
12. Click `Delete` and confirm the snapshot disappears from the UI and profile JSON.
13. Try restoring while the VM is running and confirm the app refuses with a clear message.

## Next Task

MVP Task 8 should add automated reliability tests around the MVP shell:

- profile persistence tests
- snapshot metadata create/update/delete tests
- QEMU diagnostics tests with injectable process/path seams
- stale runtime lock tests
- failed-start and duplicate-start tests
