# Telemetry Schema

Phase 16 adds reliability events to the existing telemetry draft.

## Event Families

- `aegisvmcore.reliability.plan`
- `aegisvmcore.reliability.schema_check`
- `aegisvmcore.reliability.smoke`
- `aegisvmcore.reliability.event.sample`
- `reliability.profiler.sample`
- `reliability.exits.window_completed`
- `reliability.latency.sample`
- `reliability.watchdog.triggered`
- `reliability.watchdog.evaluated`
- `reliability.crash_report.created`
- `reliability.recovery.step`
- `reliability.leak.warning`
- `reliability.stress.iteration`
- `reliability.report.generated`

## Envelope

Use the existing event envelope: timestamp, run ID, component, event name, severity, and fields.

Fields should be structured and stable enough to aggregate across long runs.
