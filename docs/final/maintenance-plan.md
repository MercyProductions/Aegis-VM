# Maintenance Plan

The maintenance plan keeps AegisVM operable after the initial build. It separates routine product care from high-risk native virtualization work.

## Weekly

- Review crash reports and backend failure logs.
- Review failed-start and duplicate-launch events.
- Review backend migration warnings.
- Update known issues.
- Confirm product docs still match the app.

## Monthly

- Review the threat model.
- Audit plugin permission rules.
- Review dependency versions.
- Review QEMU/backend compatibility notes.
- Review support bundle exclusions.
- Check stale roadmap items.

## Every Release Candidate

- Run all check scripts.
- Build the main solution.
- Build the AegisVMCore research solution if included in validation.
- Build portable artifact.
- Validate release manifest.
- Validate product schemas.
- Validate backend migration policy.
- Validate consolidation policy.
- Review release notes.
- Export a dry-run support bundle and inspect the manifest.

## Before Native Driver Promotion

- Run driver unload stress tests.
- Verify all processors leave virtualization state cleanly.
- Verify IOCTL authorization.
- Verify signing path.
- Verify explicit install and uninstall.
- Verify fallback to QEMU-only mode.
- Review crash dump and telemetry policy.

## Ownership

- Platform owner: architecture, backend abstraction, profile lifecycle, roadmap.
- Release owner: installer, portable artifacts, update manifest, signing checklist.
- Security owner: threat model, plugin permission policy, support export privacy.
- Driver owner: AegisVMCore driver research, IOCTL safety, unload behavior.
- Docs owner: quick start, troubleshooting, support guide, release notes.

## Maintenance Principle

QEMU-only reliability takes priority over native feature expansion. Native work that destabilizes the product path must be isolated, disabled, or reverted behind fallback policy.
