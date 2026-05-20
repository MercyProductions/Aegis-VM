# Beta QA Matrix

Record results in a copy of `tools/qa/aegisvm-beta-qa-run.sample.json`. Evidence should be a log export, support bundle manifest, screenshot, launch plan, metrics report, or clear manual note.

## Regression Test Checklist

| ID | Scenario | Expected Result | Evidence |
| --- | --- | --- | --- |
| REG-001 | Build solution | Build succeeds without errors | build log |
| REG-002 | Parse all schemas | Every JSON schema parses | command output |
| REG-003 | Launch app with clean data root | First-run setup appears | screenshot or note |
| REG-004 | Create/edit/delete mock VM | Dashboard updates and persists state | profile JSON |
| REG-005 | Import/export VM profile | Imported profile validates or fails safely | export file |
| REG-006 | Export support bundle | Bundle excludes disks, ISOs, memory dumps | bundle manifest |

## VM Boot Test Matrix

| ID | Guest | Firmware | Disk | Network | Expected Result | Evidence |
| --- | --- | --- | --- | --- | --- | --- |
| BOOT-001 | Ubuntu current LTS installer | UEFI if firmware found, BIOS fallback | qcow2 32 GB | NAT | Reaches installer UI or serial/log equivalent | launch plan, logs |
| BOOT-002 | Lightweight Linux ISO | BIOS | qcow2 16 GB | NAT | Boots to installer/live environment | logs, screenshot |
| BOOT-003 | Windows 11 installer | UEFI | qcow2 80 GB | NAT | Reaches first installer screen or clear unsupported-driver note | logs, event timeline |
| BOOT-004 | Missing ISO | Any | qcow2 | NAT | Start is blocked before QEMU launch | diagnostics |
| BOOT-005 | Missing disk path | Any | missing disk | NAT | Start is blocked before QEMU launch | diagnostics |
| BOOT-006 | Duplicate start | Any | qcow2 | NAT | Duplicate launch is prevented | event log |
| BOOT-007 | Restart after failed boot | Any | qcow2 | NAT | Failed state recovers without stale lockfile | runtime folder listing |

## Snapshot Restore Test Matrix

| ID | Scenario | Expected Result | Evidence |
| --- | --- | --- | --- |
| SNAP-001 | Create qcow2 snapshot while stopped | Snapshot metadata and qemu-img state are recorded | metadata, qemu-img output |
| SNAP-002 | Restore qcow2 snapshot while stopped | Restore completes and integrity check passes | logs, metadata |
| SNAP-003 | Delete snapshot metadata/backend snapshot | Snapshot disappears and disk remains valid | logs |
| SNAP-004 | Restore while running | Restore is blocked with warning | UI warning |
| SNAP-005 | Missing snapshot metadata | Error is reported without app crash | diagnostics |
| SNAP-006 | Raw disk snapshot attempt | Unsupported operation is blocked | warning |

## Networking Test Matrix

| ID | Scenario | Expected Result | Evidence |
| --- | --- | --- | --- |
| NET-001 | NAT mode no port forwards | Launch plan uses QEMU user networking | launch preview |
| NET-002 | TCP port forward valid | Launch plan contains hostfwd rule | launch preview |
| NET-003 | TCP port conflict | Validation blocks start or rule save | diagnostics |
| NET-004 | Invalid address/port | Validation explains the problem | UI warning |
| NET-005 | Host-only unavailable | State is explained; no unsafe fallback | network diagnostics |
| NET-006 | Bridged unavailable | State is explained; no unsafe fallback | network diagnostics |

## Installer And Uninstaller Tests

| ID | Scenario | Expected Result | Evidence |
| --- | --- | --- | --- |
| INST-001 | Build portable zip | Zip exists and contains `portable.aegisvm` | artifact path |
| INST-002 | Launch portable build | Data root is local `AegisVMData` | setup screenshot |
| INST-003 | Build installer staging | `install-layout.json` and `AppxManifest.xml` are created | artifact paths |
| INST-004 | Repair preview | No changes are made; JSON report lists checks | command output |
| INST-005 | Repair apply on empty data root | App-owned folders are created only | repair report |
| INST-006 | Uninstall preview | User data is preserved by default | command output |
| INST-007 | User-data deletion guard | Script refuses deletion without explicit confirmation | command output |

## Config Corruption Tests

| ID | Scenario | Expected Result | Evidence |
| --- | --- | --- | --- |
| CFG-001 | Invalid `settings.json` | App preserves corrupt file and loads defaults | backup path, log |
| CFG-002 | Schema 1 settings | App migrates to schema 2 with backup | migration report |
| CFG-003 | Corrupt VM profile | Profile is quarantined; other VMs load | corrupt folder |
| CFG-004 | Missing disk metadata | VM remains visible and start is blocked safely | diagnostics |
| CFG-005 | Invalid release manifest | Readiness script fails clearly | command output |

## Crash Recovery Tests

| ID | Scenario | Expected Result | Evidence |
| --- | --- | --- | --- |
| CRASH-001 | Kill QEMU process | VM state becomes crashed and logs capture exit | event timeline |
| CRASH-002 | App closes during stopped VM | Reopen preserves profiles and logs | profile/log files |
| CRASH-003 | App closes during running VM | Reopen reports runtime state and recovery actions | diagnostics |
| CRASH-004 | Stale runtime lockfile | Cleanup is offered or performed safely | runtime logs |
| CRASH-005 | Failed QEMU path | Start is blocked with backend setup action | backend diagnostics |

## Long-Session Stability Tests

| ID | Scenario | Expected Result | Evidence |
| --- | --- | --- | --- |
| LONG-001 | One VM runs 4 hours | App remains responsive; metrics continue | metrics report |
| LONG-002 | 20 start/stop cycles | No duplicate process, stale lock, or state drift | event export |
| LONG-003 | Logs during long run | Log files remain readable and bounded enough for support | log export |
| LONG-004 | Support export after long run | Export completes and excludes sensitive artifacts | bundle manifest |

## Performance Baseline Tests

| ID | Measurement | Target For Beta | Evidence |
| --- | --- | --- | --- |
| PERF-001 | App cold start to dashboard | Record baseline, investigate obvious regressions | stopwatch/log |
| PERF-002 | Backend health check | Record baseline with/without QEMU installed | setup log |
| PERF-003 | Launch plan generation | Should be effectively immediate for typical profiles | launch preview timing |
| PERF-004 | VM start click to QEMU process | Record baseline; fail only on hangs/crashes | event timeline |
| PERF-005 | Idle app CPU while VM stopped | No sustained busy loop | Task Manager/process metrics |
| PERF-006 | Metrics/log viewer responsiveness | UI remains usable with long logs | manual note |

## Evidence Storage

Use local files only:

- `exports/` for log, support, and metrics bundles.
- `diagnostics/` for backend and network reports.
- `migrations/applied/` for migration evidence.
- `tools/qa/` or a release evidence folder for completed QA JSON.

Do not attach VM disks, ISOs, memory dumps, license secrets, or private guest data unless a separate explicit support process asks for them.
