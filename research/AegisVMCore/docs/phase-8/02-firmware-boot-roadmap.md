# Firmware Boot Roadmap

The roadmap moves from static planning to controlled firmware entry.

## Roadmap

1. Generate and validate firmware experiment config.
2. Locate OVMF code and variables images.
3. Copy variables template into a per-run writable file.
4. Build guest physical memory map.
5. Map RAM, firmware ROM, APIC ranges, PCI MMIO, and ACPI tables.
6. Seed vCPU reset state for firmware entry.
7. Add serial and debug I/O logging.
8. Add minimal ACPI table generation.
9. Add APIC and timer trap handlers.
10. Add PCI root complex discovery stubs.
11. Enter firmware and stop at early diagnostic checkpoints.
12. Produce a missing-device report.

## BIOS vs UEFI

| Area | BIOS | UEFI |
| --- | --- | --- |
| Modern OS fit | Poor for Windows 11 | Required practical path |
| Firmware implementation | Need SeaBIOS or equivalent | OVMF/TianoCore available |
| Boot flow | 16-bit reset/vector heritage | PEI/DXE/Boot Services model |
| Variables | Not applicable | Requires writable variable store |
| ACPI handoff | Required for modern OS | Required for modern OS |
| Phase 8 priority | Research only | Primary path |

## First Firmware Goal

The first useful milestone is not "boot an OS." It is:

- Firmware code is mapped.
- vCPU reaches firmware entry.
- Serial/debug output is captured.
- Missing device access is logged.
- The run stops cleanly.

