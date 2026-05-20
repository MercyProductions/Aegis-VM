# Minimal Hypervisor Milestone Plan

These milestones are intentionally smaller than "boot Windows." A Windows installer path requires firmware, ACPI, timers, interrupt controllers, storage, input, display, and many device quirks. AegisVMCore should prove tiny, observable steps first.

## M0 - Research Skeleton

- Create research folder, notes, and contracts.
- Define separation from QEMU production backend.
- Identify official CPU and Windows driver references.

Exit: docs reviewed and production app still builds.

## M1 - Usermode Harness Diagnostics

- Create a harness command that reports OS version, CPU vendor, CPUID virtualization bits, Hyper-V/VBS indicators, admin status, and WDK availability.
- No driver code yet.

Exit: diagnostics run without elevation and produce JSON Lines output.

## M2 - Empty Driver Skeleton

- Add a WDK driver that creates a device object and supports `GET_VERSION`.
- Test sign for development only.
- Load/unload repeatedly on a dedicated test host.

Exit: 20 repeated load/unload cycles without leaks or stale handles.

## M3 - Capability Probe

- Implement CPUID and MSR capability checks in the driver.
- Report VMX/SVM availability, lock bits, EPT/NPT support, MSR bitmap support, and required control masks.
- Do not execute VMXON, VMRUN, or guest entry yet.

Exit: capability report matches usermode CPUID baseline and fails gracefully when unavailable.

## M4 - Per-Core Virtualization Enable/Disable

- On Intel, allocate VMXON regions and perform controlled VMXON/VMXOFF per processor.
- On AMD, validate SVM enable prerequisites and safe host save area handling.
- No guest execution.

Exit: enable/disable can run repeatedly with crash-safe teardown.

## M5 - VMCS/VMCB Initialization

- Allocate one VM context and one vCPU context.
- Initialize host state, guest state, control fields, MSR bitmaps, I/O bitmaps, and nested page table roots.
- Tear down without launching.

Exit: validation catches missing fields before guest entry.

## M6 - Tiny Guest Payload

- Create a tiny guest physical memory region.
- Execute a simple payload that exits through HLT or I/O.
- Log entry/exit timestamps, reason, guest RIP, and key registers.

Exit: one vCPU can enter and exit predictably.

## M7 - Exit Dispatcher

- Handle CPUID, RDMSR, WRMSR, I/O port, HLT, EPT/NPT violation, interrupt-window, shutdown, and triple-fault exits.
- Add structured exit counters and failure classification.

Exit: exit matrix can be replayed by harness tests.

## M8 - Minimal Device Model

- Add serial debug port, minimal timer strategy, basic interrupt injection, and MMIO trap plumbing.
- Keep devices in usermode unless a kernel fast path is necessary.

Exit: tiny payload can interact with a small emulated platform surface.

## M9 - UEFI Feasibility

- Study OVMF/EDK2 boot requirements.
- Build enough memory map, ACPI, APIC/timer, display, storage, and input scaffolding to attempt firmware entry.
- Treat this as a research gate, not a user feature.

Exit: firmware reaches a known checkpoint with logs, or produces a precise missing-device list.

## M10 - Minimal Linux Direct Boot

- Load a tiny Linux `bzImage`.
- Place an optional initramfs.
- Populate Linux boot protocol handoff state.
- Emulate serial output first.
- Add minimal timer and interrupt behavior only as needed.

Exit: Linux prints serial console output, or the boot run produces a precise missing-device/failure report.

## M11 - Minimal Virtual Hardware Layer

- Add a virtual motherboard model.
- Add PIO/MMIO device registry.
- Stabilize COM1 serial capture.
- Plan PIT, PIC, APIC, ACPI, PCI, and early block devices.
- Add device event logging and smoke tests.

Exit: Linux boot experiments have deterministic device routing, panic capture, and no unexplained unhandled device accesses for the supported surface.

## M12 - Storage Persistence

- Add raw disk image creation.
- Add aligned block reads and writes.
- Add flush and barrier semantics.
- Add integrity hashing.
- Add snapshot metadata and offline restore planning.
- Keep qcow2/custom sparse formats as research targets.

Exit: a storage smoke test can create a disk, write, flush, read back, hash, and generate snapshot metadata with restore safety gates.

## M13 - Controlled Networking

- Add virtual NIC model.
- Add TX/RX packet queues.
- Add NAT, host-only, and isolated lab policy.
- Add DHCP and DNS forwarding plans.
- Add port forwarding rules.
- Add network diagnostics and smoke tests.

Exit: a networking smoke test can prove queue ordering, egress policy, port-forward conflict detection, and health checks before real guest packet handling.

## M14 - Guest Tools and Integration Services

- Add a lightweight Linux guest agent plan.
- Add host/guest protocol envelopes.
- Add heartbeat, guest info, time sync, graceful shutdown/reboot, clipboard, and shared folder policy.
- Add guest tools schema, sample config, telemetry events, and smoke tests.
- Keep the layer disabled by default and separate from production VM launch.

Exit: a guest tools smoke test can prove sequence handling, heartbeat health, guest info reporting, shutdown ack modeling, shared folder path rejection, and clipboard size enforcement before a real guest package exists.

## M15 - Windows Guest Compatibility

- Add Windows guest target ordering.
- Add UEFI/OVMF config planning.
- Add ACPI table validation plan.
- Add interrupt and timer compatibility plan.
- Add storage, network, and display fallback plans.
- Add Hyper-V enlightenment gates.
- Add boot logging and bugcheck capture strategy.
- Add Windows guest schema, sample config, telemetry events, and smoke tests.

Exit: a Windows compatibility smoke test can prove the boot path is planned around observable UEFI, ACPI, device, boot-stage, and failure-capture signals before a real Windows boot attempt.

## M16 - Display Pipeline and Console

- Add virtual display adapter fallback design.
- Add framebuffer memory model.
- Add dirty rectangle tracking.
- Add host rendering pipeline plan.
- Add input capture and injection model.
- Add resize protocol.
- Add fallback serial/debug console.
- Add display metrics and diagnostics.
- Add display schema, sample config, telemetry events, and smoke tests.

Exit: a display smoke test can prove framebuffer sizing, dirty rectangle clipping, input ordering, resize validation, fallback console availability, and metrics before real guest display wiring.

## M17 - Performance and Reliability

- Add profiler architecture.
- Add VM exit analytics.
- Add host resource and guest resource report models.
- Add disk/network/display latency tracking.
- Add stress-test suite definitions.
- Add crash recovery flow.
- Add leak detection rules.
- Add watchdog rules.
- Add automated reliability reports.
- Add reliability schema, sample config, telemetry events, and smoke tests.

Exit: a reliability smoke test can prove exit aggregation, memory growth checks, latency coverage, watchdog evaluation, crash report required fields, and stress-suite coverage before destructive long-run tests exist.

## M18 - Backend Adapter Dry Run

- Implement an experimental adapter that can validate environment and build launch plans.
- Do not make it the default backend.
- Do not expose it to normal VM creation until M6 or later is stable.

Exit: app can show AegisVMCore as "experimental unavailable" or "experimental diagnostics only" without launching production VMs.
