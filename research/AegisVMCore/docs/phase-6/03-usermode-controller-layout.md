# Usermode Controller Layout

The usermode controller is the safe policy layer above the driver.

## Files

| File | Purpose |
| --- | --- |
| `AegisVmCoreConstants.cs` | Device path, ABI version, IOCTL code generation |
| `Models.cs` | Host capability, driver version, event, and load/unload models |
| `DriverClient.cs` | Opens `\\.\AegisVMCore` and sends IOCTLs |
| `DriverServiceController.cs` | Guarded `sc.exe` load/unload flow for signed test drivers |
| `HostDiagnostics.cs` | Safe diagnostics for firmware virtualization, SLAT, Hyper-V, VBS, and driver presence |
| `JsonlLogWriter.cs` | JSON Lines event log writer |

## Harness Commands

```text
diagnostics
schema-check
write-sample-log
driver-version
load-unload --driver <signed-sys> --i-understand-this-is-kernel-code --requires-dedicated-test-machine
```

## Safety Behavior

- Diagnostics do not require a driver.
- `driver-version` only opens the device if it already exists.
- `load-unload` requires a driver path and two explicit safety confirmations.
- No command starts a VM or interacts with the production QEMU backend.

