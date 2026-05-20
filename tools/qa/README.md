# Beta QA Tooling

This folder contains release-candidate governance artifacts. It does not run guest operating systems automatically; it validates that required evidence, issue tracking, and release gates are present.

## Beta RC Check

```powershell
.\tools\qa\Check-BetaReleaseCandidate.ps1 -AllowIncompleteManualSuites
```

Use `-AllowIncompleteManualSuites` for planning and CI smoke checks. Remove it for the final beta RC review after the manual QA run is filled in.

## Known Issues

`aegisvm-beta-known-issues.sample.json` is the starting tracker. For a real release candidate, copy it to a dated file and update each issue with current severity, status, owner, mitigation, and target release.

Rules:

- Open `blocker` or `critical` issues block the beta release.
- Accepted issues cannot carry data-loss or security risk.
- Any issue that can corrupt VM profiles, disks, snapshots, settings, or support exports is a release blocker.

## QA Run Evidence

`aegisvm-beta-qa-run.sample.json` contains every required suite for beta readiness. For the final run, copy it to a dated file and replace `not-run` statuses with `pass`, `warning`, `fail`, or `blocked` plus evidence paths.
