# Config Schema Updates

Phase 14 adds:

- `specs/aegisvmcore-windows-guest.schema.json`
- `experiments/windows-guest.sample.json`

Root fields:

- `schemaVersion`
- `vmId`
- `targetGuest`
- `uefi`
- `acpi`
- `interruptsAndTimers`
- `storage`
- `network`
- `display`
- `bootDiagnostics`
- `failureCapture`

This schema is research-only. It should not be required by the production QEMU-backed VM profiles.
