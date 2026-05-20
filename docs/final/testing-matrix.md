# Testing Matrix

The testing matrix is organized by operating mode and subsystem. It should be run before release candidates and whenever backend routing changes.

## Operating Modes

`QEMU-only`

Stable production path. Tests focus on VM profiles, launch plan generation, disk creation, ISO boot, lifecycle controls, logs, support bundles, and recovery.

`Hybrid`

Native subsystems may shadow or replace one route at a time. Tests focus on route ownership, comparison reports, fallback behavior, and regression thresholds.

`NativeExperimental`

Research-only AegisVMCore mode. Tests focus on harness safety, driver load/unload, VM exit logging, memory mapping, virtual device experiments, and isolated Linux boot progress.

`FallbackRecovery`

Safety mode after crash loops, migration failures, disk integrity warnings, or native route failure. Tests focus on data preservation and clear user recovery actions.

## Required Coverage

| Layer | Scenario | Modes | Evidence |
| --- | --- | --- | --- |
| Core config | schema parse, migration dry run, backup restore | QEMU-only, Hybrid | config test log |
| Backend QEMU | launch preview, ISO boot, disk creation, NAT mode | QEMU-only | backend logs |
| Backend fallback | native warning disables native route | Hybrid, FallbackRecovery | migration report |
| Storage | disk path validation, snapshot safety, integrity warning | QEMU-only, Hybrid | storage diagnostics |
| Networking | NAT, host-only, isolated config validation | QEMU-only, Hybrid | network diagnostics |
| Support export | excludes disks, ISOs, secrets, tokens | QEMU-only, Hybrid | bundle manifest |
| Plugins | sensitive permissions default-deny | QEMU-only | plugin audit log |
| Release | portable artifact, manifest validation, signing checklist | QEMU-only | release report |
| AegisVMCore | driver load/unload, exit logging, crash-safe cleanup | NativeExperimental | harness logs |

## Long-Run Reliability Tests

- repeated start/stop loops
- failed ISO path recovery
- duplicate launch prevention
- QEMU crash detection
- config migration rollback
- snapshot restore safety block
- backend route fallback
- support bundle export after crash

## Promotion Rule

A subsystem can move from native experimental to hybrid only after it has comparison evidence against QEMU and a fallback path. It can move from hybrid to stable only after long-run reliability tests pass without data loss or host instability.
