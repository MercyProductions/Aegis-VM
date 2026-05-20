# Risks and Limitations

Building a native virtualization engine on Windows is possible research work, but the risk profile is very different from a usermode QEMU backend.

## Host Hypervisor Ownership

On many Windows 11 systems, Hyper-V, Windows Hypervisor Platform, Virtualization-Based Security, Windows Sandbox, WSL2, Credential Guard, or Memory Integrity may already own the hardware virtualization layer. A raw VMX/SVM driver may be blocked or unsafe in those configurations.

Implication: AegisVMCore must detect this and fail closed. It may need to remain WHPX-assisted on normal consumer hosts.

## Kernel Stability

Incorrect VMX/SVM setup can crash the host, hang a processor, corrupt memory, or leave per-core state dirty after unload.

Implication: the first driver work must focus on load/unload, failure unwinding, and telemetry before booting anything.

## Driver Signing and Distribution

Development drivers require test signing on test machines. Public distribution requires proper Microsoft signing and likely HLK/attestation planning.

Implication: AegisVMCore cannot become a normal user-installable backend until signing, servicing, and update rollback are solved.

## Hardware Diversity

Intel and AMD differ substantially in control structures, intercepts, nested paging, APIC virtualization, MSR handling, and errata. Even CPUs from the same vendor differ by generation.

Implication: the engine needs a capability database and conservative feature negotiation.

## Device Model Complexity

Booting Windows requires much more than CPU virtualization:

- UEFI firmware path.
- ACPI tables.
- APIC and interrupt routing.
- Timers.
- Storage controller.
- Input devices.
- Display adapter.
- PCI topology.
- Firmware variables.

Implication: a tiny guest payload must come long before Windows boot attempts.

## Performance Reality

Performance depends on exit frequency, interrupt delivery, storage path, network path, memory mapping, page size strategy, CPU scheduling, and device emulation quality. A custom hypervisor can be slower than QEMU, WHPX, or Hyper-V for a long time.

Implication: performance claims need benchmark evidence, not architecture optimism.

## Security Exposure

A hypervisor driver processes untrusted guest behavior. Every VM exit, emulated device, shared memory buffer, and IOCTL is an attack surface.

Implication: fuzzing, bounds checking, privilege checks, and least-privilege usermode services are required before production.

## GPU and Passthrough Limitations

Reliable GPU acceleration and device passthrough require IOMMU support, interrupt remapping, reset handling, Windows driver coordination, and strong isolation. On consumer Windows hosts, this is a large and fragile project.

Implication: GPU acceleration and passthrough stay out of Phase 5 implementation.

