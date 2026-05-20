# Beta Task 6: Monitoring, Metrics, and Event History

## Scope

Beta Task 6 adds visibility for daily VM troubleshooting without changing the virtualization backend contract. QEMU remains the execution backend; Aegis records runtime observations, lifecycle history, diagnostics, crashes, and exportable reports above the backend layer.

## Files Changed

- `src/aegisvm-core/Models.cs`
  - Extended `VmMonitoringState` with `currentSessionStartedAt` and `lastStateChangeAt`.
- `src/aegisvm-host/MonitoringHistoryStore.cs`
  - New JSONL-backed monitoring store and report models.
- `src/aegisvm-host/MvpVmManager.cs`
  - Records metrics samples, persisted events, diagnostics history, crash history, boot time, and uptime.
  - Adds metrics report export.
- `src/aegisvm-ui/MainWindow.xaml`
  - Adds live metrics, uptime, boot/crash summary, backend process status, diagnostics history, timeline filter, and export button.
- `src/aegisvm-ui/MainWindow.xaml.cs`
  - Loads persisted events, filters timeline categories, refreshes monitoring UI, and exports reports.
- `docs/specs/metrics-report.schema.json`
  - Documents the exported metrics report shape.

## Metrics Schema

Metrics are recorded as JSONL records in two places:

- Global history: `%LOCALAPPDATA%\AegisVM\diagnostics\metrics\metrics-yyyyMMdd.jsonl`
- Per-VM history: `%LOCALAPPDATA%\AegisVM\vms\<vmId>\logs\metrics.jsonl`

Each sample records:

- VM id/name/backend/state/timestamp.
- CPU percentage.
- RAM percentage and backend process working set.
- Disk read/write MB/s.
- Network receive/transmit MB/s.
- current boot progress and last error.

QEMU currently reports CPU/RAM from the backend process. Disk write activity is a safe disk-image growth approximation. Network counters remain zero until a QMP or guest-agent metrics source is added.

## Event And Diagnostics History

Events are persisted as JSONL:

- Global: `diagnostics\events\events-yyyyMMdd.jsonl`
- Per VM: `vms\<vmId>\logs\events.jsonl`

Diagnostics history is persisted as:

- Global: `diagnostics\history\diagnostics-yyyyMMdd.jsonl`
- Per VM: `vms\<vmId>\logs\diagnostics-history.jsonl`

Crash history is persisted as:

- Global: `diagnostics\crashes\crashes-yyyyMMdd.jsonl`
- Per VM: `vms\<vmId>\logs\crash-history.jsonl`

## Backend Metrics Collection Design

The backend adapter owns raw metrics collection:

- `IBackendAdapter.QueryMetrics()` remains the backend-facing metric API.
- QEMU collects process CPU time deltas, process working set, disk image size delta, and state.
- The manager converts raw backend samples into persisted history and profile monitoring state.

The manager owns lifecycle interpretation:

- Start of active session.
- Stopped/crashed session closeout.
- last boot duration.
- total observed uptime.
- crash count and crash timestamp.
- state transition events.

This preserves backend independence: future WHPX/native/AegisVMCore adapters only need to implement the same raw metrics contract.

## UI Updates

The desktop now shows:

- live CPU/RAM/disk/network sample for the selected VM.
- total and current uptime.
- last boot time, crash count, and last crash timestamp.
- backend process id/state/progress.
- persisted diagnostics history.
- event timeline category filter.
- metrics report export button.

## Exportable Report

`Export Metrics` writes:

```text
%LOCALAPPDATA%\AegisVM\exports\aegisvm-metrics-<scope>-yyyyMMdd-HHmmss.json
```

The report includes summaries, raw samples, diagnostics history, crash history, and persisted events. It intentionally excludes ISO files, disk images, memory dumps, and guest data.

## Error Handling Rules

- Corrupt JSONL history lines are ignored.
- Metrics collection must never prevent app startup or VM refresh.
- Failed report export is surfaced in the UI and desktop log.
- Crashes are recorded only on transition into `Crashed`, avoiding repeated crash spam during polling.
- State transitions are persisted as events.

## Testing Checklist

1. Build the solution.
2. Start the app with existing profiles.
3. Create or select a mock VM and click Start.
4. Confirm live mock CPU/RAM/disk/network metrics update.
5. Stop the VM and confirm uptime is retained.
6. Run Diagnostics and confirm diagnostics history updates.
7. Use the timeline filter to show only lifecycle/backend/diagnostics events.
8. Export Metrics and confirm a JSON report appears in `exports`.
9. Switch a VM to QEMU, start it, and confirm QEMU process CPU/RAM and PID appear.
10. Force a failed start or crash and confirm crash count/history update.

## Next Task

Beta Task 7 should focus on targeted reliability cleanup from real use: QMP-backed metrics where available, optional process IO counters, and clearer report triage. Do not add embedded rendering, guest agents, or native hypervisor integration in this step.
