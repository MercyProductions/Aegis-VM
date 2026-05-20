# AegisVMCore Harness

The harness is the only approved way to run AegisVMCore experiments during the research phase.

Initial harness scope:

- Usermode diagnostics.
- JSON Lines log generation.
- Driver version query after a skeleton driver exists.
- Repeated load/unload tests after signing is configured.
- Capability probes before any guest execution.

The harness must not:

- Start production VMs.
- Modify QEMU profiles.
- Auto-install drivers.
- Enable test signing.
- Disable Hyper-V, VBS, Memory Integrity, or other host security settings.

See [SafeHarnessPlan.md](SafeHarnessPlan.md).

Phase 6 harness source lives under `src/AegisVMCore.Harness`.

Phase 7 adds:

- `tiny-guest-plan`
- `driver-caps`
- `driver-telemetry`
- `lab-smoke --allow-guest-run`

Phase 8 adds:

- `firmware-plan`
- `firmware-schema-check`
- `firmware-schema-check --config <path>`
- `boot-event-sample`

Phase 9 adds:

- `linux-boot-plan`
- `linux-boot-plan --config <path> --inspect-kernel`
- `linux-schema-check`
- `linux-schema-check --config <path>`
- `inspect-bzimage --kernel <path>`
- `linux-boot-event-sample`

Phase 10 adds:

- `hardware-plan`
- `hardware-schema-check`
- `hardware-schema-check --config <path>`
- `hardware-smoke`
- `device-event-sample`

Phase 11 adds:

- `storage-plan`
- `storage-schema-check`
- `storage-schema-check --config <path>`
- `storage-smoke`
- `storage-event-sample`

Phase 12 adds:

- `network-plan`
- `network-schema-check`
- `network-schema-check --config <path>`
- `network-smoke`
- `network-event-sample`

Phase 13 adds:

- `guest-tools-plan`
- `guest-tools-schema-check`
- `guest-tools-schema-check --config <path>`
- `guest-tools-smoke`
- `guest-tools-event-sample`

Phase 14 adds:

- `windows-guest-plan`
- `windows-guest-schema-check`
- `windows-guest-schema-check --config <path>`
- `windows-guest-smoke`
- `windows-guest-event-sample`

Phase 15 adds:

- `display-plan`
- `display-schema-check`
- `display-schema-check --config <path>`
- `display-smoke`
- `display-event-sample`

Phase 16 adds:

- `reliability-plan`
- `reliability-schema-check`
- `reliability-schema-check --config <path>`
- `reliability-smoke`
- `reliability-event-sample`
