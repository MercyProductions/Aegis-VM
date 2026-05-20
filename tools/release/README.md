# Release Tooling

Phase 17 introduces release scaffolding without forcing system changes.

## Portable Build

```powershell
.\tools\release\Build-Portable.ps1 -Version 0.17.0-beta.8 -Channel beta
```

Add `-Zip` to produce a portable archive under `artifacts\portable`.

The script writes `portable.aegisvm` beside `AegisVM.Desktop.exe`, which activates portable data mode through `AegisPaths`.

## Installer Staging

```powershell
.\tools\release\Build-InstallerStaging.ps1 -Version 0.17.0-beta.8 -Channel beta
```

This creates a per-user installer staging folder under `artifacts\installer-staging\AegisVM` and writes `install-layout.json`.
It does not install binaries, QEMU, Windows features, certificates, or drivers.

## Release Readiness Check

```powershell
.\tools\release\Check-ReleaseReadiness.ps1
```

Use `-SkipBuild` when you only want to validate the release schema, sample manifest, and safety rules.

## Manifest

`aegisvm-release.sample.json` is a release-channel contract. It records artifacts, dependency probes, update policy, migrations, uninstall rules, and support-bundle policy.

The manifest intentionally keeps dependency installation opt-in. QEMU, Windows optional features, certificates, and future drivers must never be installed silently.

## Repair and Uninstall

```powershell
.\tools\release\Repair-AegisVM.ps1
.\tools\release\Repair-AegisVM.ps1 -Apply
.\tools\release\Uninstall-AegisVM.ps1
```

Repair previews by default and only creates missing app-owned folders when `-Apply` is supplied.
Uninstall previews by default, preserves VM data by default, and refuses user-data deletion unless both `-RemoveUserData` and `-ConfirmUserDataRemoval` are supplied.
