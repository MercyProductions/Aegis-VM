# Beta Bug Triage Rules

These rules decide whether a bug blocks beta, becomes a known limitation, or is postponed.

## Severity

`blocker`

- Corrupts VM disks, snapshots, profiles, settings, or user exports.
- Silently deletes or modifies user data.
- Starts duplicate QEMU processes for one VM.
- Leaves a VM in a state that cannot be recovered through the UI or documented local cleanup.
- Installs drivers, certificates, QEMU, or Windows features without explicit consent.

`critical`

- Prevents common VM creation, boot, stop, or recovery flows.
- Breaks support bundle export or includes sensitive data by default.
- Crashes the app during normal setup, boot, snapshot, network, or installer flows.
- Produces misleading state after backend crash or failed start.

`high`

- Blocks a major workflow but has a safe documented workaround.
- Causes repeated failed starts but no data loss.
- Makes diagnostics unclear enough that support cannot triage the issue.

`medium`

- Annoying reliability or UX bug with a clear workaround.
- Template, recommendation, or warning text is incomplete but not dangerous.

`low`

- Cosmetic issue, documentation gap, or non-blocking polish defect.

## Status

- `open`: not fixed and not accepted.
- `mitigated`: partial fix exists, but the release decision still needs review.
- `fixed`: implemented and verified.
- `accepted`: known limitation allowed for beta with no data-loss or security risk.
- `deferred`: postponed outside beta; cannot be blocker or critical.

## Release-Blocker Criteria

Block beta if any condition is true:

- Any open or mitigated `blocker` issue exists.
- Any open `critical` issue exists.
- Any accepted issue has data-loss or security risk.
- Any required QA suite is `fail`, `blocked`, or not run in final RC mode.
- Support bundle can include disks, ISOs, memory dumps, credentials, or private guest data by default.
- Installer, repair, or uninstall can delete user data without explicit confirmation.
- App can launch duplicate backend processes for the same VM.
- Snapshot restore can run while the VM is active.
- Config corruption can crash the app on startup.
- Native AegisVMCore code is exposed in production UI or installer.

## Postpone Instead Of Fixing In Beta

Postpone when:

- The feature is not required for safe QEMU-backed VM management.
- Fixing it requires native hypervisor, embedded display, guest tools, drivers, or broad rewrites.
- The workaround is simple and documented.
- The bug is cosmetic and does not affect setup, boot, stop, storage, snapshots, networking, support export, or uninstall.

## Existing Technology Preference

Use existing tools for beta:

- QEMU for execution.
- qemu-img for qcow2 disk and snapshot operations.
- Windows app data conventions for storage.
- PowerShell scripts for packaging smoke tests.
- Local zip support bundles for diagnostics.

Do not build custom installer services, custom update daemons, driver installers, or native virtualization paths for beta.

## Triage Flow

1. Reproduce the issue from a clean profile or a copied VM.
2. Classify severity by user impact and data/security risk.
3. Attach evidence: logs, support bundle manifest, launch plan, profile JSON, screenshot, or command output.
4. Decide: fix now, accept with mitigation, or defer.
5. Update `tools/qa/aegisvm-beta-known-issues.sample.json` or the release-specific known issues file.
6. Re-run `tools/qa/Check-BetaReleaseCandidate.ps1`.
