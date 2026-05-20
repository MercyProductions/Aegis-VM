# MVP Task 10 Final Polish and Release Candidate Cleanup

## Scope

Task 10 keeps the MVP in execution mode. It does not add new virtualization features. It makes the current QEMU-backed manager easier to set up, diagnose, recover, and hand off for release-candidate testing.

## Implemented Files

- `src/aegisvm-host/MvpAppSettings.cs`
- `src/aegisvm-host/MvpVmManager.cs`
- `src/aegisvm-ui/MvpSetupWindow.xaml`
- `src/aegisvm-ui/MvpSetupWindow.xaml.cs`
- `src/aegisvm-ui/MainWindow.xaml`
- `src/aegisvm-ui/MainWindow.xaml.cs`
- `docs/specs/mvp-app-settings.schema.json`

## User-Facing Changes

- First-run setup dialog appears when `settings.json` has not been completed.
- Setup window stores preferred backend, QEMU executable paths, update channel, and local telemetry preference.
- Backend check validates QEMU, `qemu-img`, UEFI firmware detection, WHPX availability, and release-candidate folder readiness.
- Main header shows app version and setup/support actions.
- Empty VM dashboard state explains the first action.
- Logs can be exported to a local zip.
- Support bundle export creates a local diagnostics zip and excludes disks, ISOs, and memory dumps.
- VM profile config backup and restore are available from the selected VM action area.

## Settings Schema

`settings.json` lives at the AegisVM data root.

```json
{
  "schemaVersion": 1,
  "firstRunCompleted": true,
  "preferredBackend": "qemu",
  "qemuSystemPath": "C:\\Program Files\\qemu\\qemu-system-x86_64.exe",
  "qemuImgPath": "C:\\Program Files\\qemu\\qemu-img.exe",
  "updateChannel": "alpha",
  "enableDeveloperTelemetry": true,
  "lastBackendCheckUtc": "2026-05-19T00:00:00Z"
}
```

## Storage Layout

- `settings.json`: local MVP app settings.
- `backups/{vmId}/*.profile.json`: profile-only config backups.
- `exports/aegisvm-logs-*.zip`: local log exports.
- `exports/aegisvm-support-*.zip`: local support bundles.
- `updates/staging`, `updates/manifests`, `release/manifests`, `migrations/applied`: update-ready folder placeholders.

## Safety Rules

- Support bundles do not include VM disks, ISO files, or memory dumps.
- Config restore refuses active VM states and restores metadata only.
- Corrupt `settings.json` is preserved under `backups/settings-corrupt-*.json`, then safe defaults are loaded.
- Setup never installs QEMU, drivers, certificates, or Windows optional features.
- Update folders are scaffolding only; no automatic updater is active in the MVP.

## Release Candidate Checklist

- Fresh launch with no `settings.json` shows first-run setup.
- Backend check explains missing QEMU clearly.
- QEMU paths saved in setup are used by launch preview and boot.
- Create VM, attach ISO/disk, switch backend to QEMU, preview launch, start, stop.
- Export logs and verify the zip contains only logs plus manifest.
- Export support bundle and verify it excludes `.qcow2`, `.raw`, `.iso`, and dumps.
- Backup selected VM config, edit profile, restore backup, confirm disk images were not touched.
- Corrupt `settings.json`, relaunch, confirm safe defaults and preserved corrupt copy.
- Build passes with zero warnings.

## Known Limitations

- The setup window stores QEMU paths but does not download or install QEMU.
- Support bundle export is local-only; there is no upload workflow.
- Config backup does not snapshot disks or memory.
- Update folders exist, but update manifest signing and installer integration remain post-MVP work.
- Embedded VM display remains deferred; the MVP uses external QEMU display mode.

## Next Task

Move to Stable Beta planning only after the MVP release candidate survives repeated install-like launches, QEMU path setup, VM boot/stop cycles, diagnostics export, and config restore tests.
