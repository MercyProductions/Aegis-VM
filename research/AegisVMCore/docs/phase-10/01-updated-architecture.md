# Updated Architecture

Phase 10 adds the minimal virtual hardware layer between Linux boot planning and future VM-exit handling.

```text
Phase 9 Linux boot planner
  -> Phase 10 virtual motherboard model
  -> device registry
  -> PIO/MMIO dispatcher
  -> serial/timer/interrupt/ACPI/PCI/block descriptors
  -> device event logger
  -> future VM-exit dispatcher
```

## Boundary

Phase 10 may:

- Model a small virtual motherboard.
- Define PIO/MMIO ownership.
- Route bus accesses in a host-side harness.
- Capture serial output.
- Detect guest panic markers.
- Define timer, interrupt, ACPI, PCI, block, and virtio research targets.
- Run smoke tests without guest entry.

Phase 10 must not:

- Boot Windows.
- Add GPU passthrough.
- Add complex networking.
- Integrate into the production VM manager.
- Hide virtualization from guests.
- Expose writable production disks.

## Success Condition

Linux should boot farther because the VMM responds predictably to early device interactions. The first measurable signal is fewer unhandled exits and stable serial/timer/interrupt behavior.

