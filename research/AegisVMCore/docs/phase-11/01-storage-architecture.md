# Storage Architecture

Phase 11 adds a persistence layer around the Phase 10 virtual hardware model.

```text
guest block request
  -> virtual block device
  -> storage controller
  -> ordered request queue
  -> disk image manager
  -> format adapter
  -> host file
  -> integrity/snapshot metadata
```

## Components

- Virtual block device: guest-facing device surface, eventually virtio block.
- Storage controller: owns queue policy, request validation, and completion semantics.
- Disk image manager: creates, opens, reads, writes, flushes, and validates disk images.
- Format adapter: raw first, qcow2/custom later.
- Snapshot metadata store: records snapshot lineage and integrity.
- Storage diagnostics: captures block failures, flush failures, corruption warnings, and rollback failures.

## Phase 11 Boundary

Phase 11 may:

- Execute raw disk block operations in a harness smoke test.
- Define qcow2 and custom format research targets.
- Create snapshot metadata and restore plans.
- Add storage schema/config models.

Phase 11 must not:

- Attach AegisVMCore to production VM disks.
- Mutate qcow2 files.
- Expose writable disks through the desktop app.
- Attempt Windows boot.

