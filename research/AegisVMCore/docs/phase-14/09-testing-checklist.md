# Testing Checklist

- Windows guest schema parses.
- Sample Windows guest config parses.
- Compatibility checklist covers UEFI, ACPI, interrupts, timers, storage, network, display, diagnostics, and failure capture.
- UEFI boot manager path is defined.
- Required ACPI tables are listed.
- xAPIC-first and x2APIC-gated plan exists.
- AHCI/SATA fallback is bootable without driver ISO.
- Network is optional for first boot.
- UEFI GOP/basic display fallback exists.
- Boot logging and bugcheck capture fields exist.
- Hyper-V enlightenments are disabled until baseline boot works.
- Production app remains isolated from AegisVMCore.

Future boot tests:

- OVMF reaches boot manager path.
- Windows PE reaches first visible setup or serial/debug signal.
- AHCI disk is visible to installer.
- Blank display is detected and logged.
- Timer calibration does not hang.
- Interrupt storm detector remains quiet.
- Bugcheck code and parameters are captured when a prepared guest crashes.
