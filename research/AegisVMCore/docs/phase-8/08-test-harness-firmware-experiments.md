# Test Harness for Firmware Experiments

Phase 8 adds safe harness commands that do not enter guest mode.

## Commands

```text
firmware-plan
firmware-schema-check
firmware-schema-check --config <path>
boot-event-sample
```

## Purpose

- `firmware-plan` prints the memory map, required devices, roadmap, diagnostics, and default config.
- `firmware-schema-check` validates that the schema parses.
- `firmware-schema-check --config <path>` checks a config against the research model and host file paths.
- `boot-event-sample` writes a sample boot event into the JSON Lines harness log.

## Future Commands

- `firmware-path-check --config <path>`
- `firmware-map-preview --config <path>`
- `firmware-vars-copy --config <path>`
- `firmware-entry-dry-run --config <path>`

No firmware entry command should exist until Phase 7 real guest execution is stable.

