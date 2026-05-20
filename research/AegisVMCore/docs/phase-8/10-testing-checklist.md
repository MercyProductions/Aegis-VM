# Testing Checklist

## Safe Tests

- Build the main app solution.
- Build the AegisVMCore research solution.
- Build the WDK driver skeleton.
- Parse the firmware schema JSON.
- Run `firmware-plan`.
- Run `firmware-schema-check`.
- Run `boot-event-sample`.
- Validate the sample firmware config.

## Firmware Path Tests

When OVMF files are available:

- Confirm `firmwareCodePath` exists.
- Confirm code image is read-only for experiment use.
- Confirm variables template exists.
- Confirm working variables path is writable.
- Confirm no production VM profile is modified.

## Future Unsafe Tests

Only after Phase 7 real guest execution is stable:

- Map OVMF code into guest physical memory.
- Map writable vars image.
- Seed firmware vCPU state.
- Enter firmware.
- Capture serial/debug output.
- Stop on first unhandled MMIO/I/O access.
- Produce missing-device diagnostics.

