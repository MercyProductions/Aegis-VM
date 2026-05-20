# Release Readiness Checklist

This checklist defines the minimum bar for a stable AegisVM release.

## Build Gates

- `dotnet build AegisVM.slnx -m:1` passes.
- AegisVMCore research solution builds when included in release validation.
- No production project depends on research-only driver binaries.
- Portable publish completes without hidden dependency installation.

## Schema And Policy Gates

- Release manifest schema validates.
- Productization schemas validate.
- Backend migration schema validates.
- Platform consolidation schema validates.
- Sample policy files remain parseable JSON.

## Backend Gates

- QEMU detection reports clear status.
- Launch plans are previewable.
- Missing dependency warnings are actionable.
- VM runtime folders are per-VM.
- Backend logs are captured.
- Crash state is user-visible.
- QEMU fallback remains available when hybrid mode is enabled.

## Data Safety Gates

- Config backup is created before migration.
- Migration has dry-run support.
- Snapshot restore safety checks are present.
- Disk and ISO paths are validated.
- Support bundle export excludes disks and ISOs by default.

## Security Gates

- Production artifacts are signed.
- Update manifest is signed.
- No silent driver installation.
- Native driver features are hidden from stable channel.
- Sensitive plugin permissions are default-deny.
- Support evidence export is local and previewable.

## Documentation Gates

- Quick start is current.
- Troubleshooting guide includes backend dependency failures.
- Privacy/security documentation names support bundle exclusions.
- Release notes describe known blockers and migration notes.
- Known remaining risks are included.

## Stable Release Blockers

Block stable release if any of these are true:

- Build fails.
- Schema or policy validation fails.
- Production signing is missing.
- Support bundles can include sensitive data by default.
- Installer silently installs a driver.
- QEMU fallback is unavailable in a release that exposes hybrid/native options.
- Crash recovery can lose VM disk data.
