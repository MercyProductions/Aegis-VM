# Phase 19 Backend Independence and Gradual Migration Away From QEMU Reliance

Phase 19 begins the careful move from a QEMU-backed app toward native AegisVMCore-backed subsystems. It does not replace QEMU wholesale. QEMU remains the reference backend, compatibility baseline, and recovery path while individual subsystems move through contract, shadow, canary, hybrid, and native-primary stages.

## Success Condition

Specific VM subsystems can run through native AegisVMCore or Aegis host components while QEMU-backed behavior remains available for fallback when instability, regression, missing capability, or user rollback occurs.

## Operating Modes

```text
QEMU-only
  all execution and VM-visible devices remain QEMU-owned

Hybrid
  selected native subsystems run in shadow or active mode
  QEMU remains fallback and often still owns guest execution

Native experimental
  native subsystems own VM behavior for test profiles only
  must be opt-in, isolated, and backed by fallback recovery

Fallback recovery
  native routes are disabled and the VM returns to known QEMU-safe behavior
```

Mode promotion is blocked unless fallback routes, compatibility checks, and regression gates pass.

## Hybrid Backend Architecture

```text
VM profile
  -> backend migration router
  -> subsystem route table
       lifecycle       -> native shadow / QEMU fallback
       memory          -> native shadow / QEMU fallback
       storage         -> native metadata / QEMU IO fallback
       networking      -> native policy / QEMU NAT fallback
       device model    -> native registry / QEMU device fallback
       CPU execution   -> QEMU primary until AegisVMCore is ready
  -> compatibility suite
  -> regression detector
  -> mode promotion or fallback recovery
```

The route table is the key contract. The UI and VM manager should not special-case QEMU. They should ask which provider owns each subsystem for the selected mode.

## Subsystem Replacement Order

1. Telemetry and regression evidence.
2. Native lifecycle controller.
3. Native memory map validator.
4. Native storage metadata and snapshot manifests.
5. Native networking policy and diagnostics.
6. Native device registry and PIO/MMIO contracts.
7. Native framebuffer/display fallback.
8. Native CPU virtualization through AegisVMCore.

CPU virtualization is last because it has the highest blast radius. Native storage writes are also gated because data integrity matters more than speed.

## Native VM Lifecycle Controller

Responsibilities:

- own VM state transitions.
- prevent duplicate launches.
- classify start failures and crashes.
- coordinate fallback recovery.
- persist state before invoking backend operations.

Initial lifecycle work should shadow QEMU:

- QEMU still launches the VM.
- Aegis records intended state transitions.
- Aegis compares intended state to observed backend state.
- mismatch creates a regression finding.

## Native Memory Manager

Initial scope:

- define guest physical memory regions.
- validate alignment and overlap.
- validate firmware, MMIO, framebuffer, and RAM windows.
- compare native memory map to QEMU launch plan.

Not yet:

- native production guest memory ownership.
- live guest memory migration.
- unrestricted memory inspection in production UX.

## Native Device Manager

Initial scope:

- device registry.
- PIO/MMIO route table.
- interrupt contract.
- device capability IDs.
- QEMU compatibility target mapping.

Devices should reach contract and shadow stages before handling guest-visible IO.

## Native Storage Pipeline

Initial scope:

- disk catalog.
- disk metadata validation.
- snapshot manifest ownership.
- integrity checks.
- restore safety policy.

Native storage must not write to a disk while QEMU owns active IO for that disk. The first native write path should use isolated test disks only.

## Native Networking Pipeline

Initial scope:

- NAT, host-only, and isolated lab policy models.
- port forwarding validation.
- packet event schema.
- DHCP/DNS diagnostics plan.

Native packet forwarding should stay off until policy, routing, and packet queue tests pass.

## Backend Comparison Architecture

Comparison reports should run the same VM profile through multiple modes:

- QEMU-only baseline.
- hybrid shadow mode.
- hybrid active mode for one subsystem.
- native experimental mode for isolated test profiles only.

Metrics:

- boot time delta.
- launch config parity.
- crash rate per 100 runs.
- disk latency delta.
- network readiness delta.
- snapshot restore outcome.
- log/error difference.

Reports should show whether a subsystem is ready to move forward, stay in shadow mode, or roll back.

## Compatibility Checklist

Before promoting a subsystem:

- QEMU-only mode still works.
- fallback route exists.
- VM profile loads unchanged.
- launch preview remains explainable.
- diagnostics know which subsystem owns behavior.
- support bundle records route ownership.
- regression report is clean.
- user can manually force fallback.

Before native CPU execution:

- AegisVMCore tiny guest execution is stable.
- Linux serial boot path is stable.
- crash-safe driver unload is proven.
- VM exit analytics are available.
- memory map validation is complete.
- device model has serial, timer, interrupt, block, and NIC readiness.

## Testing Framework

Test suites:

- backend route schema validation.
- QEMU-only launch parity.
- hybrid lifecycle shadow test.
- memory map parity test.
- storage metadata parity test.
- networking policy parity test.
- device registry contract test.
- fallback recovery test.
- regression threshold test.
- support bundle route ownership test.

The comparison suite should generate a report with capability matrix, launch parity, performance delta, failure comparison, and fallback events.

## Regression Detection System

Blockers:

- native or hybrid route has no fallback.
- disk integrity check fails.
- crash loop occurs.
- native write path touches QEMU-owned active disk.
- native CPU execution exits unsafely.

Warnings:

- boot time delta exceeds threshold.
- disk latency delta exceeds threshold.
- packet drop rate exceeds threshold.
- launch config diff is unexplained.

Actions:

- block mode promotion.
- disable native route.
- switch VM to fallback recovery.
- require support bundle before retry.

## Coding Order

1. Add backend migration plan, schema, and sample.
2. Add route ownership to diagnostics and support bundles.
3. Add lifecycle shadow controller.
4. Add memory map parity validator.
5. Add storage metadata parity validator.
6. Add networking policy parity validator.
7. Add device registry contract tests.
8. Add backend comparison reports.
9. Add fallback recovery UI.
10. Enable one native subsystem at a time behind feature flags.
11. Keep CPU virtualization experimental until AegisVMCore boot reliability is proven.

## Known Blockers

- AegisVMCore does not boot production guests yet.
- Native CPU execution is still research-gated.
- Native device model is not handling guest-visible IO in production.
- Native storage must prove exclusive disk ownership before writes.
- Native networking needs packet bridge implementation and policy tests.
- Hybrid mode needs UI clarity so users understand what is experimental.
