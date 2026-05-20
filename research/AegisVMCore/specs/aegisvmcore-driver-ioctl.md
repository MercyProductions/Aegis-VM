# AegisVMCore Driver IOCTL Contract Draft

This is a research contract. Values are intentionally not assigned yet. Final IOCTL codes should be defined in a versioned driver header after the WDK skeleton exists.

## ABI Rules

- All structures start with `Size` and `Version`.
- All handles are opaque 64-bit ids issued by the driver.
- All variable-length buffers include explicit byte lengths.
- All output includes a structured `AegisVmCoreStatus`.
- Unknown flags must cause a validation error.
- Usermode may query feature flags before using any optional operation.

## Common Status

```text
AegisVmCoreStatus
  uint32 Size
  uint32 Version
  int32 NativeStatus
  uint32 AegisCode
  uint32 Flags
  char Message[160]
```

## IOCTL Draft

| Name | Input | Output | Purpose |
| --- | --- | --- | --- |
| `AEGIS_IOCTL_GET_VERSION` | none | `AegisVmCoreVersion` | Driver ABI and build metadata |
| `AEGIS_IOCTL_QUERY_HOST_CAPS` | none | `AegisHostCapabilityReport` | CPU and host virtualization capability report |
| `AEGIS_IOCTL_CREATE_VM` | `CreateVmRequest` | `CreateVmResult` | Create an isolated VM context |
| `AEGIS_IOCTL_DESTROY_VM` | `DestroyVmRequest` | status | Destroy a VM context |
| `AEGIS_IOCTL_MAP_GUEST_MEMORY` | `MapGuestMemoryRequest` | status | Register guest physical memory |
| `AEGIS_IOCTL_UNMAP_GUEST_MEMORY` | `UnmapGuestMemoryRequest` | status | Remove guest physical memory mapping |
| `AEGIS_IOCTL_CREATE_VCPU` | `CreateVcpuRequest` | `CreateVcpuResult` | Create a vCPU under a VM |
| `AEGIS_IOCTL_RUN_VCPU` | `RunVcpuRequest` | `RunVcpuResult` | Run until exit or stop |
| `AEGIS_IOCTL_STOP_VCPU` | `StopVcpuRequest` | status | Request a running vCPU to stop |
| `AEGIS_IOCTL_READ_TELEMETRY` | `ReadTelemetryRequest` | telemetry records | Drain structured telemetry |
| `AEGIS_IOCTL_LAB_CREATE_VM` | `LabCreateVmRequest` | `LabCreateVmResult` | Create one tiny guest lab VM |
| `AEGIS_IOCTL_LAB_DESTROY_VM` | `LabDestroyVmRequest` | status | Destroy the lab VM and free memory |
| `AEGIS_IOCTL_LAB_CREATE_VCPU` | `LabCreateVcpuRequest` | `LabCreateVcpuResult` | Create one lab vCPU |
| `AEGIS_IOCTL_LAB_LOAD_GUEST` | `LabLoadGuestRequest` | status | Copy tiny guest bytes into guest memory |
| `AEGIS_IOCTL_LAB_RUN_VCPU` | `LabRunVcpuRequest` | `LabRunVcpuResult` | Enter or dry-run the lab vCPU |
| `AEGIS_IOCTL_LAB_READ_REGISTERS` | `LabReadRegistersRequest` | `LabReadRegistersResult` | Read the last vCPU register snapshot |

## Host Capability Report

Fields to include:

- CPU vendor.
- CPU family/model/stepping.
- Logical processor count.
- VMX supported.
- SVM supported.
- Firmware lock status.
- EPT supported.
- NPT supported.
- Unrestricted guest supported.
- MSR bitmap supported.
- I/O bitmap supported.
- APIC virtualization features.
- Known blocking Windows features if detectable.

## Run vCPU Result

The result should include:

- VM handle.
- vCPU handle.
- Exit reason.
- Guest RIP.
- Exit qualification.
- Instruction length when available.
- Whether usermode emulation is required.
- Fatal flag.
- Suggested next action.
