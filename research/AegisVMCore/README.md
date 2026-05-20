# AegisVMCore Research Module

AegisVMCore is the experimental research lane for a future native Aegis virtualization engine. It is intentionally separate from the production VM manager and the current QEMU backend.

The current desktop app must continue to run through the backend abstraction and QEMU adapter. Nothing in this folder is referenced by `AegisVM.slnx`, no driver is loaded by the app, and no production code depends on these notes or future experiments.

## Purpose

- Study Intel VT-x and AMD-V requirements before writing kernel code.
- Define the Windows driver and usermode controller boundary.
- Design a safe harness for capability probing, driver load/unload testing, and later tiny guest execution.
- Prepare a future backend adapter shape without replacing the QEMU backend.
- Capture risks, milestone gates, and what should stay out of scope until the research proves itself.

## Separation Rules

- QEMU remains the working backend for real VM launches.
- AegisVMCore is experimental only until it passes explicit safety gates.
- Research projects live under `research/AegisVMCore` and are not added to the main solution by default.
- The desktop app can eventually discover an AegisVMCore backend through the same adapter interface, but only after the driver and controller are stable.
- Driver experiments must run on a dedicated test machine or disposable Windows test VM with kernel debugging prepared.

## Document Map

- [Phase 6 Minimal Hypervisor Prototype](../docs/11-phase-6-minimal-hypervisor-prototype.md)
- [Phase 7 Minimal Guest Execution Lab](../docs/12-phase-7-minimal-guest-execution-lab.md)
- [Phase 8 Firmware Boot Research](../docs/13-phase-8-firmware-boot-research.md)
- [Phase 9 Minimal Linux Boot Prototype](../docs/14-phase-9-minimal-linux-boot-prototype.md)
- [Phase 10 Minimal Virtual Hardware Layer](../docs/15-phase-10-minimal-virtual-hardware-layer.md)
- [Phase 11 Storage, Snapshots, and Basic VM Persistence](../docs/16-phase-11-storage-snapshots-persistence.md)
- [Phase 12 Basic Networking and Controlled VM Connectivity](../docs/17-phase-12-basic-networking-connectivity.md)
- [Phase 13 Guest Tools, Integration Services, and QoL](../docs/18-phase-13-guest-tools-integration-services.md)
- [Phase 14 Windows Guest Support Research](../docs/19-phase-14-windows-guest-support.md)
- [Phase 15 Display Pipeline and Console Experience](../docs/20-phase-15-display-pipeline-console.md)
- [Phase 16 Performance, Stability, and Reliability](../docs/21-phase-16-performance-stability-reliability.md)
- [Research Roadmap](docs/research-roadmap.md)
- [Folder Structure](docs/folder-structure.md)
- [Driver/Usermode Boundary](docs/driver-usermode-boundary.md)
- [Test Harness Plan](docs/test-harness-plan.md)
- [Minimal Hypervisor Milestones](docs/minimal-hypervisor-milestones.md)
- [Risks and Limitations](docs/risks-limitations.md)
- [What Not To Build Yet](docs/not-yet.md)
- [Exact Next Coding Tasks](docs/next-coding-tasks.md)
- [Official Sources](docs/sources.md)

Concept notes:

- [VT-x, AMD-V, VMCS, and VMCB Notes](docs/concepts/vmx-svm-notes.md)
- [Memory Virtualization](docs/concepts/memory-virtualization.md)
- [vCPU and VM-Exit Lifecycle](docs/concepts/vcpu-exit-lifecycle.md)
- [Device Emulation and UEFI](docs/concepts/device-emulation-uefi.md)

Driver notes:

- [Windows Driver Requirements](docs/driver/windows-driver-requirements.md)
- [Crash-Safe Unload Behavior](docs/driver/crash-safe-unload.md)

Specs:

- [Driver IOCTL Contract Draft](specs/aegisvmcore-driver-ioctl.md)
- [Future Backend Adapter Contract](specs/aegisvmcore-adapter-contract.md)
- [Telemetry Event Draft](specs/aegisvmcore-telemetry-events.md)

## Phase 5 Exit Criteria

Phase 5 is complete when AegisVMCore has a reviewed research plan, a safe test harness design, a clear driver/usermode boundary, a future backend adapter contract, and a milestone plan that does not disturb the production QEMU-backed app.

## Phase 6 Prototype

Phase 6 adds a research-only .NET controller and harness plus a WDK driver skeleton. The harness can run diagnostics, write logs, query a loaded driver, and perform an explicitly-confirmed signed-driver load/unload loop. VMX/SVM initialization remains behind a compile-time gate until a dedicated debugger-attached test host is ready.

## Phase 7 Guest Execution Lab

Phase 7 adds the tiny guest lab: guest memory allocation, one vCPU, guest code loading, register snapshots, exit reason modeling, and safe cleanup. Real guest entry remains gated; the default skeleton build reports `UnsafeGateClosed`.

## Phase 8 Firmware Boot Research

Phase 8 adds firmware planning without OS boot: OVMF/UEFI loading design, guest memory map, virtual motherboard requirements, ACPI/APIC/timer notes, firmware config schema, boot event logging, and safe harness commands.

## Phase 9 Minimal Linux Boot Prototype

Phase 9 adds the direct Linux boot path design: `bzImage` inspection, initramfs placement, Linux boot protocol memory layout, serial console capture, boot diagnostics, and safe harness commands. It remains experimental and separate from the QEMU-backed production app.

## Phase 10 Minimal Virtual Hardware Layer

Phase 10 adds the virtual hardware research model: virtual motherboard, device registry, PIO/MMIO routing, COM1 serial harness, panic capture, timer/interrupt/ACPI/PCI/block plans, virtio research, device logs, and smoke tests.

## Phase 11 Storage, Snapshots, and Basic VM Persistence

Phase 11 adds the storage research model: raw disk image manager, block read/write/flush/barrier handling, storage controller planning, integrity checks, snapshot metadata, restore flow planning, storage diagnostics, and harness smoke tests.

## Phase 12 Basic Networking and Controlled VM Connectivity

Phase 12 adds the networking research model: virtual NIC abstraction, packet queues, NAT/host-only/isolated mode policy, DHCP and DNS plans, port forwarding, health checks, packet logs, UI settings plan, schema/config, and harness smoke tests.

## Phase 13 Guest Tools, Integration Services, and QoL

Phase 13 adds the guest tools research model: lightweight Linux guest agent architecture, host/guest protocol, heartbeat, guest info, time sync, graceful power commands, shared folder and clipboard policy, guest tools schema/config, UI integration notes, telemetry events, and harness smoke tests.

## Phase 14 Windows Guest Support Research

Phase 14 adds the Windows guest compatibility research model: Windows target order, UEFI/OVMF plan, ACPI table validation, interrupt/timer compatibility, storage/network/display fallback plans, Hyper-V enlightenment gates, boot logging, BSOD/failure capture, schema/config, telemetry events, and harness smoke tests.

## Phase 15 Display Pipeline and Console Experience

Phase 15 adds the display console research model: virtual display adapter fallback planning, framebuffer memory model, dirty rectangles, host rendering pipeline, input capture and injection, resize protocol, fallback serial console, performance metrics, schema/config, telemetry events, and harness smoke tests.

## Phase 16 Performance, Stability, and Reliability

Phase 16 adds the reliability research model: profiler planning, VM exit analytics, host resource snapshots, guest resource reports, latency samples, stress-test definitions, watchdogs, crash recovery, leak detection, automated reports, schema/config, telemetry events, and harness smoke tests.
