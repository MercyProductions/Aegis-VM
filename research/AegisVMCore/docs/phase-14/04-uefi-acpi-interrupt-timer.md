# UEFI, ACPI, Interrupt, and Timer Plan

## UEFI

Use UEFI only. The initial path should use OVMF with a per-VM variable store.

Required firmware diagnostics:

- Firmware entry timestamp.
- EFI memory map digest.
- selected boot device.
- Windows Boot Manager path.
- `ExitBootServices` status.
- reset reason.

Secure Boot should stay disabled for early research. Windows 11 support later needs Secure Boot and TPM work.

## ACPI

Generate and validate the table manifest before guest entry:

- RSDP
- XSDT
- FADT
- DSDT
- MADT
- HPET
- MCFG
- SSDT

Validation must include length, checksum, revision, pointer range, and resource consistency. Avoid complex laptop/modern-standby objects in the first desktop VM profile.

## Interrupts

Start with xAPIC and IOAPIC. x2APIC comes later because it changes the interrupt delivery surface and interacts with Windows boot options.

Diagnostics:

- interrupt route map.
- EOI events.
- unhandled vectors.
- interrupt storm detection.

## Timers

Start with ACPI PM timer, HPET, LAPIC timer, and stable TSC policy. Synthetic timers require the Hyper-V interface and should wait until baseline boot is stable.

Diagnostics:

- timer calibration start/end.
- timer interrupt count.
- drift estimate.
- timeout stage.
