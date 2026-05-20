# Phase 17 Production Packaging, Installer, Updates, and Release Readiness

Phase 17 turns AegisVM from a development project into a product-shaped Windows desktop application. The goal is not to silently modify the host. The goal is a clean, explainable install path with safe dependency handling, portable mode, updates, support bundles, migrations, and uninstall behavior.

## Success Condition

A user can install AegisVM, complete first-run setup, point the app at a QEMU backend, create and run a VM, update the app, export logs, and uninstall while preserving VM data by default.

## Release Architecture

```text
release manifest
  -> build artifacts
  -> signing checks
  -> installer or portable zip
  -> first-run setup
  -> dependency locator
  -> migration runner
  -> update channel
  -> support bundle exporter
  -> safe uninstall
```

The desktop product owns packaging, configuration, migration, diagnostics export, and update policy. Backends remain replaceable. QEMU is the first production backend, but the installer must not hard-code QEMU as the platform identity.

## Installer Plan

Use two deliverables:

- MSIX/App Installer path for a polished per-user install and future update channels.
- Portable zip path for immediate no-installer use, testing, and support scenarios.

MSIX is the preferred first installer because it gives Windows-native app identity, signing, install/uninstall management, and App Installer update paths. A future MSI/WiX path can be added if a production driver, service, or machine-wide component becomes unavoidable.

Installer rules:

- Install only app binaries, app assets, and release metadata.
- Do not include VM disks, ISOs, logs, profiles, or crash reports.
- Do not silently install QEMU, Windows optional features, certificates, or drivers.
- Never install AegisVMCore research drivers through the production installer.
- Block update/uninstall while VMs are running.

## Portable Mode Layout

Portable mode is activated by `portable.aegisvm` beside `AegisVM.Desktop.exe`.

```text
AegisVM/
  AegisVM.Desktop.exe
  portable.aegisvm
  AegisVMData/
    profiles/
    vms/
    disks/
    logs/
    runtime/
    exports/
    updates/
    crash-reports/
    migrations/
    plugins/
```

Installed mode stores app-owned data under `%LOCALAPPDATA%\AegisVM`. Portable mode stores app-owned data under `AegisVMData` beside the executable.

## First-Run Setup Flow

1. Choose or confirm data root.
2. Detect backend options.
3. Locate QEMU from per-VM config, app-local backend folder, `AEGISVM_QEMU_HOME`, `PATH`, or a user-selected folder.
4. Check `qemu-system-x86_64.exe`, `qemu-img.exe`, OVMF firmware, disk space, and Windows virtualization features.
5. Show missing dependency warnings and manual repair actions.
6. Create default folders and settings.
7. Explain support bundles and keep upload disabled by default.

The first-run wizard should be useful even when the backend is missing. It should explain what is missing and leave the app usable for profile editing, diagnostics, and release checks.

## Dependency Checker

Dependency checks are represented in `ReleaseReadinessService` and the release manifest.

Required now:

- Windows 11 host target.
- Writable data root.
- QEMU executable.
- `qemu-img`.

Recommended now:

- OVMF firmware for UEFI guests.
- Windows Hypervisor Platform when WHPX acceleration is selected.
- Enough disk space for VM disks and snapshots.

Future gated:

- Signed AegisVMCore driver package.
- Driver installer and uninstall flow.
- Backend-specific redistributable package verification.

## Backend Installer and Locator

The backend setup flow should locate, not hide, dependencies.

Locator order:

1. Per-VM configured backend path.
2. App-local `backends/qemu` folder.
3. `AEGISVM_QEMU_HOME`.
4. `PATH`.
5. User-selected folder stored in settings.

The app may later offer a guided download page, but actual install must remain explicit. This avoids surprising system changes and keeps QEMU replaceable.

## Update Architecture

Phase 17 defines versioned release channels:

- `dev`
- `alpha`
- `beta`
- `stable`
- `lts`

Initial policy:

- Alpha uses notify-only updates.
- Beta/stable can use App Installer update checks after package identity and signing are settled.
- Updates are blocked while VMs are running.
- Config backup is created before migration.
- App rollback never rolls back VM disk writes automatically.

The release manifest records artifact hashes, package paths, update policy, and migration steps. Future in-app updates should verify the manifest and artifact checksums before staging.

## Config Migration System

Every config migration needs:

- source schema version.
- target schema version.
- backup-before-run flag.
- deterministic transform rules.
- validation rules.
- rollback guidance.

The first migration creates the release, update, crash-report, and migration folders. Later migrations can move backend settings, plugin manifests, update channel preferences, and first-run completion state.

## Log and Crash Export Bundle

`ReleaseReadinessService.CreateSupportBundleAsync` creates local support bundles under the export directory.

Included by default:

- logs.
- diagnostics.
- VM profile JSON.
- settings JSON.
- support bundle manifest.

Excluded by default:

- VM disks.
- ISOs.
- memory dumps.
- runtime disk folders.
- anything requiring automatic upload.

Crash upload is not enabled in Phase 17. Export is local and user-controlled.

## Signing Checklist

Required before stable:

- Authenticode-sign `AegisVM.Desktop.exe` and shipped DLLs.
- Sign MSIX/App Installer packages.
- Verify package publisher identity matches the certificate subject.
- Timestamp signatures.
- Publish SHA-256 checksums for portable archives.
- Sign or secure the release manifest.

Driver signing remains separate:

- Research/test drivers stay out of production installers.
- Production kernel drivers require a signed driver package and explicit user consent.
- Driver uninstall must be separate, visible, and recoverable.

## Folder Layout

```text
docs/
  22-phase-17-production-packaging-release.md
  specs/
    release-manifest.schema.json
tools/
  release/
    README.md
    Build-Portable.ps1
    Check-ReleaseReadiness.ps1
    aegisvm-release.sample.json
src/
  aegisvm-host/
    ReleaseModels.cs
    ReleaseReadinessService.cs
artifacts/
  portable/
  installers/
```

Runtime data folders now include:

- `release`
- `updates`
- `crash-reports`
- `migrations`

## Coding Order

1. Add release manifest schema and sample.
2. Add portable publish script.
3. Add release readiness service.
4. Add local support bundle export.
5. Add first-run setup UI.
6. Add backend setup page.
7. Add migration runner.
8. Add MSIX packaging project or pipeline.
9. Add update channel manifest support.
10. Add uninstall preservation UX.

## Testing Checklist

- Build debug and release.
- Publish portable zip.
- Launch portable build from a non-admin folder.
- Confirm portable data goes under `AegisVMData`.
- Launch installed/developer build and confirm data goes under `%LOCALAPPDATA%\AegisVM`.
- Validate release manifest sample.
- Validate missing QEMU warnings.
- Create a VM profile after first run.
- Boot a VM through the QEMU backend after install.
- Export support bundle and verify no disk or ISO files are present.
- Update from previous config schema with backup.
- Uninstall while preserving VM data by default.

## Known Blockers

- No MSIX packaging project exists yet.
- No trusted production code-signing certificate is configured.
- Update URLs are placeholders.
- QEMU redistribution/version pinning still needs legal and operational review.
- Driver signing is research-only and not part of production install.
- First-run setup UI is planned but not implemented yet.

## Official References

- [MSIX overview](https://learn.microsoft.com/en-us/windows/msix/overview)
- [Sign an app package with SignTool](https://learn.microsoft.com/en-us/windows/win32/appxpkg/how-to-sign-a-package-using-signtool)
- [Windows driver signing tutorial](https://learn.microsoft.com/en-us/windows-hardware/drivers/install/windows-driver-signing-tutorial)
- [.NET app publishing](https://learn.microsoft.com/en-us/dotnet/core/deploying/)
