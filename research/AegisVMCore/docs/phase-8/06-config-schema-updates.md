# Config Schema Updates

Phase 8 adds a research-only firmware experiment schema:

```text
research/AegisVMCore/specs/aegisvmcore-firmware-config.schema.json
```

Sample config:

```text
research/AegisVMCore/experiments/firmware-config.sample.json
```

## Fields

| Field | Purpose |
| --- | --- |
| `schemaVersion` | Must be `aegisvmcore.firmware.v0` |
| `bootMode` | `uefi` or `bios` |
| `firmwareCodePath` | Path to firmware code image such as `OVMF_CODE.fd` |
| `firmwareVarsTemplatePath` | Optional OVMF variables template |
| `firmwareVarsWorkingPath` | Per-run writable variables image |
| `guestMemoryMb` | Firmware experiment memory size |
| `machineModel` | Research machine model |
| `bootDevices` | Ordered boot device intent |
| `enableSerialLog` | Enable serial diagnostics |
| `enableDebugIoPort` | Enable port `0xE9` diagnostics |
| `readOnlyFirmwareCode` | Keep firmware code immutable |

## Production Boundary

This schema does not change `docs/specs/vm-profile.schema.json`. Firmware experiments are not VM profiles and are not visible in the production UI.

