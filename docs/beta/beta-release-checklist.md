# Beta Release Checklist

This checklist is the beta readiness gate for the QEMU/WHPX-backed AegisVM desktop app. It is intentionally conservative: a beta release can have known limitations, but it cannot have known data-loss, silent host modification, or crash-loop recovery defects.

## Entry Criteria

- Planning scope is frozen for beta.
- QEMU remains the only production execution backend.
- AegisVMCore and native hypervisor work remain experimental and outside the production installer.
- VM profiles, disks, logs, snapshots, support bundles, release manifests, and settings schemas are versioned and documented.
- A current known issues tracker exists under `tools/qa`.
- A current QA run file exists under `tools/qa` or release evidence storage.

## Automated Gates

Run these before manual QA:

```powershell
dotnet build AegisVM.slnx -m:1 -v:minimal
Get-ChildItem -Path "docs\specs" -Filter "*.json" | ForEach-Object { Get-Content -LiteralPath $_.FullName -Raw | ConvertFrom-Json | Out-Null; $_.Name }
.\tools\release\Check-ReleaseReadiness.ps1 -SkipBuild
.\tools\product\Check-Productization.ps1 -SkipBuild
.\tools\qa\Check-BetaReleaseCandidate.ps1 -SkipBuild -AllowIncompleteManualSuites
```

Final RC review removes `-AllowIncompleteManualSuites` after the QA run file is complete.

## Manual Gates

- Create a fresh profile and complete first-run setup.
- Validate QEMU detection with valid paths, missing paths, and manually selected paths.
- Create one Linux VM from template and one Windows installer VM from template.
- Create and attach a qcow2 disk.
- Boot from ISO and stop cleanly.
- Force a backend crash and confirm state, logs, and recovery guidance.
- Create, restore, and delete supported snapshots while powered off.
- Confirm snapshot restore is blocked while running.
- Exercise NAT, port forwarding conflict detection, and unavailable network modes.
- Export logs, metrics, and support bundle.
- Verify support bundle excludes disks, ISOs, memory dumps, and private VM contents.
- Run portable build and installer staging build.
- Run repair/uninstall scripts in preview mode.
- Run config corruption tests.
- Run long-session and start/stop-loop tests.

## Exit Criteria

- No open `blocker` or `critical` known issues.
- No accepted known issue carries data-loss or security risk.
- All required QA suites are `pass` or documented `warning`.
- Every `warning` has mitigation, owner, and target release.
- No failed or blocked QA case remains.
- Support bundle redaction is verified.
- Installer/uninstaller flows preserve VM data by default.
- Release notes and known limitations are current.

## Beta Release Decision

Beta-ready means:

- Normal user mistakes are handled without crashes or data loss.
- Bad paths and bad configs produce actionable errors.
- Repeated starts/stops do not leave stale locks or duplicate QEMU processes.
- Snapshot operations are safe and conservative.
- Networking changes are explainable and recoverable.
- Installer and portable flows do not silently modify the host.
- Diagnostics are good enough for support without developer access to the machine.

It does not mean:

- Production signing is complete.
- Guest performance is fully optimized.
- Embedded display is implemented.
- Native AegisVMCore is production-ready.
- QEMU is bundled or installed automatically.
