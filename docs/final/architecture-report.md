# Final Architecture Report

This report consolidates the AegisVM platform after the first twenty phases. The most important architectural decision remains unchanged: the production app is a backend-agnostic VM workstation, not a direct custom hypervisor launcher.

## Layer Model

```text
Desktop UI
  |
Host orchestration and policy services
  |
Backend-neutral lifecycle, storage, networking, telemetry, and plugin contracts
  |
Backend adapters
  |-- QEMU production baseline
  |-- Hybrid/native experimental routes
  |-- Future AegisVMCore adapter
  |
Research-only AegisVMCore driver and controller
```

## Production Baseline

QEMU remains the stable backend. The platform owns VM profiles, launch plans, config validation, logs, support evidence, release/product policy, backend comparison reports, and fallback decisions.

This is intentional. AegisVM should first be a reliable workstation around a proven backend, then replace isolated subsystems only when comparison data proves they are safer or better.

## AegisVMCore Boundary

AegisVMCore remains isolated under `research/AegisVMCore`. It is not a production dependency and must not be installed by the normal app installer.

Native work is allowed only through:

- explicit experimental profiles
- feature flags
- backend migration gates
- driver safety checks
- fallback recovery paths
- separate logs and diagnostics

## Refactoring Rules

Future cleanup should follow these rules:

- UI must depend on host/controller APIs, not backend implementation details.
- Backend adapters must produce explainable launch plans and structured logs.
- Disk writes must have one active owner at a time.
- Snapshot restore must be blocked while a VM is running unless a future live snapshot path is explicitly proven.
- Plugin calls must go through a permission evaluator.
- Driver operations must go through an explicit broker and never through ad hoc process calls.

## Consolidated Source Areas

- `src/aegisvm-core`: shared domain types and contracts.
- `src/aegisvm-backends`: concrete backend adapters.
- `src/aegisvm-host`: orchestration, policy, release, migration, productization, and consolidation services.
- `src/aegisvm-ui`: desktop workflows and visualization.
- `docs/specs`: JSON contracts.
- `docs/final`: release, security, plugin, testing, maintenance, and roadmap policies.
- `tools/consolidation`: automated checks for Phase 20 artifacts.

## Architecture Risks

- Native backend experiments can leak into production if feature gates are bypassed.
- Plugin loading can become unsafe if permission enforcement is added after ecosystem growth instead of before it.
- Storage corruption risk increases if QEMU and native storage paths both write to active disks.
- Driver code has a much higher blast radius than the desktop app and must keep a slower release path.

## Current Verdict

The platform is structurally sound for a QEMU-backed workstation and staged native research. It is not yet ready to ship a native hypervisor backend as a production feature.
