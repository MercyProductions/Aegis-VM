# Virtual Hardware Requirements

Firmware needs a machine, not only a CPU.

## Minimal Virtual Motherboard

| Component | Why it is needed | Phase 8 status |
| --- | --- | --- |
| Firmware ROM mapping | CPU must fetch firmware code | Design |
| Firmware variables store | UEFI needs persistent variables | Schema/design |
| Low RAM and high RAM | Firmware memory services and loaders | Design |
| ACPI tables | OS discovery and power/platform data | Research |
| Local APIC | Interrupt model and CPU topology | Research |
| I/O APIC | External interrupt routing | Research |
| PIT/HPET/timer | Firmware waits and OS timer discovery | Research |
| PCI root complex | Device discovery | Research |
| Serial port | Early diagnostics | Planned first |
| Debug I/O port `0xE9` | Simple firmware trace channel | Planned first |
| Boot device | OS loader source | Not Phase 8 |
| Framebuffer | Firmware UI and graphical boot | Later |

## Machine Model

Use `aegis-q35-research` as the primary research model because it maps more naturally to PCIe-era guests than a legacy i440fx-style board.

The model should remain minimal:

- One vCPU.
- UEFI firmware.
- One RAM slot.
- One serial/debug output path.
- ACPI tables generated from static templates.
- No disk until firmware entry and diagnostics are stable.

