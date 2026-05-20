# Kernel Driver Layout

The Phase 6 driver is a WDM research skeleton. It is small by design.

## Files

| File | Purpose |
| --- | --- |
| `AegisVMCoreDrv.vcxproj` | WDK project file for x64 WDM driver builds |
| `include/AegisVmCoreIoctl.h` | Versioned ABI, IOCTL codes, shared structs |
| `include/AegisVmCoreDrv.h` | Internal driver declarations |
| `src/Driver.c` | Driver entry and unload path |
| `src/Device.c` | Create, close, and device-control dispatch |
| `src/Capability.c` | CPUID and Windows processor-feature capability reporting |
| `src/Telemetry.c` | Fixed-size telemetry ring for early driver events |
| `src/VmxIntel.c` | Intel VMX initialization gate |
| `src/SvmAmd.c` | AMD SVM initialization gate |
| `package/AegisVMCoreDrv.inf` | Research-only test driver package metadata |

## Implemented IOCTL Shape

- `AEGIS_IOCTL_GET_VERSION`
- `AEGIS_IOCTL_QUERY_HOST_CAPS`
- `AEGIS_IOCTL_INITIALIZE_VIRTUALIZATION`
- `AEGIS_IOCTL_SHUTDOWN_VIRTUALIZATION`
- `AEGIS_IOCTL_READ_TELEMETRY`

`INITIALIZE_VIRTUALIZATION` returns `STATUS_NOT_SUPPORTED` unless the driver is built with `AEGIS_ENABLE_UNSAFE_VMX_SVM_EXPERIMENTS`.

## Why The Gate Exists

VMXON, VMRUN, VMCS/VMCB setup, CR0/CR4 mask handling, MSR access, and per-processor state transitions can crash or hang the host when wrong. The normal skeleton build must prove versioning, load/unload, capability reporting, and telemetry before it can touch virtualization state.

