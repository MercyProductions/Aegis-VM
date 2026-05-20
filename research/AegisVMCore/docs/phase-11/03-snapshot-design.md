# Snapshot Design

Phase 11 snapshots are offline-first and disk-focused.

## Metadata

Snapshot metadata records:

- Snapshot ID.
- VM ID.
- Disk ID.
- Name and notes.
- Creation timestamp.
- Snapshot mode.
- Parent snapshot ID.
- Disk path.
- Virtual size.
- Actual size.
- Disk SHA-256.
- Tags for format, cache policy, and phase.

## Modes

- `MetadataOnly`: useful for planning and smoke tests.
- `FullCopy`: first safe restore implementation.
- `FutureCopyOnWrite`: future overlay chain with explicit metadata.

## Restore Flow

1. Validate VM stopped.
2. Validate snapshot metadata.
3. Flush and close disk.
4. Create safety backup.
5. Restore disk state.
6. Validate restored integrity.
7. Reattach disk.

## Safety Rules

- Never restore while a storage queue has pending writes.
- Never replace the current disk without a safety backup.
- Never reattach a restored disk until integrity validation passes.
- Keep the VM stopped on restore failure.

