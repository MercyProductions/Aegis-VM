# Aegis VM Platform

Aegis VM is a ground-up virtualization platform design for a modern Windows 11 host. It should not be a thin wrapper around VirtualBox, VMware, or QEMU, but the first practical implementation should use QEMU with WHPX acceleration as the execution backend while Aegis owns the VM manager, profiles, lifecycle policy, launch plans, storage metadata, networking configuration, UI, telemetry, diagnostics, and plugin boundaries.

## Architecture Decision

Start with a Type-2 product architecture backed by QEMU on Windows, using WHPX acceleration where available. Direct WHP/native virtualization remains a later backend track, not the first product milestone.

That means:

- The Aegis process owns VM orchestration, profile/config state, launch plans, snapshots policy, storage metadata, networking configuration, logging, diagnostics, and UI.
- QEMU provides the initial VM execution, device model, firmware, and guest compatibility surface.
- WHPX/Hyper-V provides host acceleration through QEMU when available.
- The platform remains backend-agnostic, so a future native hypervisor, Linux KVM backend, or lab Type-1 backend can be added without rewriting the desktop product.

This is the most realistic path for a serious Windows desktop virtualization platform. A direct WHP VMM or pure bare-metal Type-1 hypervisor should be treated as a later research/backend track, not the first commercial MVP.

## Core Goals

- Fast VM startup and predictable responsiveness.
- Stable Windows guest support first, Linux guest support later.
- Clean module boundaries between hypervisor backend, VMM core, devices, storage, networking, UI, and observability.
- Full debug visibility: VM events, exits, device traces, storage traces, network traces, crash diagnostics, and guest-visible state.
- Modern desktop UX with a dashboard, resource graphs, VM console, snapshot timeline, logs, and diagnostics.
- Future paths for paravirtual drivers, GPU acceleration, passthrough, and native kernel components.

## Documentation Map

- [00 Architecture Decision](docs/00-architecture-decision.md)
- [01 Virtualization Primer](docs/01-virtualization-primer.md)
- [02 Platform Architecture](docs/02-platform-architecture.md)
- [03 Roadmap](docs/03-roadmap.md)
- [04 Source Layout](docs/04-source-layout.md)
- [05 References](docs/05-references.md)
- [06 Phase 1 Build Plan](docs/06-phase-1-build-plan.md)
- [07 Phase 2 QEMU Backend](docs/07-phase-2-qemu-backend.md)
- [08 Phase 3 Polish and Hardening](docs/08-phase-3-polish-hardening.md)
- [09 Phase 4 Advanced Workstation](docs/09-phase-4-advanced-workstation.md)
- [10 Phase 5 AegisVMCore Research](docs/10-phase-5-aegisvmcore-research.md)
- [11 Phase 6 Minimal Hypervisor Prototype](docs/11-phase-6-minimal-hypervisor-prototype.md)
- [12 Phase 7 Minimal Guest Execution Lab](docs/12-phase-7-minimal-guest-execution-lab.md)
- [13 Phase 8 Firmware Boot Research](docs/13-phase-8-firmware-boot-research.md)
- [14 Phase 9 Minimal Linux Boot Prototype](docs/14-phase-9-minimal-linux-boot-prototype.md)
- [15 Phase 10 Minimal Virtual Hardware Layer](docs/15-phase-10-minimal-virtual-hardware-layer.md)
- [16 Phase 11 Storage, Snapshots, and Basic VM Persistence](docs/16-phase-11-storage-snapshots-persistence.md)
- [17 Phase 12 Basic Networking and Controlled VM Connectivity](docs/17-phase-12-basic-networking-connectivity.md)
- [18 Phase 13 Guest Tools, Integration Services, and QoL](docs/18-phase-13-guest-tools-integration-services.md)
- [19 Phase 14 Windows Guest Support Research](docs/19-phase-14-windows-guest-support.md)
- [20 Phase 15 Display Pipeline and Console Experience](docs/20-phase-15-display-pipeline-console.md)
- [21 Phase 16 Performance, Stability, and Reliability](docs/21-phase-16-performance-stability-reliability.md)
- [22 Phase 17 Production Packaging and Release Readiness](docs/22-phase-17-production-packaging-release.md)
- [23 Phase 18 Product Ecosystem, Licensing, Docs, and Support](docs/23-phase-18-product-ecosystem-licensing-support.md)
- [24 Phase 19 Backend Independence and Migration](docs/24-phase-19-backend-independence-migration.md)
- [25 Phase 20 Final Consolidation, Security, and Roadmap](docs/25-phase-20-final-consolidation-security-roadmap.md)
- [26 Master Execution Plan](docs/26-master-execution-plan.md)
- [27 Critical Roadmap Audit](docs/27-critical-roadmap-audit.md)
- [28 Implementation Governance Mode](docs/28-implementation-governance.md)
- [29 MVP Task 1 Implementation](docs/29-mvp-task-1-implementation.md)
- [30 MVP Task 2 Persistent Profiles and Storage](docs/30-mvp-task-2-persistent-profiles-storage.md)
- [31 MVP Task 3 VM Creation Wizard](docs/31-mvp-task-3-vm-creation-wizard.md)
- [32 MVP Task 4 QEMU Detection and Launch Planning](docs/32-mvp-task-4-qemu-detection-launch-planning.md)
- [33 MVP Task 5 QEMU VM Boot Support](docs/33-mvp-task-5-qemu-boot-support.md)
- [34 MVP Task 6 VM Lifecycle Reliability and Diagnostics](docs/34-mvp-task-6-lifecycle-reliability-diagnostics.md)
- [35 MVP Task 7 Snapshot Foundation](docs/35-mvp-task-7-snapshot-foundation.md)
- [36 MVP Task 8 Virtual Disk Manager](docs/36-mvp-task-8-virtual-disk-manager.md)
- [37 MVP Task 9 Console and Display Experience](docs/37-mvp-task-9-console-display-experience.md)
- [38 MVP Task 10 Final Polish and Release Candidate Cleanup](docs/38-mvp-task-10-final-polish-release-candidate.md)
- [39 Beta Task 1 Usability and Setup Refinement](docs/39-beta-task-1-usability-setup-refinement.md)
- [40 Beta Task 2 Stronger Snapshot and Restore Support](docs/40-beta-task-2-stronger-snapshots.md)
- [41 Beta Task 3 Advanced Networking Controls](docs/41-beta-task-3-advanced-networking.md)
- [42 Beta Task 4 Performance Profiles and Resource Tuning](docs/42-beta-task-4-performance-profiles.md)
- [43 Beta Task 5 VM Templates and Cloning](docs/43-beta-task-5-templates-cloning.md)
- [44 Beta Task 6 Monitoring, Metrics, and Event History](docs/44-beta-task-6-monitoring-metrics-event-history.md)
- [45 Beta Task 7 Automation and Scheduled Maintenance](docs/45-beta-task-7-automation-scheduled-maintenance.md)
- [46 Beta Task 8 Release Packaging and Installer Readiness](docs/46-beta-task-8-release-packaging-installer-readiness.md)
- [47 Beta Task 9 Beta Hardening and Release Candidate Review](docs/47-beta-task-9-hardening-release-candidate-review.md)

## Phase 1 Prototype

Phase 1 is a native Windows desktop control platform built with .NET 8 WPF. It includes VM profiles, JSON config persistence, virtual disk metadata, ISO selection, CPU/memory/network settings, lifecycle state, a logging console, telemetry timeline, settings page, backend abstraction, and a mock backend.

## Phase 2 QEMU Backend

Phase 2 adds a real QEMU backend adapter. The manager can generate safe QEMU launch plans, detect backend health, create `qcow2` disks with `qemu-img`, boot from ISO, allocate CPU/RAM, configure UEFI where firmware is available, use basic NAT networking, monitor the QEMU process, capture logs, and detect crashes.

## Phase 3 Daily-Use Hardening

Phase 3 adds the VM creation wizard, powered-off disk snapshots, virtual disk manager, console controls, profile validation, host diagnostics, log filtering, portable data folder support, and reliability checks.

## Phase 4 Advanced Workstation

Phase 4 adds per-VM backend selection, acceleration/fallback policy, tuning controls, virtual network editor, templates, automation, monitoring history, backend benchmark scoring, config backups, and recovery tooling.

## Phase 5 AegisVMCore Research

Phase 5 adds a separate `research/AegisVMCore` module for future custom virtualization engine planning. It includes VT-x/AMD-V notes, Windows driver requirements, the driver/usermode boundary, a safe harness plan, future backend adapter contracts, telemetry drafts, risks, and explicit non-goals. It is experimental only and does not replace the working QEMU backend.

## Phase 6 Minimal Hypervisor Prototype

Phase 6 adds an isolated AegisVMCore research solution, a .NET harness/controller, and a WDK driver skeleton for safe version, capability, telemetry, load/unload, and gated VMX/SVM initialization experiments. It is not integrated into the main VM app.

## Phase 7 Minimal Guest Execution Lab

Phase 7 adds a tiny guest execution lab contract: one lab VM, one vCPU, guest memory allocation, tiny guest code loading, register snapshots, exit reason reporting, and crash-safe cleanup. Normal builds do not enter guest mode; the run path reports `UnsafeGateClosed` until unsafe VMX/SVM experiments are explicitly enabled.

## Phase 8 Firmware Boot Research

Phase 8 adds the firmware boot research layer: OVMF/UEFI roadmap, guest physical memory map, minimal motherboard requirements, ACPI/APIC/timer notes, boot event diagnostics, a firmware config schema, and safe harness commands for firmware planning. It does not boot Windows or Linux.

## Phase 9 Minimal Linux Boot Prototype

Phase 9 adds a direct Linux boot research layer for a tiny `bzImage` and optional initramfs. It defines the Linux boot config schema, guest memory layout, kernel/initramfs loader plan, serial console strategy, boot diagnostics, and harness commands for planning and validation. It is still isolated from the production VM manager and does not attempt Windows boot.

## Phase 10 Minimal Virtual Hardware Layer

Phase 10 adds the virtual motherboard research layer: device registry, PIO/MMIO routing, COM1 serial harness model, timer and interrupt plans, minimal ACPI and PCI plans, early block device design, virtio block research notes, device event logging, panic capture, and smoke tests. It remains isolated from the production app.

## Phase 11 Storage, Snapshots, and Basic VM Persistence

Phase 11 adds storage persistence research: raw disk image creation, aligned block read/write handling, flush/barrier behavior, integrity hashing, snapshot metadata, restore flow planning, storage schemas, storage diagnostics, and a harness smoke test. qcow2 and a custom sparse format remain research targets.

## Phase 12 Basic Networking and Controlled VM Connectivity

Phase 12 adds networking research: virtual NIC configuration, packet queues, NAT/host-only/isolated mode policy, DHCP and DNS forwarding plans, port forwarding rules, traffic logging, health checks, UI settings planning, network schema/config, and a harness smoke test.

## Phase 13 Guest Tools, Integration Services, and QoL

Phase 13 adds guest integration research: a lightweight Linux guest agent design, host/guest protocol, heartbeat, guest info reporting, time sync, graceful shutdown/reboot, text-only clipboard sync, safe shared folder policy, guest tools schema/config, UI integration plan, and a harness smoke test. It remains isolated from the production QEMU-backed app.

## Phase 14 Windows Guest Support Research

Phase 14 adds Windows guest compatibility research: UEFI/OVMF config, ACPI validation, APIC/x2APIC and timer planning, Hyper-V enlightenment gating, storage/network/display fallback plans, Windows boot logging, BSOD/failure capture, Windows guest schema/config, and a harness smoke test. It does not attempt full Windows support yet.

## Phase 15 Display Pipeline and Console Experience

Phase 15 adds display and console research: basic framebuffer modeling, dirty rectangle tracking, host rendering pipeline planning, input capture/injection, resize negotiation, fullscreen/windowed/scaling plans, fallback serial console, display diagnostics, performance metrics, display schema/config, and a harness smoke test.

## Phase 16 Performance, Stability, and Reliability

Phase 16 adds reliability research: performance profiler planning, VM exit analytics, host and guest resource reporting, latency tracking, stress-test definitions, crash recovery flow, leak detection rules, watchdogs, crash report format, automated reliability reports, reliability schema/config, and a harness smoke test.

## Phase 17 Production Packaging and Release Readiness

Phase 17 adds product release foundations: release manifest schema, portable build tooling, installer/update architecture, first-run setup design, backend dependency checks, support-bundle export, config migration planning, signing checklist, and safe uninstall rules. It keeps dependency installs explicit and does not ship hidden drivers or forced system changes.

## Phase 18 Product Ecosystem, Licensing, Docs, and Support

Phase 18 adds productization foundations: license tiers, offline/online validation plans, feature flags, user docs, troubleshooting knowledge base, in-app help planning, support issue drafts, release notes contracts, privacy/security guidance, and productization validation tooling. It keeps support export local and does not add automatic upload or real account enforcement yet.

## Phase 19 Backend Independence and Migration

Phase 19 adds backend migration foundations: QEMU-only, hybrid, native experimental, and fallback recovery modes; subsystem route ownership; native lifecycle, memory, device, storage, and networking plans; backend comparison metrics; regression gates; and migration validation tooling. QEMU remains the baseline and recovery backend while native AegisVMCore subsystems mature one at a time.

## Phase 20 Final Consolidation, Security, and Roadmap

Phase 20 adds the final platform consolidation layer: architecture audit, threat model, driver safety checklist, sandbox/isolation rules, plugin permission policy, backend fallback policy, config migration policy, crash/failure response policy, release quality gates, testing matrix, maintenance plan, long-term roadmap, and known remaining risks. It keeps QEMU-only mode as the stable path while native AegisVMCore work remains gated research.

## Beta Task 6 Monitoring and Event History

Beta Task 6 adds persisted VM metrics, uptime and boot timing, crash history, diagnostics history, event timeline filters, backend process status, and exportable metrics reports. QEMU process CPU/RAM metrics are live; disk write activity is currently a disk-image growth approximation, and guest network counters remain a future QMP or guest-agent enhancement.

## Beta Task 7 Automation and Scheduled Maintenance

Beta Task 7 adds in-app automation: auto-start, startup delays, pre-start/post-stop command hooks, scheduled offline snapshots, old snapshot cleanup, configurable QEMU shutdown timeout, maintenance controls, validation, and automation event logs. Automation runs only while the desktop app is open; no hidden service or OS task is installed.

## Beta Task 8 Release Packaging and Installer Readiness

Beta Task 8 adds installer readiness without hidden system changes: schema 2 settings migration, install-mode/data-root tracking, setup repair status, support-bundle export from setup, versioned portable builds, installer staging manifests, release-channel metadata, preview-first repair, and preview-first uninstall that preserves VM data by default.

## Beta Task 9 Beta Hardening and Release Candidate Review

Beta Task 9 adds the beta release-candidate gate: QA matrices, known issue tracking, blocker criteria, triage rules, and `tools\qa\Check-BetaReleaseCandidate.ps1`. It does not add new virtualization features; it makes the existing QEMU-backed beta measurable and safer to ship.

Build:

```powershell
dotnet build AegisVM.slnx -m:1
```

Run:

```powershell
dotnet run --project "src\aegisvm-ui\AegisVM.Desktop.csproj"
```

## First Technical Milestone

The first milestone is not "boot Windows with a custom hypervisor." It is:

1. Create a VM profile in the Aegis desktop app.
2. Detect QEMU and WHPX availability.
3. Create a virtual disk with `qemu-img`.
4. Attach an ISO.
5. Generate and preview a safe QEMU launch plan.
6. Boot the VM through QEMU.
7. Capture backend logs and process state.
8. Stop, restart, and recover from failed launches without corrupting VM state.

Windows guest support is a product target through the QEMU backend first. Direct WHP/native VMM work belongs in the isolated research lane until it proves safety and compatibility.
