# Virtualization Primer

This document explains the core mechanics behind a modern VM platform and frames the design choices for Aegis VM.

## 1. Virtualization Architecture

A virtualization platform has several layers:

- Host hardware: CPU, memory, interrupt controllers, storage, network, GPU, USB, firmware, and platform devices.
- Hypervisor backend: the privileged layer that makes guest CPU execution possible and isolates guest memory.
- VMM: the virtual machine monitor that creates the virtual hardware environment and handles operations that cannot run directly.
- Device model: emulated or paravirtual devices exposed to the guest.
- Control plane: VM configuration, lifecycle, snapshots, resource policy, and management APIs.
- Data plane: hot paths for vCPU execution, memory mapping, disk I/O, network I/O, timers, and display updates.
- User experience: desktop dashboard, VM console, graphs, logs, diagnostics, and snapshot UI.

The CPU can run most guest instructions directly. When the guest touches privileged state, MMIO, PIO, invalid memory mappings, control registers, CPUID, MSRs, interrupts, or hypercalls, control returns to the VMM. That transition is a VM exit.

## 2. Type-1 vs Type-2 Hypervisors

Type-1 hypervisors run directly on hardware. Examples include Hyper-V, VMware ESXi, Xen, and many embedded hypervisors. A Type-1 hypervisor owns CPU virtualization, memory isolation, interrupt routing, and low-level platform control. It often uses a management partition or control domain for drivers and VM management.

Type-2 hypervisors run as applications on a host OS. Examples include VirtualBox and VMware Workstation in their desktop form. Modern Type-2 products still use kernel drivers or host hypervisor APIs because CPU virtualization requires privileged support.

The old distinction can blur. On Windows 11, WHP lets a user-mode VMM create and run VMs through Hyper-V. The product feels like Type-2, but the CPU virtualization layer is the Windows Type-1 hypervisor.

## 3. Best Architecture for This Project

Aegis should start as a hosted VMM with a WHP backend.

Reasons:

- Windows 11 is the initial host target.
- It avoids fighting Hyper-V, VBS, WSL2, and Windows security policy.
- It allows most of the product to live in user mode, where crashes are diagnosable and recoverable.
- It keeps kernel code limited to areas that truly need it, such as future network filter support or passthrough support.
- It lets the team build the hard differentiators first: device quality, observability, storage reliability, UX, and lifecycle.

A pure Type-1 hypervisor can be a later research backend after the VMM, device model, storage, networking, and UI are mature.

## 4. How Major Hypervisors Differ Internally

Hyper-V:

- Type-1 hypervisor architecture.
- Windows runs in the root partition, which owns physical devices and exposes services to child partitions.
- Uses synthetic devices over VMBus for high-performance enlightened guests.
- The Windows Hypervisor Platform exposes APIs for third-party user-mode VMMs.

VMware:

- ESXi is Type-1 and owns the full host platform.
- Workstation/Fusion are hosted desktop products with a mature VMM, device model, virtual disks, snapshots, and UI.
- Historically VMware invested deeply in binary translation, shadow paging, then hardware virtualization, device virtualization, and high-performance virtual disks.
- VMware's commercial strength is decades of compatibility engineering and device correctness.

KVM:

- KVM is a Linux kernel virtualization facility.
- Each VM is represented through Linux process and file descriptor abstractions, while QEMU or another user-space VMM usually provides the device model.
- KVM handles privileged CPU and memory virtualization; user space handles most devices.
- This split is similar in spirit to the Aegis WHP design: kernel/hypervisor backend below, custom VMM above.

Xen:

- Type-1 bare-metal hypervisor.
- Uses a privileged control domain, commonly called dom0, for management and hardware access.
- Supports paravirtualized and hardware-assisted guests.
- Strong isolation model and mature server/embedded use cases.

VirtualBox:

- Hosted desktop virtualization product.
- Uses a modular architecture with a VMM, pluggable device manager, page manager, time manager, service process, GUI frontends, and virtual disk formats.
- Strong cross-platform reach, but the UX and architecture carry legacy compatibility weight.

## 5. VT-x and AMD-V

Intel VT-x and AMD-V are CPU virtualization extensions. They let a hypervisor run guest kernel code with hardware support instead of relying on fragile software tricks.

Key concepts:

- Guest mode: guest code runs with restricted privileged behavior.
- Host/root mode: the hypervisor or VMM regains control after exits.
- VM control structures: hardware state that defines what runs, what traps, what features are exposed, and what state is loaded on entry/exit.
- Second-level address translation: Intel EPT and AMD NPT/RVI map guest physical addresses to host physical memory.
- Interrupt virtualization: hardware assists with interrupt delivery and APIC virtualization where available.

VT-x and AMD-V differ in detail, but both provide the same basic contract: run guest code efficiently and trap sensitive operations.

## 6. VM Exits, Hypercalls, and Scheduling

A VM exit is a transition from guest execution back to the VMM or hypervisor backend. Common reasons:

- CPUID instruction.
- I/O port access.
- MMIO access.
- MSR read/write.
- HLT or pause handling.
- Control register update.
- EPT/NPT violation.
- External interrupt.
- Triple fault or shutdown.
- Hypercall.

A hypercall is a deliberate guest-to-hypervisor call. It is common in enlightened guests and paravirtual drivers because it avoids pretending every operation is legacy hardware.

Scheduling has two layers:

- Host scheduling: Windows schedules the Aegis vCPU threads.
- VM scheduling: Aegis decides how many vCPU threads to run, how to pause/resume them, how to coordinate device work, and how to prevent one VM from starving UI or I/O.

The vCPU hot loop should be extremely small:

```text
while vm.running:
    result = backend.run_vcpu(vcpu)
    event = decode_exit(result)
    exit_dispatcher.handle(vcpu, event)
```

Performance depends on reducing exits, batching I/O, using efficient timers, avoiding unnecessary locks, and keeping device hot paths predictable.

## 7. Memory Virtualization

The guest sees guest virtual addresses and guest physical addresses. The host owns host virtual addresses and host physical memory.

Translation path:

```text
guest virtual address -> guest physical address -> host physical address
```

Without hardware support, hypervisors used shadow page tables. Modern systems use EPT or NPT for second-level translation.

Memory responsibilities:

- Allocate guest RAM in host memory.
- Map RAM into the guest physical address space.
- Reserve MMIO holes for devices.
- Track dirty pages for snapshots.
- Protect memory regions used for MMIO traps.
- Handle guest memory reads/writes for device DMA emulation.
- Support large pages when useful.
- Respect NUMA and memory pressure later.

Initial Aegis should avoid memory overcommit and ballooning. Fixed committed memory is simpler and more stable.

## 8. Device Emulation

The guest needs a believable computer:

- Firmware: UEFI, boot variables, secure boot support later.
- Platform: ACPI tables, SMBIOS, PCI root complex, interrupt controllers, timers.
- CPU-visible devices: local APIC, IOAPIC, HPET/PIT/RTC as needed.
- Storage: AHCI, NVMe, or virtio-blk style device.
- Network: emulated NIC or paravirtual NIC.
- Display: framebuffer/GOP initially, accelerated path later.
- Input: keyboard, mouse, tablet, clipboard path later.

Device emulation is driven by traps:

- PIO: guest executes in/out instructions.
- MMIO: guest reads or writes memory mapped device registers.
- DMA: device reads or writes guest memory through a controlled memory accessor.
- Interrupts: device injects MSI/MSI-X or line interrupts into the guest.

Device correctness is one of the hardest parts of virtualization. Windows guest support requires very accurate ACPI, interrupt, storage, and timing behavior.

## 9. Storage Virtualization

Storage virtualization maps a guest block device to host files or devices.

Core pieces:

- Virtual disk image format.
- Block allocator.
- Sparse file support.
- Read/write cache.
- Flush and barrier handling.
- Snapshot differencing layers.
- Compaction and trim/discard.
- Crash consistency.
- Encryption later.

Initial design:

- Use a simple raw or fixed sparse disk backend first.
- Add a custom differencing format only after block I/O correctness is proven.
- Treat guest flushes seriously. Ignoring flushes makes VMs feel fast until data corrupts.
- Keep the storage path independently testable with deterministic block tests.

## 10. Networking Virtualization

Networking modes:

- NAT: guest reaches external networks through a host NAT engine.
- Host-only: guest can talk to host and other VMs on an isolated network.
- Bridged: guest appears on the physical network.
- Internal network: VM-to-VM only.

Windows implementation options:

- User-mode NAT for MVP.
- Wintun/TAP style virtual adapter for host-only and isolated networks.
- Windows Filtering Platform for filtering, policy, and packet visibility.
- NDIS filter/miniport work only when kernel networking is unavoidable.

Networking should be observable from day one:

- Per-VM packet counters.
- Drops by reason.
- NAT table view.
- DNS/DHCP events.
- Capture hooks for debugging.

## 11. Virtual GPU Approaches

GPU virtualization ranges from simple to brutally hard:

- Emulated framebuffer: easiest, works for installers and basic desktop output.
- Paravirtual 2D/3D device: guest driver cooperates with host renderer.
- Virtio-gpu style model: common in Linux ecosystems; Windows support depends on drivers.
- API remoting: translate guest graphics commands to host DirectX or another host API.
- GPU partitioning: uses host-supported GPU virtualization features where available.
- Passthrough: assign a physical GPU or function to a VM using IOMMU support.
- SR-IOV/vGPU: hardware and vendor dependent.

Initial Aegis should use a simple framebuffer/GOP path with DirectX presentation in the host UI. GPU acceleration should wait until CPU, memory, storage, networking, and snapshots are stable.

## 12. Driver Architecture Requirements

Host-side drivers may eventually be needed for:

- Network adapter integration.
- High-performance host-only switching.
- Device passthrough.
- GPU acceleration or display capture paths.
- Low-level introspection.

Guest-side drivers may eventually be needed for:

- Paravirtual storage.
- Paravirtual networking.
- Clipboard, drag/drop, time sync, guest agent.
- Accelerated display.
- Ballooning and memory pressure coordination.

Avoid custom guest drivers for the first Windows boot. Emulate standard hardware first, then add signed paravirtual drivers for performance.

## 13. Kernel-Level Components

The MVP should keep kernel code minimal.

Likely sequence:

1. No custom kernel driver for the first QEMU/WHPX-backed VM manager.
2. Optional host network component for advanced host-only/bridged networking.
3. Optional signed guest drivers for paravirtual devices.
4. Optional host kernel component for introspection or passthrough research.

Kernel code requires WDK workflow, signing, HLK/certification planning, crash dump discipline, and a much higher correctness bar.

## 14. Security and Isolation Models

Isolation layers:

- Hypervisor-backed CPU isolation.
- Guest physical memory isolation.
- Per-VM process isolation.
- Device emulation sandboxing.
- Storage path permissions.
- Network policy and firewalling.
- Plugin capability restrictions.
- Signed updates.
- Secure logging that does not leak secrets by default.

Security posture:

- Treat the guest as hostile.
- Treat device emulation inputs as fuzzable attack surface.
- Keep plugins out of the vCPU hot path unless explicitly trusted.
- Use a broker model for privileged operations.
- Prefer user-mode failure over kernel-mode failure.
- Add fuzzing for MMIO/PIO devices.

## 15. Realistic Limitations and Engineering Challenges

The hardest problems are not drawing the UI. They are:

- Correct Windows boot platform emulation.
- APIC, ACPI, timer, sleep, reset, and interrupt correctness.
- Storage flush semantics and snapshot consistency.
- Reducing VM exits and avoiding lock contention.
- Device emulation security.
- GPU acceleration and Windows guest driver work.
- Passthrough without destabilizing the host.
- Kernel driver signing and certification.
- Debug visibility without slowing down the hot path.
- Host compatibility across OEM BIOS/UEFI settings and Windows security modes.

The practical way through is phased engineering: build a small correct core, instrument everything, boot tiny payloads first, then graduate to Windows installer support, then daily Windows desktop use.
