# Beta Task 9: Beta Hardening and Release Candidate Review

## Scope

Beta Task 9 adds the release-candidate review system for the QEMU-backed beta. It turns hardening into checklists, QA matrices, issue triage, release-blocker rules, and a validation script.

It does not add new VM features. The purpose is to stabilize the app and make beta readiness measurable.

## Files Changed

- `docs/beta/beta-release-checklist.md`
  - Defines beta entry criteria, automated gates, manual gates, exit criteria, and beta decision rules.
- `docs/beta/qa-matrix.md`
  - Defines regression, boot, snapshot, networking, installer, corruption, crash recovery, long-session, and performance baseline matrices.
- `docs/beta/bug-triage-rules.md`
  - Defines severity/status rules, release blockers, deferral rules, and triage flow.
- `docs/specs/beta-known-issues.schema.json`
  - Defines the known issues tracker schema.
- `docs/specs/beta-qa-run.schema.json`
  - Defines the QA run/evidence schema.
- `tools/qa/aegisvm-beta-known-issues.sample.json`
  - Starts the known issues tracker with accepted beta limitations.
- `tools/qa/aegisvm-beta-qa-run.sample.json`
  - Provides the required QA suite template.
- `tools/qa/Check-BetaReleaseCandidate.ps1`
  - Validates required beta RC artifacts, issue severity rules, QA suite coverage, release readiness, productization readiness, schemas, and optional build.
- `tools/qa/README.md`
  - Explains how to use the beta QA artifacts.

## Beta Release Checklist

The beta RC checklist is in `docs/beta/beta-release-checklist.md`.

Minimum gate:

```powershell
dotnet build AegisVM.slnx -m:1 -v:minimal
Get-ChildItem -Path "docs\specs" -Filter "*.json" | ForEach-Object { Get-Content -LiteralPath $_.FullName -Raw | ConvertFrom-Json | Out-Null; $_.Name }
.\tools\release\Check-ReleaseReadiness.ps1 -SkipBuild
.\tools\product\Check-Productization.ps1 -SkipBuild
.\tools\qa\Check-BetaReleaseCandidate.ps1 -SkipBuild -AllowIncompleteManualSuites
```

Final RC review removes `-AllowIncompleteManualSuites` after manual QA evidence is filled in.

## QA Matrix

Required suites:

- full regression checklist
- VM boot matrix
- snapshot restore matrix
- networking matrix
- installer/uninstaller matrix
- config corruption matrix
- crash recovery matrix
- long-session stability matrix
- performance baseline matrix

Each suite has explicit cases, expected results, and evidence requirements in `docs/beta/qa-matrix.md`.

## Bug Triage Rules

Release blockers:

- open or mitigated blocker issue
- open critical issue
- accepted issue with data-loss or security risk
- failed or blocked required QA suite
- support bundle leaking disks, ISOs, memory dumps, credentials, or private guest data by default
- installer/repair/uninstall deleting user data without explicit confirmation
- duplicate backend process for one VM
- active snapshot restore
- startup crash from config corruption
- AegisVMCore exposed in production UI or installer

## Known Limitations

Allowed for beta:

- Production signing is not configured yet.
- QEMU acquisition remains manual.
- Embedded display is not implemented.
- Guest agents are not implemented.
- Native AegisVMCore remains isolated research.
- Performance baseline is recorded, not aggressively optimized.

Not allowed for beta:

- Known data-loss bugs.
- Known security-sensitive support export leaks.
- Silent host modification.
- Hidden driver installation.
- Snapshot restore while VM is active.
- Config corruption that crashes startup.

## Next Phase After Beta

After beta passes, the next phase should be Release Candidate stabilization:

1. Run the full QA matrix on a clean Windows 11 host.
2. Fix or explicitly accept all warnings.
3. Generate dated QA run and known issue files.
4. Produce release notes from the accepted known issues.
5. Add signing/checksum infrastructure before any stable release claim.

Do not move native hypervisor work, guest tools, embedded rendering, or automatic dependency installation into the beta closure phase.
