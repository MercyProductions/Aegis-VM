# Known Limitations

Phase 10 is deliberately narrow.

- The virtual hardware layer is a harness model, not a production emulator.
- Serial output is modeled, but full receive, FIFO, modem, and interrupt behavior is incomplete.
- PIT, PIC, Local APIC, and I/O APIC are planned descriptors, not active guest-visible devices yet.
- ACPI tables are listed but not emitted as byte arrays.
- PCI config space routing is planned but not backed by a full config-space implementation.
- Early block device work is read-only by policy.
- Virtio block is research-only and disabled by default.
- No Windows boot support is attempted.
- No GPU, passthrough, complex networking, or stealth work belongs in this phase.

