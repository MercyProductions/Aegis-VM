# ACPI, APIC, and Timer Research Notes

## ACPI

Firmware and operating systems use ACPI tables to discover platform layout, interrupt controllers, power behavior, PCI configuration space, and boot-time metadata.

Minimum tables to research:

- RSDP.
- XSDT.
- FADT.
- DSDT or minimal namespace plan.
- MADT for local APIC and I/O APIC discovery.
- MCFG for PCIe ECAM discovery.

## APIC

Start with one vCPU:

- Local APIC MMIO range at `0xFEE00000`.
- I/O APIC range at `0xFEC00000`.
- MADT that declares one processor local APIC and one I/O APIC.
- Interrupt injection should remain disabled until exits and timer behavior are stable.

## Timers

Firmware can spin or wait on timers. AegisVMCore needs a minimal deterministic timer story before firmware entry.

Timer candidates:

- PIT as legacy compatibility.
- HPET as ACPI-described hardware timer.
- Local APIC timer later.
- Synthetic/paravirtual timer later.

Phase 8 should only document and trap accesses. The first implementation can log timer MMIO/I/O access and return a controlled failure until a real model exists.

