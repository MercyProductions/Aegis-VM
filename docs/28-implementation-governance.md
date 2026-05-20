# Implementation Governance Mode

Planning mode is frozen. AegisVM now operates under implementation governance: execution, stability, maintainability, measurable progress, and clean iteration take priority over expanding the roadmap.

This document is the decision filter for all future work.

## Governing Principle

AegisVM should evolve like a serious engineering product:

- reliability over novelty
- clean architecture over cleverness
- observability over hidden behavior
- safe iteration over aggressive expansion
- existing proven technology over custom subsystems
- small testable changes over large speculative rewrites

## Default Decision

The default answer to new scope is "postpone" unless the work clearly improves the current QEMU/WHPX-backed product path.

Work can proceed only if it has:

- clear user value
- bounded implementation scope
- explicit owner
- clear API boundary
- defined failure behavior
- logging and diagnostics
- test coverage plan
- rollback or recovery path

## Work Classification

Every future task must be classified before implementation.

### MVP

Allowed only when it improves the first real milestone:

- create, edit, and validate VM profiles
- detect QEMU, qemu-img, OVMF, WHPX, RAM, disk space
- create disks
- attach ISO
- generate safe QEMU launch plans
- start, stop, restart, and recover VM processes
- show logs and basic state
- prevent duplicate launches
- keep UI responsive

### Beta

Allowed after MVP is stable:

- VM creation wizard
- powered-off snapshots
- basic disk manager
- support bundle export
- config backup and migration
- log filtering
- basic resource history
- port forwarding for QEMU NAT
- better diagnostics

### Experimental

Allowed only under `research/AegisVMCore` or an explicit experimental flag:

- direct WHP VMM work
- VMX/SVM driver work
- tiny guest execution
- firmware and Linux boot experiments
- native device/storage/network/display experiments
- backend comparison experiments

Experimental work must not block MVP, Beta, or production release.

### Future Research

Postpone indefinitely unless a real product need appears:

- GPU passthrough
- native virtual GPU
- live migration
- live snapshots
- custom disk format
- custom NAT stack
- marketplace plugins
- enterprise policy
- online account system
- Windows guest boot on AegisVMCore

### Never Production

These are disallowed:

- stealth features
- anti-detection features
- hidden drivers
- silent driver installation
- forced host networking changes
- automatic upload of logs, support bundles, profiles, disks, or crash reports
- active VM disk writes by multiple owners
- experimental native backend as the only recovery path
- unsigned plugin access to disk, lifecycle, backend, or driver operations

## Feature Decision Template

Before recommending or implementing any new feature, answer:

1. Track: MVP, Beta, Experimental, Future Research, or Never Production?
2. User value: what real user problem does this solve now?
3. Complexity: low, medium, high, or critical?
4. Benefit: low, medium, or high?
5. Technical debt: what debt does it add?
6. Maintenance burden: who owns it after merge?
7. Existing technology: can QEMU, qemu-img, OVMF, QEMU guest agent, VNC, SPICE, Windows installer tools, or existing OS APIs solve it?
8. Dependencies: what must exist first?
9. Security: what new boundary or abuse case appears?
10. Failure behavior: what happens when it fails?
11. Logging: what must be recorded?
12. Tests: what proves it works?
13. Rollback: how do we disable or recover?
14. Decision: build now, build later, research only, or reject?

If the answer is unclear, postpone.

## Subsystem Governance

### VM Profiles

Owner: host/config layer.

Boundary: UI edits profile drafts; host validates and saves; backends consume validated launch inputs.

API requirements:

- load profile
- validate profile
- save profile
- migrate profile
- backup profile before mutation

Failure behavior:

- invalid profile cannot launch
- migration failure restores backup
- missing files are warnings until launch

Logging:

- validation result
- migration result
- profile save failure

Testing:

- schema parse
- invalid path
- migration dry run
- backup restore

Rollback:

- restore prior profile backup

### Backend Adapter

Owner: backend layer.

Boundary: backend owns environment detection, launch plan construction, process control, and logs. UI never builds backend commands.

API requirements:

- validate environment
- get capabilities
- create disk
- build launch plan
- start
- stop
- kill
- query state
- read logs

Failure behavior:

- missing dependency produces actionable warning
- failed launch marks VM as crashed or stopped with reason
- duplicate launch is blocked

Logging:

- resolved executable paths
- launch plan ID
- process ID
- exit code
- stderr/stdout tail

Testing:

- missing QEMU
- invalid ISO
- invalid disk
- launch argument generation
- process exit detection

Rollback:

- stop process
- clear stale runtime state
- preserve disks and configs

### Storage

Owner: storage/catalog layer.

Boundary: storage tracks metadata and delegates image operations to `qemu-img` for production.

API requirements:

- create disk
- attach disk
- detach disk
- validate disk path
- inspect metadata

Failure behavior:

- locked disk blocks mutation
- missing disk blocks launch
- destructive operations require stopped VM

Logging:

- qemu-img command intent
- disk path
- operation result
- size and format

Testing:

- create qcow2
- attach/detach
- missing disk
- locked disk

Rollback:

- leave original disk untouched on operation failure
- restore metadata backup

### Snapshots

Owner: storage/snapshot layer.

Boundary: snapshots are powered-off only until explicitly proven otherwise.

API requirements:

- create powered-off snapshot
- list snapshots
- restore snapshot
- delete snapshot
- validate snapshot integrity

Failure behavior:

- running VM blocks restore
- missing disk blocks restore
- failed restore preserves current disk where possible

Logging:

- snapshot ID
- source disks
- target disks
- restore decision

Testing:

- create/restore/delete
- running VM safety block
- missing snapshot file
- config restore

Rollback:

- backup current profile before restore
- preserve failed restore evidence

### Networking

Owner: backend/network config layer.

Boundary: MVP networking is QEMU user-mode NAT. Host networking mutation is postponed.

API requirements:

- select NAT
- configure port forwarding
- validate port conflicts

Failure behavior:

- port conflict blocks launch
- unsupported mode falls back only with explicit user confirmation

Logging:

- network mode
- forwarded ports
- conflict detection

Testing:

- NAT launch args
- port conflict
- invalid port

Rollback:

- remove generated runtime network state
- preserve VM profile

### UI

Owner: desktop layer.

Boundary: UI presents state and sends intents. It does not perform disk mutation, process launch, or command construction directly.

API requirements:

- load dashboard model
- submit profile draft
- request lifecycle action
- show logs
- show diagnostics

Failure behavior:

- long-running work never blocks UI thread
- backend errors are visible and actionable

Logging:

- user action intent
- validation failure
- lifecycle request

Testing:

- dashboard smoke
- create/edit profile
- launch blocked state
- log viewer

Rollback:

- cancel pending draft
- recover from stale UI state by reloading host state

### Diagnostics And Support

Owner: host/diagnostics layer.

Boundary: diagnostics collect local evidence only. Support export is local and previewable.

API requirements:

- run health checks
- export support bundle
- preview bundle manifest
- redact sensitive fields

Failure behavior:

- failed check reports reason
- export failure leaves no partial sensitive bundle

Logging:

- check ID
- severity
- evidence path
- redaction result

Testing:

- missing QEMU
- missing OVMF
- low disk space
- support bundle exclusion

Rollback:

- delete partial bundle

### Plugins

Owner: plugin API layer.

Boundary: third-party plugins are postponed until permission enforcement exists.

API requirements before enablement:

- manifest validation
- permission evaluator
- signed plugin check for sensitive permissions
- audit log
- disable plugin

Failure behavior:

- invalid plugin is not loaded
- denied permission fails closed

Logging:

- plugin load
- permission grant
- permission denial

Testing:

- invalid manifest
- unsigned sensitive permission
- plugin crash isolation

Rollback:

- disable plugin
- remove plugin runtime state

### AegisVMCore

Owner: research lane.

Boundary: research only. No production dependency.

API requirements:

- separate harness commands
- no production launch path
- explicit unsafe gates

Failure behavior:

- failed research command does not affect production app
- driver experiments require dedicated test host

Logging:

- capability result
- driver load/unload
- VM exit event
- crash-safe cleanup result

Testing:

- research build
- harness schema
- driver unload
- dedicated host long-run tests

Rollback:

- unload driver
- disable experimental route
- keep QEMU-only path intact

## Complexity Budget

Low-complexity work is preferred when it improves the product path.

Allowed by default:

- validation
- diagnostics
- launch plan tests
- log clarity
- crash recovery
- config backup
- UI responsiveness

Requires strong justification:

- new backend
- new persistent format
- new host service
- new plugin API
- new network mode
- new automation system

Research only:

- kernel drivers
- direct hypervisor control
- native device model
- custom storage
- custom networking
- GPU work

## Release Gate Rule

No stable release if:

- build fails
- QEMU path detection is broken
- VM launch can corrupt config
- disk operation can run against active VM when it should not
- support bundle can include disks or ISOs by default
- installer silently changes host drivers or networking
- native experimental route is required for normal use

## Implementation Review Checklist

Every meaningful change should answer:

- What track does this belong to?
- What user value does it deliver?
- What files own the behavior?
- What API boundary changed?
- What happens when it fails?
- What logs prove what happened?
- What tests cover it?
- How can it be disabled or rolled back?
- Did it avoid custom implementation where existing technology works?

## Current Priority Order

1. QEMU backend reliability.
2. Profile and launch-plan validation.
3. Process lifecycle correctness.
4. Clear diagnostics.
5. Safe disk operations.
6. UI responsiveness.
7. Creation wizard.
8. Powered-off snapshots.
9. Support bundle.
10. Config migration and backups.

Everything else waits.
