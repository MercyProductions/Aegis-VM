# AegisVMCore Research Roadmap

AegisVMCore should start as a disciplined research program, not as a rushed hypervisor implementation. The first job is to prove host capability detection, driver lifecycle safety, state modeling, telemetry, and failure containment.

## Research Principles

- Keep the production VM manager stable and QEMU-backed while research progresses.
- Treat kernel code as hazardous until the load/unload path is boring and repeatable.
- Validate every hardware feature at runtime. Never assume VT-x, AMD-V, EPT, NPT, unrestricted guest, or interrupt virtualization is available.
- Prefer small boot payloads before trying UEFI or Windows guests.
- Design observability from day one: every VM entry, exit, fault, teardown, and allocation should be traceable.

## Research Tracks

| Track | Goal | First output |
| --- | --- | --- |
| CPU virtualization | Understand VMX/SVM init, host state, guest state, exit controls, and nested paging | Capability matrix and init checklist |
| Windows driver | Define WDK/KMDF or WDM structure, signing, IOCTL surface, and crash-safe unload | Driver requirements notes |
| Usermode controller | Own policy, VM descriptions, memory layout, telemetry export, and adapter integration | Controller design |
| Memory virtualization | Model guest physical memory, MMIO holes, EPT/NPT maps, dirty tracking, and teardown | Memory map design |
| vCPU lifecycle | Define per-vCPU state, run loop, exit dispatcher, pause/stop semantics, and scheduling | vCPU state machine |
| Exit handling | Prioritize CPUID, MSR, I/O port, HLT, EPT/NPT violation, interrupts, and triple fault | Exit handling table |
| UEFI/device model | Identify the smallest platform surface needed for firmware and installers | Device dependency list |
| Minimal Linux boot | Direct-boot a tiny `bzImage` and initramfs through serial output first | Linux boot plan and serial diagnostics |
| Minimal virtual hardware | Make serial, timer, interrupts, ACPI, PCI, and early block behavior predictable | Virtual motherboard plan and smoke tests |
| Storage persistence | Add raw disk I/O, flush semantics, integrity, and offline snapshot metadata | Storage smoke test and snapshot restore plan |
| Controlled networking | Add virtual NIC, packet queues, NAT, host-only, isolated lab policy, and diagnostics | Network smoke test and mode plan |
| Guest tools | Add Linux guest agent protocol, heartbeat, guest info, time sync, graceful power, clipboard, and shared folders | Guest tools smoke test and security policy |
| Windows guest compatibility | Prepare UEFI, ACPI, APIC/timer, storage, network, display, boot diagnostics, and bugcheck capture for Windows | Windows compatibility smoke test |
| Display console | Add framebuffer, host rendering, input capture, resize, fallback console, and display metrics | Display console smoke test |
| Reliability | Add profiler, VM-exit analytics, resource snapshots, latency tracking, watchdogs, crash reports, leak detection, and stress definitions | Reliability smoke test and report format |
| Safety harness | Test capability checks, driver load/unload, VMXON/SVM enable, and tiny guest execution | Harness levels |
| Integration adapter | Prepare a future `AegisVMCoreBackendAdapter` behind the existing backend abstraction | Adapter contract draft |

## Research Sequence

1. Documentation and contracts only.
2. Usermode harness for host diagnostics and environment checks.
3. Empty signed driver skeleton that loads and unloads cleanly.
4. Driver IOCTL for version, build metadata, and capability reporting.
5. Per-core virtualization enable/disable experiments with no guest run.
6. VMCS/VMCB allocation and validation with immediate teardown.
7. EPT/NPT identity map for a tiny fixed memory region.
8. One vCPU executing a tiny halt-loop payload.
9. Exit dispatcher for CPUID, HLT, MSR, I/O port, and memory access exits.
10. Direct Linux `bzImage` boot research with serial console output.
11. Minimal virtual hardware layer for serial, timers, interrupts, ACPI, PCI, and early block research.
12. Storage persistence layer for raw disk I/O, snapshot metadata, and offline restore planning.
13. Controlled networking layer for virtual NICs, NAT, host-only, isolated labs, DHCP, DNS, and port forwarding.
14. Guest tools research for heartbeat, guest info, time sync, graceful power, text clipboard, and safe shared folders.
15. Windows guest compatibility research for UEFI, ACPI, interrupts, timers, fallback devices, boot diagnostics, and BSOD capture.
16. Display console research for framebuffer output, host rendering, input capture, resize, fallback console, and metrics.
17. Reliability research for performance profiles, long-run stress plans, watchdogs, crash reports, and leak detection.
18. UEFI feasibility study using OVMF/EDK2 and a minimal emulated chipset model.
19. Dry-run backend adapter integration that can validate environment and build a launch plan, but not boot production VMs.

## Research Outputs

- A hardware capability report that distinguishes Intel VMX, AMD SVM, EPT/NPT, APIC virtualization, MSR bitmap support, and unrestricted guest support.
- A driver lifecycle report showing repeated load/unload cycles without leaks, stale threads, or locked processors.
- A tiny guest execution trace with full VM entry and exit logs.
- A minimal Linux boot trace showing serial output or a precise missing-device failure.
- A minimal virtual hardware trace showing deterministic device routing and diagnostics.
- A storage smoke trace showing raw disk read/write/flush, integrity metadata, and snapshot metadata.
- A networking smoke trace showing queue behavior, mode policy, health checks, and packet events.
- A guest tools smoke trace showing protocol sequencing, heartbeat health, guest info, policy rejections, and command acks.
- A Windows compatibility smoke trace showing UEFI path, ACPI table coverage, fallback devices, boot logging, and bugcheck capture readiness.
- A display smoke trace showing framebuffer validation, dirty rectangles, input ordering, resize handling, fallback console availability, and metrics.
- A reliability smoke trace showing exit analytics, resource tracking, latency coverage, watchdog evaluation, crash report fields, and stress-suite coverage.
- A clear decision on whether a production AegisVMCore backend should be raw VMX/SVM, WHPX-assisted, or a hybrid with a kernel device model.
