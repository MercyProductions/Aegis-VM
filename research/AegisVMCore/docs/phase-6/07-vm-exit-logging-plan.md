# VM Exit Logging Plan

The first guest payload should exist to generate known exits, not to boot an OS.

## Initial Exit Events

| Exit | Purpose |
| --- | --- |
| CPUID | Verify guest instruction interception and virtual CPU policy |
| HLT | Clean tiny-payload stop signal |
| I/O port write | Debug channel from tiny payload to harness |
| RDMSR/WRMSR | Verify MSR intercept behavior |
| EPT/NPT violation | Verify memory trap path later |
| Triple fault/shutdown | Crash classification |

## Event Fields

Each exit telemetry record should capture:

- Sequence number.
- Timestamp.
- VM id.
- vCPU id.
- Exit reason.
- Guest RIP.
- Guest RSP.
- Exit qualification or intercept code.
- Instruction length if available.
- Handler result.
- Fatal flag.

## Phase 6 Driver Telemetry

The current skeleton includes a fixed-size in-memory telemetry ring and `AEGIS_IOCTL_READ_TELEMETRY`. It records load/unload and initialization attempts first. VM-exit fields can be added after a tiny guest run loop exists.

## Tiny Payload Goal

The first payload should:

1. Execute CPUID.
2. Write a byte to a debug I/O port.
3. Execute HLT.

This creates a deterministic exit trace without firmware, disks, network, graphics, or device emulation.

