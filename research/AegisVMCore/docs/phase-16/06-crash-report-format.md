# Crash Report Format

Crash reports should be metadata-first and safe to keep.

## Required Fields

- report ID.
- VM ID.
- backend.
- boot attempt ID.
- last known state.
- last VM exit reason.
- last device event.
- last storage event.
- last network event.
- last display event.
- watchdog condition.
- recovery action.
- created UTC.

## Attachments

- VM config.
- runtime manifest.
- recent events.
- metrics summary.
- watchdog summary.
- crash screenshot when available.
- guest dump reference only when enabled.

## Redaction

- no clipboard payloads.
- no raw guest memory by default.
- redact host user profile paths on export.
- store guest dumps by reference unless debug collection is enabled.
