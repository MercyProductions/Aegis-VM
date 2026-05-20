# Phase 16 Performance Profiling, Stability Hardening, and Long-Run Reliability

Phase 16 adds the reliability architecture needed before long VM sessions, repeated boots, crash loops, and heavy testing become daily-use features.

This is still an AegisVMCore research layer. It does not replace QEMU, enable passthrough, or run destructive stress loops automatically.

## Goal

Make VM behavior explainable under pressure:

- profile CPU overhead and VM exit rates.
- track memory, disk, network, and display latency.
- detect deadlocks, stalls, leaks, and crashes.
- run repeated boot/shutdown and crash-recovery test definitions.
- produce automated reliability reports.
- preserve enough evidence to explain failures.

## Architecture

```text
VM runtime events
  -> profiler samples
  -> exit analytics
  -> latency trackers
  -> watchdog evaluator
  -> crash recovery flow
  -> reliability report
```

## Executable Phase 16 Work

The research controller now includes:

- `ReliabilityModels.cs`
- `ReliabilityPlanner.cs`
- `reliability-plan`
- `reliability-schema-check`
- `reliability-smoke`
- `reliability-event-sample`

The smoke test validates exit counter aggregation, memory growth calculation, latency channel coverage, healthy watchdog behavior, crash report required fields, stress-suite coverage, and automated report findings.

## Success Condition

The platform can run repeated VM sessions, collect useful performance data, recover from failures cleanly, and produce diagnostics that explain what went wrong.

## Known Limitations

- Harness data is modeled, not collected from real sessions yet.
- No ETW provider or WPR profile is registered yet.
- Guest resource reports depend on future guest tools integration.
- Stress tests are definitions and smoke checks, not destructive runtime loops.
- GPU passthrough, stealth behavior, and production backend replacement remain out of scope.
