# Interrupt, Timer, ACPI, and PCI Notes

## Interrupts

Start with compatibility behavior:

- IRQ0: PIT timer.
- IRQ4: COM1 serial.
- IRQ5: future virtio block.
- PIC first, I/O APIC once ACPI/MADT routing is stable.

Interrupt loss must be logged with the source device, line, target vCPU, and current boot stage.

## Timers

The first useful timer is PIT channel 0. HPET and Local APIC timer support should wait until Linux can calibrate against the PIT path.

Timer diagnostics:

- Program channel.
- Read back state.
- Tick count.
- Delivered IRQ count.
- Calibration timeout.

## ACPI

The minimum useful table set is:

- RSDP.
- XSDT.
- FADT.
- MADT.
- DSDT shell.
- HPET placeholder.

Every generated table must have deterministic bytes and a checksum test before guest entry.

## PCI

Use PCI config mechanism 1 first:

- Address port `0xCF8`.
- Data port `0xCFC`.
- Bus 0 only.
- Invalid devices return `0xFFFFFFFF`.
- No hotplug.

PCI should only expose devices that the virtual hardware layer can actually service.

