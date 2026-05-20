# Coding Order

1. Add Windows guest compatibility models.
2. Add Windows guest config schema and sample config.
3. Add compatibility smoke tests.
4. Add UEFI/OVMF config validator.
5. Add ACPI table manifest and checksum validator.
6. Add MADT interrupt topology validator.
7. Add timer exposure validator.
8. Add AHCI/SATA boot-device model.
9. Add GOP framebuffer manifest.
10. Add Windows boot stage event model.
11. Add bugcheck/failure capture model.
12. Add Windows PE boot experiment.
13. Add Windows installer boot experiment with AHCI disk.
14. Add virtio driver ISO handling.
15. Add Hyper-V enlightenment experiments one feature at a time.
16. Add Windows 11 Secure Boot and TPM research.

Do not start with GPU passthrough, advanced graphics acceleration, or production backend integration.
