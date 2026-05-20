# MVP Task 6 - VM Lifecycle Reliability and Diagnostics

## Scope

Task 6 hardens the QEMU-backed MVP lifecycle. It does not add snapshots, embedded display, advanced networking, GPU acceleration, or custom hypervisor work.

The goal is clear failure behavior: when a VM cannot start, crashes, hangs during early boot, has missing files, conflicts with another process, or leaves stale runtime state, the app reports the cause and offers a safe recovery action.

## Files Created

- `docs/34-mvp-task-6-lifecycle-reliability-diagnostics.md`
- `docs/specs/mvp-backend-diagnostics.schema.json`

## Files Edited

- `src/aegisvm-hv/BackendAdapterModels.cs`
- `src/aegisvm-hv/QemuBackendAdapter.cs`
- `src/aegisvm-host/MvpVmManager.cs`
- `src/aegisvm-ui/MainWindow.xaml`
- `src/aegisvm-ui/MainWindow.xaml.cs`
- `README.md`

## Diagnostics Model

Diagnostics are represented by `BackendDiagnosticsReport`.

Main fields:

- `vmId`
- `backendId`
- `observedState`
- `runtimeDirectory`
- `lockFilePath`
- `processId`
- `hasRunningProcess`
- `hasStaleLock`
- `bootTimeoutDetected`
- `items`

Each diagnostic item has:

- `severity`: `Info`, `Warning`, or `Error`
- `code`: stable diagnostic identifier
- `message`: user-readable explanation
- `recoveryAction`: suggested safe action

Schema:

- `docs/specs/mvp-backend-diagnostics.schema.json`

## Recovery Flow

Graceful stop:

1. Send `system_powerdown` through the QEMU monitor.
2. Wait for exit.
3. Send `quit` if the guest does not shut down.
4. Kill the process tree only if QEMU is still stuck.
5. Delete the runtime lock file.
6. Update VM state.

Force stop:

1. If the app owns a tracked QEMU process, kill that process tree.
2. If only a lock file exists, kill the locked process only when it looks like QEMU.
3. Delete the lock file.
4. Update state and logs.

Stale lock cleanup:

1. Read `<runtime>/<vm-id>/qemu.lock.json`.
2. If the lock points to a dead or unreadable process, delete the lock.
3. If the lock points to a live process, leave it in place and report a force-stop action.

Restart recovery:

1. Running QEMU VMs receive `system_reset`.
2. Stopped/crashed QEMU VMs reuse the normal start path.
3. Stale locks are cleaned before launch.
4. Duplicate running processes block start and require diagnostics/force stop.

## Failure Detection

Task 6 detects:

- missing `qemu-system-x86_64.exe`
- invalid `AEGISVM_QEMU_PATH`
- missing `qemu-img.exe`
- invalid `AEGISVM_QEMU_IMG_PATH`
- missing ISO paths
- missing or empty disk paths
- missing disk files that need creation
- monitor port conflicts
- active QEMU lock files
- stale or unreadable lock files
- duplicate launches inside the current app session
- unexpected QEMU process exits
- QEMU immediate start failure
- early boot observation timeout

## UI Updates

The backend panel now includes:

- `Diagnostics`
- `Force Stop`
- `Cleanup Lock`
- last error display on the selected VM panel
- diagnostics report text with severity, state, runtime path, lock path, process id, timeout status, messages, and suggested recovery actions

The existing live log grid remains the primary log viewer.

## Error Handling Rules

- Validation failures do not start QEMU.
- Missing disk files are recoverable if `qemu-img.exe` exists.
- Missing ISO files are blocking when configured.
- Port conflicts are blocking.
- Active lock files are blocking until diagnostics/force stop resolves them.
- Stale lock files are safe to clean.
- Force stop refuses to kill a lock-file process unless it appears to be QEMU.
- Boot timeout is warning-level because QEMU may still be running and waiting at firmware or installer UI.
- Unexpected process exit marks the VM `Crashed` and stores `LastError`.

## Test Checklist

1. Build with `dotnet build AegisVM.slnx -m:1`.
2. Run the app.
3. Select a QEMU-backed VM and click `Diagnostics`.
4. Confirm a healthy VM reports `qemu.ok` or actionable warnings.
5. Configure a missing ISO and confirm diagnostics reports `vm.iso.missing`.
6. Temporarily set an invalid `AEGISVM_QEMU_PATH` and confirm backend validation reports it without crashing.
7. Start a QEMU VM and click `Start` again; confirm no duplicate process launches.
8. Stop the VM and confirm graceful stop updates state.
9. Start the VM, close QEMU externally, and confirm the app reports `Crashed` and explains the exit.
10. Create a fake stale `qemu.lock.json` with a dead PID and confirm `Cleanup Lock` removes it.
11. Create/trigger a monitor port conflict and confirm launch preview/diagnostics show the conflict.
12. Set `qemu.bootTimeoutSeconds` metadata to a low test value and confirm boot timeout appears as a warning.

## Next Task

MVP Task 7 should add automated reliability tests and seams:

- injectable process runner
- injectable QEMU path resolver
- lock-file unit tests
- diagnostics report tests
- failed-start tests
- duplicate-start tests
- forced-stop tests
- stale-lock cleanup tests
