# Boot Diagnostics System

Phase 9 needs diagnostics before it needs more devices. Linux early boot will fail many times while the virtual hardware model matures.

## Event Envelope

Use the existing harness JSONL envelope and place Linux-specific details under `fields`.

Example event names:

- `aegisvmcore.linux.plan`
- `aegisvmcore.linux.config_check`
- `aegisvmcore.linux.bzimage_inspected`
- `aegisvmcore.linux.loader.memory_populated`
- `aegisvmcore.linux.vcpu.enter`
- `aegisvmcore.linux.vcpu.exit`
- `aegisvmcore.linux.serial.line`
- `aegisvmcore.linux.kernel_panic`
- `aegisvmcore.linux.triple_fault`

## Failure Categories

| Code | Meaning |
| --- | --- |
| `linux.kernel.missing` | Kernel path did not resolve |
| `linux.bzimage.invalid` | Header or boot protocol validation failed |
| `linux.command_line.too_long` | Command line exceeds supported size |
| `linux.initramfs.missing` | Initramfs path was configured but missing |
| `linux.serial.no_output` | No serial text before timeout |
| `linux.unhandled_io_port` | Device model lacks a required port |
| `linux.unhandled_mmio` | Device model lacks a required MMIO range |
| `linux.timer.calibration_timeout` | Kernel could not calibrate timers |
| `linux.kernel_panic` | Panic text detected |
| `linux.triple_fault` | Guest reset/shutdown path triggered |

## Capture Policy

For every failed boot, save:

- Config snapshot.
- Kernel inspection result.
- Memory layout.
- Last N VM exits.
- Last N serial lines.
- Last vCPU register snapshot.
- Stop reason.

