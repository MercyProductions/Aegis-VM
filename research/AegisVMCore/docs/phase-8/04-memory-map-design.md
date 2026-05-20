# Memory Map Design

The firmware memory map extends the Phase 7 tiny guest map into a board-shaped address space.

## Initial Map

| GPA range | Region | Attributes | Notes |
| --- | --- | --- | --- |
| `0x00000000-0x00000FFF` | Null guard | none | Trap accidental null access |
| `0x00001000-0x0009FFFF` | Low RAM | rwx initial | Conventional memory |
| `0x000A0000-0x000FFFFF` | Legacy hole | trap/reserved | VGA/ROM compatibility range |
| `0x00100000-0x1FEFFFFF` | Main RAM | rwx initial | Firmware heap and loader memory |
| `0x1FF00000-0x1FF1FFFF` | ACPI tables | ro | RSDP/XSDT/FADT/MADT/MCFG |
| `0xE0000000-0xEFFFFFFF` | PCI MMIO/ECAM | trap | PCI discovery placeholder |
| `0xFEC00000-0xFEC00FFF` | I/O APIC | trap | Interrupt controller |
| `0xFEE00000-0xFEEFFFFF` | Local APIC | trap | vCPU APIC page |
| `0xFFF00000-0xFFFFFFFF` | Firmware ROM | rx | OVMF/reset vector mapping research |

## Mapping Rules

- Firmware code is read-only/executable.
- Firmware variables are writable but isolated per run.
- MMIO ranges should be unmapped or permission-trapped until emulated.
- ACPI tables are read-only after generation.
- Guest RAM is zeroed before each experiment.

## EPT/NPT Implication

The memory map becomes the input for EPT/NPT generation:

- RAM maps to nonpaged host backing memory.
- ROM maps to immutable host file-backed bytes or copied read-only pages.
- MMIO is represented by absent or restricted mappings to force exits.

