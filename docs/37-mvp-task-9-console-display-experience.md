# MVP Task 9 - VM Console and Display Experience

## Scope

Task 9 adds the first usable VM console experience for the QEMU-backed MVP. It uses QEMU's external display window and does not attempt embedded rendering, SPICE/VNC integration, framebuffer capture, or custom GPU/display work.

## Files Created

- `src/aegisvm-host/MvpConsoleStatus.cs`
- `docs/37-mvp-task-9-console-display-experience.md`

## Files Edited

- `src/aegisvm-host/MvpVmManager.cs`
- `src/aegisvm-ui/MainWindow.xaml`
- `src/aegisvm-ui/MainWindow.xaml.cs`
- `docs/specs/mvp-vm-profile.schema.json`
- `README.md`

## Display Mode Design

The MVP supports the existing `ConsoleDisplayMode` values:

- `ExternalWindow`: QEMU opens its normal graphical display window.
- `ExternalFullscreen`: QEMU launches with `-full-screen`.
- `HeadlessLogsOnly`: QEMU launches with `-display none`; use serial/backend logs.

Fullscreen is a launch-time QEMU option in this MVP. Changing display mode while a VM is running saves the setting and requires a restart to apply.

## Console Status Model

`MvpConsoleStatus` reports:

- VM/backend state
- selected console mode
- whether external display is expected
- whether headless mode is active
- QEMU process id
- monitor port
- runtime folder
- QEMU log path
- serial log path
- QEMU log tail
- serial log tail
- display error detection result

Display error detection scans QEMU logs for common startup failures such as SDL/GTK initialization errors or missing display devices.

## UI Updates

The backend panel now includes a `Console` area:

- console mode selector
- `Save Mode`
- `Open Display`
- `Fullscreen`
- `Ctrl+Alt+Del`
- `Refresh`
- connection status
- keyboard/mouse capture notes
- fallback serial/log console viewer

The fallback console viewer shows `serial.log` first and QEMU/backend logs second.

## Error Handling Rules

- Mock backend reports that no graphical display exists.
- Headless mode blocks `Open Display`.
- `Open Display` starts a stopped QEMU VM in external display mode.
- Running QEMU VMs report that QEMU owns the external display window.
- Ctrl+Alt+Del is available only for running QEMU VMs.
- Display errors are surfaced from QEMU logs into console status.
- Fallback logs remain visible when display launch fails.
- Embedded rendering remains intentionally deferred.

## Test Checklist

1. Build with `dotnet build AegisVM.slnx -m:1`.
2. Run the app.
3. Select a QEMU-backed VM.
4. Set console mode to `ExternalWindow` and click `Save Mode`.
5. Click `Open Display`.
6. Confirm QEMU opens an external display window.
7. Confirm connection status shows process id and monitor port.
8. Click `Ctrl+Alt+Del` while the VM is running and confirm no app crash.
9. Switch to `ExternalFullscreen`, save, restart the VM, and confirm QEMU launch preview includes `-full-screen`.
10. Switch to `HeadlessLogsOnly`, save, restart, and confirm launch preview includes `-display none`.
11. Confirm `Open Display` refuses in headless mode with a clear message.
12. Review fallback console output for serial and QEMU logs.
13. Force a display failure if possible and confirm the error appears in console status.

## Next Task

MVP Task 10 should add focused automated tests and backend seams:

- console mode persistence tests
- launch plan tests for fullscreen/headless arguments
- console status tests with sample QEMU logs
- Ctrl+Alt+Del monitor-command tests with an injectable monitor client
- fallback log formatting tests
