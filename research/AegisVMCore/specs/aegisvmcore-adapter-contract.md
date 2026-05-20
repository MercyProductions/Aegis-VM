# Future AegisVMCore Backend Adapter Contract

The future AegisVMCore adapter must use the same backend-agnostic shape as the QEMU backend. The desktop app should not know whether a VM is launched through QEMU, WHPX, Hyper-V APIs, or AegisVMCore.

## Adapter Status Modes

| Mode | Meaning |
| --- | --- |
| `Unavailable` | Driver/controller missing or host unsupported |
| `DiagnosticsOnly` | Harness can report capability, but cannot run VMs |
| `ExperimentalTinyGuest` | Tiny payload execution only |
| `ExperimentalFirmware` | UEFI research boot only |
| `PreviewVmLaunch` | Limited non-production VM launch path |
| `ProductionReady` | Future gate after hardening |

Phase 5 should only support design for `Unavailable` and `DiagnosticsOnly`.

## Required Methods

```text
ValidateEnvironment()
BuildLaunchPlan(vmProfile)
Start(vmProfile)
Stop(vmId)
Restart(vmId)
Pause(vmId)
Resume(vmId)
AttachISO(vmId, isoPath)
AttachDisk(vmId, diskPath)
CreateDisk(vmId, diskSpec)
QueryMetrics(vmId)
CaptureLogs(vmId)
DetectCrash(vmId)
```

## Phase 5 Behavior

- `ValidateEnvironment` may report research status from the harness.
- `BuildLaunchPlan` may return a dry-run plan that explains why production launch is unavailable.
- `Start`, `Restart`, `Pause`, and `Resume` must refuse with a structured experimental-backend error.
- `CaptureLogs` may return harness logs.

## Future Launch Plan

The launch plan should describe:

- Backend mode.
- Required driver version.
- Required controller version.
- CPU vendor path.
- vCPU count.
- Guest memory map.
- Firmware path.
- Disk attachment plan.
- Network attachment plan.
- Feature gates.
- Safety warnings.

## Production Integration Gate

The adapter can enter the main UI only after:

1. It is selectable per VM.
2. It cannot become the default accidentally.
3. It reports precise capability and risk messages.
4. It has no automatic driver install path.
5. It does not modify existing QEMU VM configs.

