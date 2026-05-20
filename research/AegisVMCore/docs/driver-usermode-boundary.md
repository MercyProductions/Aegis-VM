# Driver/Usermode Boundary Design

AegisVMCore should be split into a small privileged driver and a much larger usermode controller. The driver owns hardware virtualization primitives and privileged memory operations. Usermode owns policy, configuration, logging aggregation, UI integration, and device-model decisions.

## Boundary Goals

- Keep kernel code minimal, deterministic, and auditable.
- Keep complex policy and guest orchestration in usermode.
- Make every privileged action explicit through versioned IOCTLs.
- Make unload safe even after failed starts or partial initialization.
- Preserve the existing backend adapter abstraction used by QEMU.

## Kernel Driver Responsibilities

- Report CPU virtualization capabilities.
- Validate whether VMX/SVM can be enabled on this host.
- Allocate and free nonpaged structures needed for VMXON, VMCS, VMCB, MSR bitmaps, I/O bitmaps, and EPT/NPT roots.
- Perform per-processor virtualization enable/disable where supported.
- Create and destroy isolated VM context handles.
- Create, initialize, run, pause, and tear down vCPU contexts.
- Record VM exits into a bounded telemetry ring buffer.
- Enforce strict handle ownership between usermode and driver objects.
- Refuse unload while vCPUs are running.

## Usermode Controller Responsibilities

- Translate an Aegis VM profile into an AegisVMCore launch plan.
- Decide memory size, vCPU count, firmware path, disk paths, network model, and debug policy.
- Build guest physical memory maps and MMIO ranges.
- Own high-level device emulation until a kernel fast path is justified.
- Forward logs and metrics to the existing Aegis platform telemetry system.
- Surface health and crash reports to the desktop UI.
- Stop and clean up VMs before the driver unloads.

## Future Backend Adapter Responsibilities

The future `AegisVMCoreBackendAdapter` should sit beside the QEMU adapter and implement the same high-level backend operations:

- Validate environment.
- Build launch plan.
- Start, stop, restart, pause, and resume.
- Attach ISO and disk metadata.
- Query metrics and logs.
- Detect crash and failed boot conditions.

It should call the usermode controller, not the driver directly from the desktop UI.

## Proposed Component Flow

```mermaid
flowchart LR
  UI["Aegis Desktop UI"] --> Host["Aegis Host Controller"]
  Host --> Adapter["AegisVMCore Backend Adapter"]
  Adapter --> Controller["AegisVMCore Usermode Controller"]
  Controller --> Driver["AegisVMCoreDrv Kernel Driver"]
  Driver --> CPU["VT-x / AMD-V Hardware"]
  Controller --> Devices["Usermode Device Model"]
  Controller --> Telemetry["Structured Telemetry Sink"]
```

## First IOCTL Surface

| IOCTL | Direction | Purpose |
| --- | --- | --- |
| `GET_VERSION` | out | Driver ABI version, build id, feature flags |
| `QUERY_HOST_CAPS` | out | CPUID-derived VMX/SVM/EPT/NPT capability report |
| `CREATE_VM` | in/out | Create a driver VM context handle |
| `DESTROY_VM` | in | Destroy a VM context after all vCPUs stop |
| `MAP_GUEST_MEMORY` | in | Register a guest physical memory range |
| `CREATE_VCPU` | in/out | Create a vCPU context under a VM |
| `RUN_VCPU` | in/out | Enter guest until an exit occurs |
| `STOP_VCPU` | in | Request vCPU stop from usermode |
| `READ_EXIT` | out | Read the last structured exit reason |
| `READ_TELEMETRY` | out | Drain bounded telemetry records |

## Safety Invariants

- The driver never trusts usermode pointers after validation.
- Every VM, vCPU, and memory object has a reference-counted lifetime.
- `RUN_VCPU` must be interruptible and cancellable.
- Driver unload requires zero active VMs and zero active vCPU threads.
- All per-core VMX/SVM state must be disabled before unload.
- Partial initialization paths must unwind in reverse order.
- Debug builds should fail closed, not continue with unknown CPU state.

