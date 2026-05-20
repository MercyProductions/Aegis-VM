# Coding Order

1. Add virtual hardware models and a default motherboard plan.
2. Add a PIO/MMIO device registry.
3. Add a COM1 serial harness device.
4. Add panic text capture.
5. Add harness commands:
   - `hardware-plan`
   - `hardware-schema-check`
   - `hardware-smoke`
   - `device-event-sample`
6. Add PIT command/data register modeling.
7. Add PIC mask, EOI, and cascade modeling.
8. Add Local APIC and I/O APIC read/write traps.
9. Add ACPI table byte generation and checksum tests.
10. Add PCI config-space read/write responses.
11. Add read-only block request modeling.
12. Add virtio block feature negotiation research.
13. Wire device handlers to real VM exits behind a gated Linux smoke command.

The current Phase 10 deliverable covers items 1 through 5.

