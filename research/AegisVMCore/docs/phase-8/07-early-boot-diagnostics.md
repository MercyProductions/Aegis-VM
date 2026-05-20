# Early Boot Diagnostics

Boot research without diagnostics becomes guesswork. Phase 8 defines boot events before firmware execution.

## Boot Event Shape

```json
{
  "timestampUtc": "2026-05-19T00:00:00Z",
  "stage": "firmware-map",
  "severity": "info",
  "code": "firmware.memory_map.created",
  "message": "Firmware memory map was generated.",
  "fields": {}
}
```

## Failure Codes

- `firmware.file.missing`
- `firmware.vars.not_writable`
- `memory.map.overlap`
- `acpi.rsdp.missing`
- `apic.mmio.unhandled`
- `timer.access.unhandled`
- `pci.config.unhandled`
- `firmware.reset_vector.invalid`
- `firmware.triple_fault`
- `firmware.no_debug_output`

## First Log Channels

- Harness JSON Lines logs.
- Serial COM1 once emulated.
- Debug I/O port `0xE9` once trapped.
- VM-exit telemetry for MMIO/I/O accesses.

