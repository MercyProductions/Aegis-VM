# Phase 11 Storage, Snapshots, and Basic VM Persistence

Phase 11 adds the storage research layer needed to move AegisVMCore from temporary boot experiments toward persistent Linux VMs.

This phase remains isolated from the production VM manager. QEMU stays the real daily-use backend.

## Goal

The success condition is narrow:

- Create a persistent virtual disk.
- Attach it through a storage controller abstraction.
- Handle basic block reads and writes.
- Respect flush and barrier operations.
- Detect disk integrity failures.
- Record snapshot metadata.
- Define an offline snapshot restore flow.
- Keep suspend/resume as research until CPU, memory, device, and disk state can checkpoint together.

## Updated Storage Architecture

```text
Linux guest block request
  -> future virtio block frontend
  -> storage controller abstraction
  -> ordered read/write queue
  -> disk image manager
  -> raw/qcow2/custom format adapter
  -> integrity and snapshot metadata
  -> storage diagnostics
```

The safe implementation target is raw disk first. qcow2 is a research and interoperability target, not a format AegisVMCore mutates yet.

## Disk Format Decision

Initial executable format: `raw`.

Reason:

- Easy to inspect.
- Easy to hash.
- Easy to bounds-check.
- Easy to recover.
- No complex metadata update ordering.
- Good enough for Linux storage bring-up.

Future targets:

- `qcow2` for compatibility and external tooling.
- `AegisSparseV0` for an Aegis-owned sparse/copy-on-write format with explicit integrity records.

## Snapshot Design

Phase 11 snapshots are offline-first:

1. VM must be stopped or future-quiesced.
2. Storage queue must be drained.
3. Disk handle must be flushed and closed.
4. Snapshot metadata must be written with disk hash, size, parent, mode, notes, and timestamp.
5. Restore creates a safety backup before replacing current disk state.
6. Restored disk must pass integrity validation before reattach.

## Harness Commands

- `storage-plan`
- `storage-schema-check`
- `storage-schema-check --config <path>`
- `storage-smoke`
- `storage-event-sample`

## Coding Order

1. Add storage models.
2. Add raw disk image manager.
3. Add block read/write/flush/barrier operations.
4. Add integrity hashing.
5. Add snapshot metadata model.
6. Add restore plan stages and safety gates.
7. Add storage schema and sample config.
8. Add harness smoke test.
9. Add read-only block frontend to the virtual hardware plan.
10. Add virtio block queue research.
11. Add offline full-copy restore.
12. Add copy-on-write research only after raw restore is reliable.

## Testing Checklist

- Storage schema parses.
- Storage sample config parses.
- Raw disk can be created.
- Aligned write succeeds.
- Flush succeeds.
- Read returns written block.
- Unwritten sector reads as zero.
- Barrier drains prior writes.
- Integrity hash is generated.
- Snapshot metadata captures disk hash and size.
- Restore plan includes safety backup and restored integrity validation.

## Known Limitations

- qcow2 is not parsed or mutated by AegisVMCore yet.
- Custom sparse disk format is only a design target.
- Snapshot rollback is a design and metadata model, not live restore.
- Suspend/resume is research only.
- Writable production VM disks are not attached to AegisVMCore.
- No Windows boot, GPU passthrough, advanced networking, or production integration is attempted.

