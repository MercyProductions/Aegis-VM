# Roadmap

## Phase 0: Research and Host Capability Probe

Goals:

- Confirm WHP availability and required Windows features.
- Probe CPU features: VT-x/AMD-V, EPT/NPT, APIC virtualization, invariant TSC, nested virtualization capability where exposed.
- Define the backend-neutral hypervisor API.
- Build the mock backend for lifecycle tests.
- Establish structured logging, trace IDs, and crash bundle format.

Deliverables:

- Host capability CLI.
- WHP smoke test.
- VM config schema draft.
- Trace event schema v0.

## Phase 1: Minimal VMM Core

Goals:

- Create WHP partition.
- Allocate and map guest memory.
- Create one vCPU.
- Run a tiny test payload.
- Decode and dispatch basic exits.
- Implement CPUID, MSR policy, PIO/MMIO dispatch, halt, reset, and shutdown handling.

Deliverables:

- `aegisvm-hv` WHP backend.
- `aegisvm-vmm` core loop.
- Exit histogram.
- Deterministic backend tests.

## Phase 2: Firmware and Platform Bring-Up

Goals:

- Integrate UEFI firmware.
- Build ACPI/SMBIOS tables.
- Implement interrupt controllers and timers.
- Add serial debug console.
- Add basic framebuffer display.

Deliverables:

- UEFI shell boot.
- Firmware log capture.
- VM console window.
- Platform device trace viewer.

## Phase 3: Windows Installer Boot Path

Goals:

- Add storage controller with inbox Windows driver support.
- Add input devices.
- Add basic network adapter or defer networking until after installer path.
- Boot Windows installer reliably.
- Capture install boot diagnostics.

Deliverables:

- Windows installer reaches UI.
- Disk install path works.
- Reset and poweroff are reliable.
- First compatibility profile for Windows guest.

## Phase 4: Usable Windows Guest MVP

Goals:

- Boot installed Windows guest.
- Add NAT networking.
- Add basic time sync.
- Add snapshot while powered off.
- Add VM dashboard and resource graphs.
- Add logs, event timeline, and crash bundles.

Deliverables:

- Create/start/stop/pause/reset VM from UI.
- Windows desktop usable through framebuffer display.
- NAT works.
- Disk-only snapshots work.

## Phase 5: Reliability and Observability

Goals:

- Add full lifecycle state machine.
- Harden storage flush and recovery.
- Add device fuzzing and fault injection.
- Add VM event tracing and device tracing.
- Add diagnostics export.

Deliverables:

- Long-run stability tests.
- Snapshot integrity tests.
- Event trace viewer.
- Performance dashboard.

## Phase 6: Performance Pass

Goals:

- Reduce VM exits.
- Optimize storage queues and block cache.
- Optimize display dirty region updates.
- Add async network I/O.
- Tune vCPU thread affinity and priorities.

Deliverables:

- Exit-rate dashboard.
- Storage latency dashboard.
- Boot-time benchmark.
- Responsiveness benchmark.

## Phase 7: Full Snapshot and Restore

Goals:

- Add memory snapshots.
- Serialize device state.
- Add snapshot timeline UI.
- Add rollback and branch handling.
- Add snapshot manifest compatibility checks.

Deliverables:

- Pause/resume full VM snapshots.
- Rollback from UI.
- Snapshot integrity scanner.

## Phase 8: Guest Tools and Paravirtual Devices

Goals:

- Add guest agent.
- Add time sync, clipboard, graceful shutdown.
- Add paravirtual storage and network drivers after signing plan is ready.
- Add improved display path.

Deliverables:

- Guest tools installer.
- Signed driver pipeline plan.
- Higher-performance storage/network prototype.

## Phase 9: Advanced GPU and Passthrough Research

Goals:

- Evaluate DirectX-backed virtual GPU designs.
- Evaluate GPU partitioning possibilities on supported hardware.
- Evaluate passthrough requirements with IOMMU.
- Define security and support boundaries.

Deliverables:

- GPU architecture decision.
- Prototype accelerated display path.
- Passthrough risk report.

## Hardest Engineering Challenges

- Windows guest platform correctness: Windows is picky about ACPI, APIC, timers, storage, power state, reset behavior, and firmware details.
- Device model security: every MMIO/PIO register is guest-controlled input.
- Snapshot correctness: vCPU, memory, devices, disks, timers, and interrupts must agree at restore time.
- Storage reliability: flush, barrier, cache, trim, and differencing bugs can corrupt guests.
- GPU acceleration: a credible Windows guest GPU path likely requires guest drivers, careful API design, and vendor/hardware constraints.
- Networking: NAT is manageable, but bridged and host-integrated networking on Windows can require driver work.
- Kernel components: signing, certification, crash safety, and host compatibility are serious product gates.
- Performance: the enemy is not just raw CPU. It is exits, lock contention, timer jitter, I/O latency, and UI stalls.

## What to Simplify Initially

- Use WHP instead of a native hypervisor.
- Use one VM per worker process.
- Use fixed committed guest memory.
- Use simple framebuffer display.
- Use emulated/inbox devices before custom guest drivers.
- Use NAT networking before bridged networking.
- Support powered-off disk snapshots before full memory snapshots.
- Avoid USB passthrough.
- Avoid GPU acceleration.
- Avoid live migration.
- Avoid memory ballooning and overcommit.
- Avoid plugin participation in the hot path.

## Realistic MVP Definition

The first impressive milestone is not feature parity with VirtualBox. It is a small, stable, transparent VM stack that can:

- Create a VM from a clean config.
- Boot UEFI.
- Boot the Windows installer.
- Install to a virtual disk.
- Boot the installed Windows guest.
- Show responsive console output.
- Provide NAT networking.
- Show resource graphs and exit/device traces.
- Stop, restart, and collect diagnostics reliably.

Once this is solid, the platform has a real foundation for snapshots, paravirtual devices, GPU work, and commercial UX polish.

