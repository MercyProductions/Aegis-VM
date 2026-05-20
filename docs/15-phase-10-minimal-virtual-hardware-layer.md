# Phase 10 Minimal Virtual Hardware Layer

Phase 10 moves AegisVMCore from "Linux can start booting" toward "Linux can interact with predictable virtual hardware without random crashes."

This phase is still research-only. It does not replace QEMU, does not integrate with the desktop VM manager, and does not attempt Windows boot.

## Goal

The goal is a minimal, testable virtual motherboard model:

- Stable serial console behavior.
- Basic timer strategy.
- Interrupt routing plan.
- Minimal ACPI table plan.
- Minimal PCI bus plan.
- Early block device design.
- Virtio block research path.
- Device event logging.
- Guest panic/failure capture.
- Virtual hardware smoke tests.

## Architecture

```text
Linux boot lab
  -> virtual motherboard
  -> device registry
  -> PIO/MMIO dispatcher
  -> serial/PIT/PIC/APIC/ACPI/PCI/block devices
  -> device event stream
  -> boot diagnostics
  -> future VM-exit dispatcher
```

The new host-side implementation lives in the isolated AegisVMCore controller:

- `VirtualHardwareModels.cs`
- `VirtualHardwarePlanner.cs`

The harness exposes:

- `hardware-plan`
- `hardware-schema-check`
- `hardware-smoke`
- `device-event-sample`

## Device Model Design

The device model starts with descriptors instead of active emulation threads. Each device declares:

- Stable ID.
- Device kind.
- Current status: harness model, planned, or research-only.
- PIO/MMIO ranges.
- Interrupt lines.
- Linux boot dependencies.
- Test cases.

The registry routes every trapped access through the same shape:

```text
VirtualBusAccess -> VirtualDeviceRegistry -> VirtualBusRouteResult
```

Unhandled access is a first-class diagnostic, not an exception path.

## Initial Devices

| Device | State | Purpose |
| --- | --- | --- |
| `serial.com1` | harness model | 16550-style serial output and panic text capture |
| `timer.pit` | planned | i8254 channel 0 for early Linux timer calibration |
| `interrupt.pic` | planned | 8259 compatibility path for IRQ0 and IRQ4 |
| `interrupt.local-apic` | planned | Local APIC MMIO discovery/trap model |
| `interrupt.io-apic` | planned | Future PCI interrupt routing |
| `acpi.minimal` | planned | RSDP, XSDT, FADT, MADT, DSDT shell, HPET placeholder |
| `pci.root` | planned | PCI config mechanism 1 at `0xCF8/0xCFC` |
| `block.ramdisk0` | research-only | Early read-only sector interface |
| `virtio.blk0` | research-only | Future virtio block PCI target |

## Coding Order

1. Add virtual hardware models and default motherboard plan.
2. Add device registry and PIO/MMIO range routing.
3. Add harness COM1 model with line status and TX capture.
4. Add panic/failure text capture.
5. Add virtual hardware smoke tests.
6. Add PIT/PIC models in the harness.
7. Generate minimal ACPI table bytes with checksums.
8. Generate PCI config-space responses.
9. Add read-only block request modeling.
10. Research virtio block feature negotiation and queue notification.
11. Only then connect handlers to real VM exits behind an explicit `--allow-guest-run` command.

## Test Checklist

- Address ranges do not overlap.
- COM1 writes route to `serial.com1`.
- Unknown PIO/MMIO accesses report unhandled.
- Serial output is captured deterministically.
- Panic text is detected from serial output.
- Required Linux boot devices are present.
- Schema and sample virtual hardware config parse.
- Production app still has no AegisVMCore references.

## Known Limitations

- This is a host-side model, not a production device emulator.
- PIT/PIC/APIC behavior is planned but not wired to guest execution yet.
- ACPI tables are described but not emitted as byte-level tables yet.
- PCI config routing is modeled but does not yet provide guest-visible config space.
- Virtio block is research-only and disabled by default.
- Writable virtual disks remain out of scope for AegisVMCore until crash-safety and snapshots exist.

