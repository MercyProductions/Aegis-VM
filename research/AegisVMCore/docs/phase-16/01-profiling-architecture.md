# Profiling Architecture

Phase 16 treats reliability as a first-class subsystem.

```text
runtime events
  -> profiler sampler
  -> metric aggregators
  -> watchdog evaluator
  -> reliability report writer
```

## Profiler Inputs

- VM lifecycle events.
- vCPU enter/exit events.
- device events.
- storage events.
- network events.
- display events.
- guest tools reports.
- host process resource counters.

## Sampling Rules

- Use one-second sampling for normal sessions.
- Use high-frequency VM-exit sampling only in diagnostics mode.
- Never block vCPU execution on report writing.
- Use monotonic timestamps for latency.
- Flush crash-critical events before cleanup.

## Export

Start with JSON Lines and summary JSON. ETW/ETL and HTML reports can come later.
