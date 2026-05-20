# MVP Task 5 - QEMU VM Boot Support

## Scope

Task 5 enables real QEMU VM execution for VM profiles that select the `qemu` backend target. It keeps the platform backend-aware but does not add a custom hypervisor, passthrough, advanced networking, snapshots, or embedded display.

Mock profiles still use the mock lifecycle backend. QEMU profiles use the QEMU adapter for disk preparation, start, stop, restart, process monitoring, launch validation, and backend log capture.

## Files Edited

- `src/aegisvm-hv/QemuBackendAdapter.cs`
- `src/aegisvm-host/MvpVmManager.cs`
- `src/aegisvm-ui/MainWindow.xaml`
- `src/aegisvm-ui/MainWindow.xaml.cs`
- `README.md`

## QEMU Command Execution

QEMU execution lives in `QemuBackendAdapter.Start`.

Execution behavior:

- builds and writes a launch plan before start
- validates launch plan before execution
- uses `ProcessStartInfo.FileName`
- passes arguments through `ProcessStartInfo.ArgumentList`
- disables shell execution
- redirects stdout and stderr
- keeps the QEMU display external for this MVP phase
- records the process in the runtime map before launch
- waits briefly after start to catch immediate launch failures

The manager calls `EnsureQemuDisksAsync` before QEMU start/restart. Missing attached disks are created through `qemu-img.exe` using the disk metadata in the VM profile.

## Process Lifecycle

Start:

- prevent duplicate launches through the QEMU runtime map
- recover stale exited runtime entries
- create missing disk images
- start QEMU
- capture stdout/stderr asynchronously
- mark the VM running after startup survives the initial failure window

Stop:

- sends `system_powerdown` through the QEMU monitor
- falls back to `quit`
- kills the process only if it does not exit after the graceful attempts
- marks the runtime stopped

Restart:

- if running, sends QEMU monitor reset
- if stopped, follows the normal start path

Crash detection:

- detects unexpected process exit
- marks runtime crashed
- stores exit code and log tail
- propagates state into the VM profile through periodic UI polling

## Logging Updates

QEMU stdout and stderr are captured into:

- in-memory adapter logs
- app-wide JSONL logs
- per-VM JSONL logs
- QEMU runtime log file at `<AegisVMData>/runtime/<vm-id>/qemu.log`

The UI log grid updates through backend log events, so QEMU process lines appear live while the VM is running.

## UI Updates

The desktop shell now includes:

- backend target `Mock` or `QEMU`
- editable ISO path with browse support
- start, stop, and restart controls
- QEMU validation button
- QEMU launch preview button
- live backend log feed
- periodic runtime polling for VM state changes

The poller updates selected VM state, boot progress, running count, and dashboard rows every two seconds.

## Error Handling Rules

- Missing QEMU blocks start with a launch validation error.
- Missing `qemu-img.exe` blocks disk creation when a missing disk must be created.
- Missing ISO blocks start when an ISO path is configured.
- Duplicate start returns the existing running runtime instead of launching another process.
- Immediate QEMU exit is treated as a failed start.
- Unexpected process exit becomes `Crashed`.
- Stop escalates from graceful ACPI shutdown to monitor quit to kill.
- Deleting a QEMU-backed profile stops the runtime before deleting profile metadata.

## Supported Boot Inputs

- ISO boot through `-cdrom`
- attached qcow2 disk metadata through `-drive`
- CPU allocation through `-smp`
- RAM allocation through `-m`
- basic NAT networking through QEMU user-mode networking
- UEFI firmware through `-bios` when edk2/OVMF is detected

## Test Checklist

1. Install QEMU for Windows or set `AEGISVM_QEMU_PATH` and `AEGISVM_QEMU_IMG_PATH`.
2. Build with `dotnet build AegisVM.slnx -m:1`.
3. Run with `dotnet run --project "src\aegisvm-ui\AegisVM.Desktop.csproj"`.
4. Create a VM through the wizard with CPU, RAM, disk size, NAT network, and an ISO path.
5. Select the VM and set backend target to `QEMU`.
6. Click `Save Backend`.
7. Click `Validate QEMU` and confirm QEMU path/version are shown.
8. Click `Preview Launch` and confirm the command includes ISO, disk, CPU, RAM, NAT, and optional firmware.
9. Click `Start`.
10. Confirm QEMU opens externally and the VM reaches firmware/installer boot.
11. Confirm logs appear in the UI.
12. Click `Start` again and confirm no duplicate QEMU process launches.
13. Click `Restart` and confirm the VM resets or starts if stopped.
14. Click `Stop` and confirm QEMU exits safely.
15. Close QEMU externally and confirm the app reports `Crashed`.
16. Switch backend target back to `Mock` and confirm mock start/stop still works.

## Next Task

MVP Task 6 should focus on reliability hardening and tests:

- injectable QEMU path detection for automated tests
- launch-plan unit tests
- fake process runner seam for lifecycle tests
- failed-start regression tests
- stop escalation tests
- duplicate launch tests
- profile state persistence tests after QEMU exit
