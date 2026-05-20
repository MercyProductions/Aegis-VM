# Architecture Decision: Start Hosted, Keep the Core Independent

## Decision

Aegis VM should begin as a hosted Windows virtualization platform using QEMU as its first real execution backend, with WHPX acceleration enabled when available.

The product should not begin as a bare-metal Type-1 hypervisor or a direct WHP VMM. It should also not become a thin QEMU launcher. The value of the product lives in the VM manager, launch-plan policy, profile model, storage metadata, networking configuration, observability, diagnostics, UI, plugin boundaries, and lifecycle orchestration.

## Why This Is the Right Starting Point

Windows 11 already commonly runs with Hyper-V, VBS, Credential Guard, WSL2, Windows Sandbox, and Virtual Machine Platform features in the ecosystem. A third-party product that tries to directly seize VT-x or AMD-V from a ring-0 driver will fight the host platform, driver signing policy, VBS, kernel security, and other hypervisors.

QEMU gives the first product slice a proven CPU/device/firmware/guest compatibility surface. WHPX can accelerate that path on Windows without requiring Aegis to own vCPU execution, APIC/timer behavior, UEFI boot, storage controllers, display, and guest compatibility on day one. It still leaves valuable product work to Aegis:

- VM profile and configuration design.
- Safe launch plan generation.
- Storage metadata, snapshot policy, and disk operation guardrails.
- Networking mode selection and diagnostics.
- Backend health checks and recovery.
- Telemetry, logging, diagnostics, and introspection.
- Desktop UX and plugin extensibility.

The resulting product is a hosted VM workstation with backend-neutral orchestration. It can later add direct WHP or native AegisVMCore backends, but those are not required for MVP.

## Why Not Type-1 First

A true Type-1 product would boot before or instead of Windows. On a Windows 11 desktop this means solving an enormous platform problem before building the VM product:

- Boot integration, secure boot, firmware, recovery, and update flow.
- Native CPU, memory, interrupt, ACPI, timer, PCIe, storage, USB, network, and GPU handling.
- Host desktop compatibility or a management partition.
- Device driver model and hardware certification burden.
- Secure kernel design, attack surface control, crash containment, and host recovery.
- Compatibility with Windows security features and OEM machines.

This is multiple years of kernel and hardware platform work before the first polished VM dashboard appears.

## Why Not a VirtualBox Replacement by Wrapping Existing VM Software

Wrapping an existing hypervisor would inherit the exact issues this project wants to escape:

- Legacy device model constraints.
- Hidden scheduling and I/O decisions.
- Limited visibility into VM exits, device state, and timing.
- UI constrained by external process behavior.
- Harder plugin and observability integration.
- Inability to make coherent architectural promises.

Aegis can borrow execution from mature systems while owning the user-facing control plane, safety model, diagnostics, and backend abstraction. Owning every execution subsystem is not required for MVP and would be a major source of schedule and reliability risk.

## Backend Strategy

The hypervisor layer should be an interface, not the product itself.

Initial backend:

- `qemu`: QEMU process backend for real VM boot, disk creation, firmware, NAT, and guest compatibility.
- `qemu-whpx`: QEMU backend with WHPX acceleration when the host supports it.

Development backend:

- `mock`: deterministic test backend for unit tests, lifecycle tests, and fake exit injection.

Future backends:

- `whp`: direct Windows Hypervisor Platform backend if a custom user-mode VMM becomes justified.
- `kvm`: Linux host backend if the platform expands beyond Windows.
- `native-lab`: research hypervisor backend for controlled machines.
- `remote`: control a remote compute node while keeping the desktop UX local.

## Consequences

This decision makes the MVP realistic and still leaves long-term room for deeper control. It also forces clean boundaries:

- The product cannot rely on QEMU-specific types outside the QEMU backend adapter.
- The UI cannot control backend processes directly; it uses a lifecycle/control API.
- Native device, memory, CPU, and driver work remains outside the production app until promoted through explicit gates.
- Telemetry is first-class from the start, not bolted on after performance problems appear.

## Non-Goals for the First Product Slice

- No bare-metal host.
- No GPU passthrough.
- No USB passthrough.
- No live migration.
- No memory overcommit.
- No custom Windows guest driver requirement for first boot.
- No direct WHP VMM.
- No custom CPU/device/firmware stack.
