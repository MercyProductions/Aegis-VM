# Storage Diagnostics

Storage failures must be structured and boring to investigate.

## Event Names

- `aegisvmcore.storage.plan`
- `aegisvmcore.storage.schema_check`
- `aegisvmcore.storage.smoke`
- `storage.disk.created`
- `storage.block.read`
- `storage.block.write`
- `storage.block.flush`
- `storage.block.barrier`
- `storage.disk.integrity_checked`
- `storage.snapshot.metadata_created`
- `storage.snapshot.restore_blocked`
- `storage.snapshot.rollback_failed`

## Failure Codes

- `storage.disk.missing`
- `storage.disk.lock_failed`
- `storage.disk.integrity_failed`
- `storage.block.out_of_bounds`
- `storage.block.unaligned`
- `storage.block.read_failed`
- `storage.block.write_failed`
- `storage.flush.failed`
- `storage.snapshot.metadata_invalid`
- `storage.snapshot.restore_blocked`
- `storage.snapshot.rollback_failed`
- `storage.resume.state_mismatch`

## Capture Policy

For every storage failure, record:

- VM ID.
- Disk ID.
- Disk path.
- Operation.
- LBA.
- Block count.
- Cache policy.
- Host exception message.
- Snapshot ID when applicable.

