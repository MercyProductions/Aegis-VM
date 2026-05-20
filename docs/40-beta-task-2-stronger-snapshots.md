# Beta Task 2 Stronger Snapshot and Restore Support

## Scope Decision

This is Stable Beta work with elevated data-loss risk. The implementation is intentionally conservative:

- Real restore is enabled only for stopped QEMU VMs with existing `qcow2` disks.
- Live memory snapshots are not supported.
- Raw disk rollback is not supported.
- Snapshot export/import remains a documented plan, not an unsafe partial implementation.

## Implemented Files

- `src/aegisvm-core/Models.cs`
- `src/aegisvm-host/SnapshotIntegrityReport.cs`
- `src/aegisvm-host/MvpVmManager.cs`
- `src/aegisvm-hv/QemuBackendAdapter.cs`
- `src/aegisvm-ui/MainWindow.xaml`
- `src/aegisvm-ui/MainWindow.xaml.cs`
- `docs/specs/mvp-vm-profile.schema.json`

## QEMU Snapshot Command Design

Create qcow2 internal snapshot:

```powershell
qemu-img check <disk.qcow2>
qemu-img snapshot -c <aegis-snapshot-id> <disk.qcow2>
qemu-img snapshot -l <disk.qcow2>
```

Restore qcow2 internal snapshot:

```powershell
qemu-img check <disk.qcow2>
qemu-img snapshot -c <aegis-restore-safety-id> <disk.qcow2>
qemu-img snapshot -a <aegis-snapshot-id> <disk.qcow2>
qemu-img check <disk.qcow2>
```

Delete qcow2 internal snapshot:

```powershell
qemu-img snapshot -d <aegis-snapshot-id> <disk.qcow2>
```

Integrity check:

```powershell
qemu-img snapshot -l <disk.qcow2>
qemu-img check <disk.qcow2>
```

## Safety Checks

- VM must be stopped before create, restore, delete, or check.
- All attached disks must be existing `qcow2` files for real QEMU snapshots.
- `qemu-img.exe` must be detected.
- Each disk is checked before snapshot creation.
- Each snapshot is listed after creation.
- Restore creates temporary pre-restore safety snapshots first.
- If restore fails, AegisVM attempts rollback to the safety snapshots and reports the recovery ids.
- Metadata-only snapshots still exist for mock/backend testing, but they do not perform disk rollback.

## UI Updates

- Snapshot tags field.
- Snapshot timeline columns for tags, storage usage, and integrity status.
- `Check` action for snapshot integrity.
- `Export Plan` action explaining safe future export/import.
- Restore confirmation now states the VM must be stopped and memory state is not restored.

## Failure Recovery Rules

- Failed create attempts clean up any internal snapshots created before failure.
- Failed restore attempts roll back to pre-restore safety snapshots where possible.
- Failed delete refuses to remove metadata if the internal qcow2 snapshot still exists.
- Broken snapshot integrity marks status as failed/broken in metadata.
- Support bundles/log export can be used after a failed restore for diagnostics.

## Known Limitations

- qcow2 internal snapshot storage usage is reported as shared disk image size, not exclusive delta size.
- Export/import is still a plan because safe export requires disk copy, checksums, and stopped-VM enforcement.
- Live snapshots, memory snapshots, raw disk snapshots, and multi-backend snapshot portability remain out of scope.
- Existing disk-copy snapshots are still understood by the backend, but new Beta UI flow targets qcow2 internal snapshots.

## Testing Checklist

- Create a QEMU VM with an attached qcow2 disk.
- Stop the VM.
- Create a snapshot and verify it appears with kind `Qcow2Internal`.
- Run `Check` and verify integrity passes.
- Modify the guest disk, shut down, restore the snapshot, and verify rollback.
- Try restoring while running and confirm it is blocked.
- Try creating a snapshot with a raw disk and confirm it is blocked with a clear error.
- Delete a snapshot and verify metadata is removed only after qemu-img delete succeeds.
- Confirm `dotnet build AegisVM.slnx -m:1 -v:minimal` passes.

## Next Task

Beta Task 3 should focus on pre-start readiness checks and failed-boot triage: run launch validation before Start, summarize the exact blocker, and offer safe actions such as backend setup, lock cleanup, or disk creation.
