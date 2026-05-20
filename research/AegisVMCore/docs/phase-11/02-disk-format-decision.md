# Disk Format Decision

## Decision

Use raw disk images first for executable AegisVMCore research.

## Why Raw First

- The byte at guest offset N is the byte at host file offset N.
- Bounds checks are straightforward.
- Integrity hashing is straightforward.
- Flush and barrier behavior are easier to reason about.
- Recovery is easier after a failed harness run.
- It avoids implementing complex metadata updates before the block path is stable.

## qcow2 Research

qcow2 remains important for compatibility and space efficiency, but should not be implemented casually. It requires correct handling for:

- Header fields.
- Cluster allocation.
- L1/L2 tables.
- Refcount blocks.
- Backing files.
- Snapshots.
- Dirty bitmaps.
- Metadata consistency after crashes.

Until that work is deliberate and heavily tested, AegisVMCore should use QEMU tools for qcow2 conversion and inspection.

## AegisSparseV0

The custom format option should be designed later around:

- Fixed magic/version header.
- Logical block size.
- Extent table.
- Metadata journal.
- Per-extent checksums.
- Snapshot lineage.
- Crash-replay records.

Do not implement AegisSparseV0 until raw disk read/write, flush, and offline snapshots are stable.

