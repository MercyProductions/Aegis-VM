# Compatibility Checklist

| Category | Requirement | First diagnostic |
| --- | --- | --- |
| UEFI | Firmware reaches `bootmgfw.efi` | EFI status and boot file path |
| Secure Boot | Disabled for early research, planned for Windows 11 | Secure Boot mode and variable-store state |
| TPM | Planned for Windows 11, not required for Windows PE | TPM model absent/present |
| ACPI | RSDP, XSDT, FADT, DSDT, MADT, HPET, MCFG, SSDT | Table digest and checksum result |
| SMBIOS | Basic system identity table | SMBIOS entry pointer and digest |
| Interrupts | xAPIC and IOAPIC first | interrupt route map and EOI events |
| Timers | ACPI PM timer, HPET, LAPIC timer | calibration result and drift |
| Storage | AHCI/SATA fallback first | disk visibility and command status |
| Network | optional for first boot | adapter absent or driver state |
| Display | UEFI GOP/basic framebuffer | mode set and dirty update logs |
| Diagnostics | boot stage and device events | boot attempt timeline |
| Failure capture | bugcheck and boot-loop data | stop code, parameters, last stage |

## Policy

Treat checklist failures as boot blockers unless the item is explicitly marked research-only. Windows compatibility should move forward only when the previous layer is observable.
