# Required Virtual Hardware

Windows boot requires a more complete virtual platform than tiny Linux experiments.

## Required For First Boot

- x86_64 CPU model with stable CPUID policy.
- UEFI firmware and persistent variable store.
- ACPI RSDP, XSDT, FADT, DSDT, MADT, HPET, MCFG, and SSDT.
- SMBIOS table.
- xAPIC and IOAPIC.
- ACPI PM timer, HPET, LAPIC timer, and stable TSC policy.
- PCI root bus.
- AHCI/SATA storage controller.
- UEFI GOP framebuffer.
- Basic keyboard/mouse input path.
- Reset and power button behavior.
- Serial or debug output path.

## Later Hardware

- virtio-scsi or virtio-blk with driver ISO.
- virtio-net with driver ISO.
- x2APIC.
- Hyper-V synthetic interrupt controller.
- Hyper-V synthetic timers.
- TPM model.
- Secure Boot variable handling.
- improved synthetic display.

## Non-Goals

- GPU passthrough.
- advanced Windows graphics acceleration.
- stealth behavior.
- production QEMU replacement.
