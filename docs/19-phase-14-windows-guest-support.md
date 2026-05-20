# Phase 14 Windows Guest Support Research and Compatibility Layer

Phase 14 starts the Windows guest compatibility track for AegisVMCore. It does not attempt full Windows boot yet and does not replace the working QEMU backend.

Windows support is a platform-correctness problem first: UEFI, ACPI, APIC, timers, PCI, storage, display, reset, and diagnostics all have to line up before performance or graphics work matters.

## Goal

Create a realistic, testable path toward Windows boot:

- Start with Windows PE or installer media.
- Use UEFI/OVMF.
- Validate ACPI tables before guest entry.
- Use conservative xAPIC and timer behavior first.
- Use AHCI/SATA fallback storage before virtio storage.
- Make networking optional for first boot.
- Use a basic GOP/framebuffer display path.
- Capture boot stage, device, timer, interrupt, and BSOD diagnostics.

## Architecture

```text
Windows boot experiment
  -> UEFI/OVMF configuration
  -> ACPI/SMBIOS table set
  -> APIC/timer compatibility layer
  -> fallback storage/display devices
  -> boot-stage logger
  -> failure and bugcheck capture
```

## Initial Device Strategy

| Area | First path | Later path |
| --- | --- | --- |
| Firmware | UEFI/OVMF | Secure Boot and TPM research |
| Storage | AHCI/SATA fallback | virtio-scsi or virtio-blk with driver ISO |
| Network | no NIC or fallback adapter | virtio-net with driver ISO |
| Display | UEFI GOP/basic framebuffer | virtio-gpu or DirectX-backed synthetic display |
| Interrupts | xAPIC/IOAPIC | x2APIC and Hyper-V SynIC research |
| Timers | ACPI PM timer, HPET, LAPIC | TSC deadline and synthetic timers |

## Hyper-V Enlightenments

Hyper-V enlightenments are useful for Windows performance and behavior, but they expose a guest-visible contract. AegisVMCore should not advertise the `HV#1` interface until baseline Windows PE or installer boot works without it.

The later research path should add one feature at a time: CPUID leaves, hypercall page, reference TSC page, synthetic interrupt controller, and synthetic timers.

## Diagnostics

Every Windows boot attempt needs:

- Boot attempt ID.
- Firmware digest.
- ACPI table digest.
- Last boot stage.
- Last VM exit reason.
- Recent device events.
- Recent interrupt/timer events.
- Bugcheck code and parameters when available.

## Executable Phase 14 Work

The research controller now includes:

- `WindowsGuestModels.cs`
- `WindowsGuestPlanner.cs`
- `windows-guest-plan`
- `windows-guest-schema-check`
- `windows-guest-smoke`
- `windows-guest-event-sample`

The smoke test validates the compatibility checklist, UEFI path, required ACPI tables, xAPIC-first plan, storage fallback, optional networking, display fallback, boot logging, bugcheck capture, and gated Hyper-V enlightenments.

## Success Condition

Phase 14 succeeds when AegisVMCore has a Windows compatibility contract that can explain what is ready, what is blocked, and what diagnostic signal is expected at each boot stage.

## Known Blockers

- Windows 11 needs Secure Boot and TPM research after the baseline path is stable.
- virtio devices require Windows drivers and signing compatibility.
- Hyper-V enlightenments require precise HV#1 CPUID, MSR, and hypercall behavior.
- A blank screen can hide progress unless serial/kernel diagnostics are available.
- No GPU passthrough, stealth behavior, or advanced Windows graphics acceleration is included.
