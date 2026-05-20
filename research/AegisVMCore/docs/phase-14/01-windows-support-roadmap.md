# Windows Support Roadmap

Phase 14 begins Windows guest support as a research and compatibility track.

## Sequence

1. Build the compatibility contract.
2. Validate UEFI/OVMF settings.
3. Validate ACPI table manifest and checksums.
4. Validate xAPIC/IOAPIC and timer topology.
5. Validate basic PCI, storage, and display devices.
6. Boot Windows PE far enough to prove firmware handoff.
7. Boot Windows installer with AHCI/SATA fallback storage.
8. Capture boot logs and failure signals.
9. Add virtio driver ISO handling.
10. Add Hyper-V enlightenment experiments one feature at a time.
11. Add Windows 11 Secure Boot and TPM research.

## First Target

The first target should be Windows PE or installer media, not a daily-use Windows desktop. It gives a smaller surface for proving firmware, ACPI, storage, display, and diagnostics.

## Exit Criteria

- Windows boot config schema exists.
- Harness smoke test validates required compatibility tracks.
- Failure capture plan exists before any real Windows boot attempt.
- Production QEMU backend remains unchanged.
