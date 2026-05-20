# Phase 5 - AegisVMCore Research Layer

Phase 5 creates a separate research module for a future custom virtualization engine while preserving the working QEMU-backed VM manager.

## Decision

AegisVMCore is experimental only. It does not replace QEMU, does not load a driver from the desktop app, and is not referenced by the production solution.

## Deliverables

- Research roadmap.
- Folder structure.
- Windows driver notes.
- Driver/usermode boundary design.
- Safe test harness plan.
- Minimal hypervisor milestone plan.
- Future backend adapter contract.
- Driver IOCTL contract draft.
- Telemetry event draft.
- Risks, limitations, and explicit non-goals.

## Research Root

```text
research/AegisVMCore/
```

Start here:

- [AegisVMCore README](../research/AegisVMCore/README.md)
- [Research Roadmap](../research/AegisVMCore/docs/research-roadmap.md)
- [Driver/Usermode Boundary](../research/AegisVMCore/docs/driver-usermode-boundary.md)
- [Safe Test Harness Plan](../research/AegisVMCore/docs/test-harness-plan.md)
- [Minimal Hypervisor Milestones](../research/AegisVMCore/docs/minimal-hypervisor-milestones.md)

## Production Safety

- QEMU remains the default real backend.
- Existing VM profiles, disks, runtime folders, and UI paths remain unchanged.
- AegisVMCore cannot start production VMs in Phase 5.
- Any future integration must go through the backend adapter abstraction.

## Next Implementation Gate

The next coding step is a research-only usermode harness that can run diagnostics and write structured logs without touching kernel state.

