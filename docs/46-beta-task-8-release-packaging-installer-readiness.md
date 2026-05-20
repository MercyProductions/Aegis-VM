# Beta Task 8: Release Packaging and Installer Readiness

## Scope

Beta Task 8 makes AegisVM installable in a disciplined way without pretending the app is already a signed commercial release. It adds versioned settings migration, installer staging, portable build versioning, repair/uninstall scripts, release-channel metadata, and setup UI visibility for install state.

It does not silently install QEMU, Windows optional features, certificates, drivers, or future AegisVMCore components.

## Files Changed

- `src/aegisvm-host/MvpAppSettings.cs`
  - Bumps app settings to schema version 2 and records install mode, data root, migration time, and repair check time.
- `src/aegisvm-host/ConfigMigrationService.cs`
  - Adds schema migration with settings backups and migration reports.
- `src/aegisvm-host/MvpVmManager.cs`
  - Runs settings migration during load, stamps install context, persists migrated settings, and records repair checks.
- `src/aegisvm-host/ReleaseReadinessService.cs`
  - Adds migration, support export, and settings schema checks to release readiness.
- `src/aegisvm-ui/MvpSetupWindow.xaml`
  - Adds install mode, settings schema, migration status, and a Release & Repair tab.
- `src/aegisvm-ui/MvpSetupWindow.xaml.cs`
  - Adds support bundle export from setup and human-readable release repair guidance.
- `tools/release/Build-Portable.ps1`
  - Adds version/channel parameters for deterministic portable archive naming.
- `tools/release/Build-InstallerStaging.ps1`
  - Creates installer staging output and an `install-layout.json` manifest.
- `tools/release/Repair-AegisVM.ps1`
  - Adds preview-first repair for app-owned folders and backend path checks.
- `tools/release/Uninstall-AegisVM.ps1`
  - Adds preview-first uninstall that preserves user VM data by default.
- `tools/release/installer/AppxManifest.template.xml`
  - Adds an MSIX/App Installer manifest template for future signed packaging.
- `tools/release/aegisvm-release-channels.sample.json`
  - Adds release-channel metadata and update safety rules.
- `docs/specs/mvp-app-settings.schema.json`
  - Updates the persisted settings contract.
- `docs/specs/release-install-layout.schema.json`
  - Defines the installer staging layout contract.
- `docs/specs/release-channels.schema.json`
  - Defines release-channel metadata.

## Folder Layout

Installed mode:

- `%LOCALAPPDATA%\Programs\AegisVM` for app binaries after a real installer is introduced.
- `%LOCALAPPDATA%\AegisVM` for profiles, VM folders, disks, logs, exports, diagnostics, release metadata, updates, crash reports, migrations, and backups.

Portable mode:

- `portable.aegisvm` beside `AegisVM.Desktop.exe`.
- `AegisVMData` beside the executable for all app-owned data.

Custom mode:

- `AEGISVM_HOME` points AegisVM at an explicit app data root.

## Migration Rules

- Settings schema 1 migrates to schema 2 on load.
- The old settings file is backed up under `migrations/settings-backups`.
- Migration reports are written under `migrations/applied`.
- Migration never touches VM disk images, ISO files, or snapshots.
- Corrupted settings still fall back to safe defaults and are preserved in backups.

## Installer Design

- `Build-InstallerStaging.ps1` publishes the WPF app and writes `install-layout.json`.
- `AppxManifest.template.xml` is a future MSIX/App Installer template, not a signed production package yet.
- Stable installers require signed binaries, signed package metadata, checksums, and real update endpoints before distribution.
- Backend dependency installation remains explicit and user-controlled.

## Repair and Uninstall Rules

- Repair previews by default and only creates missing app-owned folders when `-Apply` is supplied.
- Repair does not install QEMU or change Windows optional features.
- Uninstall previews by default.
- User data is preserved by default.
- User data deletion requires both `-RemoveUserData` and `-ConfirmUserDataRemoval`.
- Future driver cleanup must use a separate signed-driver uninstall path.

## Testing Checklist

1. Build the solution.
2. Validate all JSON schemas under `docs/specs`.
3. Run release readiness validation with `-SkipBuild`.
4. Run `Build-Portable.ps1 -Zip` and confirm `portable.aegisvm` exists in the published folder.
5. Run `Build-InstallerStaging.ps1` and confirm `install-layout.json` and `AppxManifest.xml` are created.
6. Launch the app with no settings file and confirm setup shows schema `2 / 2`.
7. Load an old schema 1 settings file and confirm it migrates, backs up the old file, and writes a migration report.
8. Run backend check and confirm Last Repair Check updates.
9. Export a support bundle from setup and confirm disks, ISOs, and memory dumps are absent.
10. Run repair/uninstall scripts without `-Apply` and confirm they preview only.

## Next Task

Beta Task 9 should focus on beta hardening and release-candidate review: QA matrices, known issue tracking, blocker criteria, and evidence-based release gates. Keep driver installation, native hypervisor integration, and automatic dependency installers out of the beta lane.
