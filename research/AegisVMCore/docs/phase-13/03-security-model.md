# Security Model

Guest tools improve usability, but they expand the interaction surface between host and guest. The design treats the guest agent as untrusted input.

## Trust Rules

- Guest tools are disabled unless enabled per VM.
- The host validates every guest message.
- The guest cannot request arbitrary host file access.
- Guest tools failures degrade features, not VM execution.
- The host UI must show whether integration is enabled, healthy, degraded, or unavailable.

## Shared Folder Rules

- Shared folders are explicit host paths.
- Default permission is read-only.
- Absolute guest paths are rejected.
- `.` and `..` traversal segments are rejected.
- Denied names such as `.ssh`, `Windows`, `System32`, and `AppData` are rejected by policy.
- Writes remain disabled until journaling, conflict handling, and rollback policy are designed.

## Clipboard Rules

- Clipboard sync is text-only in Phase 13.
- Payloads are capped.
- Payload content is never written to host logs.
- UI enablement and a user gesture are required.
- Binary clipboard and drag/drop are research-only.

## Time and Power Rules

- Time sync should prefer small runtime adjustments and explicit boot-time correction.
- Shutdown/reboot commands require ack/error and timeout handling.
- Forced power off remains a VM lifecycle action, not a guest tools action.
