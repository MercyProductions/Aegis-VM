# Config Schema Updates

Phase 11 adds:

- `specs/aegisvmcore-storage.schema.json`
- `experiments/storage.sample.json`

## Schema Areas

- VM ID.
- Storage controller model.
- Queue depth.
- Queue policy.
- Disk list.
- Disk format.
- Virtual size.
- Logical block size.
- Access mode.
- Cache policy.
- Snapshot mode.
- Snapshot metadata path.
- Offline restore requirement.

## Current Allowed Formats

- `raw`
- `qcow2`
- `aegisSparseV0`

Only raw is executable in the harness.

