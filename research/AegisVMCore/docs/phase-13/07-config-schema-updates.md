# Config Schema Updates

Phase 13 adds `specs/aegisvmcore-guest-tools.schema.json`.

Root fields:

- `schemaVersion`
- `vmId`
- `enabled`
- `agent`
- `channel`
- `heartbeat`
- `sharedFolders`
- `clipboard`
- `timeSync`
- `powerCommands`
- `security`

The schema is intentionally separate from production VM profiles. The current QEMU-backed app should not require this file.

## Sample Config

The sample config lives at:

```text
research/AegisVMCore/experiments/guest-tools.sample.json
```

It models a Linux guest with a virtio-serial channel, heartbeat, read-only shared folder, text-only clipboard, time sync, shutdown/reboot commands, and explicit security defaults.
