# Beta Task 7: Automation and Scheduled Maintenance

## Scope

Beta Task 7 adds safe, in-app automation for repetitive VM management. It does not add a Windows service, silent background execution, or OS-level scheduled tasks. Automation runs only while the Aegis VM desktop app is open.

## Files Changed

- `src/aegisvm-core/Models.cs`
  - Extends `VmAutomationSettings` with startup delay, shutdown timeout, command timeout, and last maintenance timestamp.
- `src/aegisvm-host/AutomationService.cs`
  - Adds automation summaries, validation, and maintenance result records.
- `src/aegisvm-host/MvpVmManager.cs`
  - Adds automation save API, in-app maintenance scheduler work, auto-start, scheduled snapshots, snapshot cleanup, pre-start commands, post-stop commands, and automation event logs.
- `src/aegisvm-hv/QemuBackendAdapter.cs`
  - Adds configurable QEMU graceful shutdown timeout.
- `src/aegisvm-ui/MainWindow.xaml`
  - Adds the Maintenance Schedule UI section.
- `src/aegisvm-ui/MainWindow.xaml.cs`
  - Adds automation timer, save/run handlers, and automation summaries.
- `docs/specs/vm-profile.schema.json`
  - Updates the full profile schema.
- `docs/specs/mvp-vm-profile.schema.json`
  - Updates the MVP profile schema.

## Automation Schema

`automation` fields:

- `autoStart`: starts the VM when the app opens.
- `startupDelaySeconds`: delay before auto-start, 0-600.
- `preStartCommand`: optional single-line PowerShell command before VM start.
- `postStopCommand`: optional single-line PowerShell command after clean VM stop.
- `commandTimeoutSeconds`: command timeout, 5-300.
- `scheduledSnapshotCadence`: `disabled`, `hourly`, `daily`, or `weekly`.
- `snapshotRetentionCount`: number of newest snapshots to keep, 1-50.
- `autoCleanOldSnapshots`: enables old snapshot cleanup.
- `shutdownTimeoutSeconds`: QEMU graceful shutdown timeout, 5-300.
- `lastMaintenanceRunAt`: last time the in-app scheduler checked this VM.

## Scheduler Design

The scheduler is intentionally local and visible:

- A WPF `DispatcherTimer` runs every 60 seconds while the app is open.
- On app startup, one automation tick allows auto-start.
- Later ticks run scheduled snapshot and cleanup maintenance only.
- Auto-start is attempted once per app session per VM.
- Scheduled snapshots are created only when a VM is stopped.
- Snapshot cleanup deletes only snapshots beyond retention and only while the VM is stopped.
- Every action emits manager logs and automation timeline events.

This keeps automation predictable and avoids hidden work when the desktop app is closed.

## Command Hooks

Commands run through PowerShell as the current Windows user:

- pre-start command runs before disk checks and backend start.
- post-stop command runs after a successful normal stop.
- commands run with `AEGISVM_VM_ID`, `AEGISVM_VM_NAME`, and `AEGISVM_VM_ROOT` environment variables.
- command output is captured into the VM log.
- timed-out commands are killed with their process tree.

Commands are not run for force-stop cleanup.

## Safety Rules

- Commands must be single-line and 1000 characters or fewer.
- Command timeouts are required.
- Scheduled snapshots are offline-only.
- Snapshot cleanup is offline-only.
- Retention cannot be less than 1.
- Auto-start will not start VMs that are already active.
- QEMU shutdown uses the configured graceful timeout before quit/kill fallback.
- Automation never deletes disk images directly.

## Testing Checklist

1. Build the solution.
2. Select a VM and save automation settings.
3. Reopen the app with auto-start enabled and confirm the VM starts once.
4. Configure a harmless pre-start command such as `Write-Output "pre start ok"` and confirm it appears in logs.
5. Configure a harmless post-stop command and confirm it runs after Stop.
6. Set scheduled snapshots to hourly, stop the VM, run maintenance, and confirm a snapshot appears.
7. Set retention to 1 with multiple snapshots, run maintenance while stopped, and confirm old snapshots are removed.
8. Run maintenance while the VM is running and confirm snapshot actions are skipped with warnings.
9. Set an invalid command timeout or retention value and confirm validation prevents saving.
10. Start/stop a QEMU VM and confirm shutdown timeout is honored.

## Next Task

Beta Task 8 should focus on backup/export maturity: VM export bundles, import validation, and safer disk/profile portability. Keep guest agents, background services, and native hypervisor integration out of this lane.
