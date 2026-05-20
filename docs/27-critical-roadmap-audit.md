# Critical Roadmap Audit

This audit reviews the full Phases 1-20 roadmap with a conservative engineering lens. The goal is to prevent AegisVM from becoming an unstable, overcomplicated virtualization science project.

The short version: build a polished QEMU/WHPX-backed VM manager first. Delay almost everything else. Keep native AegisVMCore research isolated. Do not write custom storage, networking, GPU, guest tools, or kernel code unless existing technology cannot solve the product problem.

## Executive Verdict

The roadmap has a strong architectural instinct: backend abstraction, QEMU first, native research isolated, safety gates, and observability. The danger is scope inflation. The original 20 phases describe enough work for a serious multi-year engineering organization, not a single linear product roadmap.

Most of the value is in a reliable control plane:

- VM profile management.
- Safe QEMU launch plans.
- Disk/ISO/runtime folder management.
- Clear diagnostics.
- Reliable lifecycle controls.
- Simple snapshots.
- Good logs.
- Good UX.
- Packaging and support export.

Most of the risk is in trying to own low-level virtualization too early:

- direct WHP VMM
- kernel drivers
- custom device model
- custom storage format
- custom networking
- custom guest tools
- virtual GPU
- passthrough
- plugin marketplace
- licensing/account infrastructure before product fit

## Unrealistic Goals

These goals are unrealistic for the first product cycle:

- Replacing VirtualBox end-to-end while also building a custom hypervisor.
- Booting Windows on AegisVMCore in any near-term production sense.
- Building a custom virtual GPU or GPU acceleration layer.
- Building stable passthrough on Windows as a desktop product.
- Building reliable native storage and snapshots before the QEMU-backed app is mature.
- Building a third-party plugin ecosystem before there is a stable internal API.
- Building advanced guest tools before basic VM execution and recovery are boring.
- Building direct WHP/Hyper-V/native backends in parallel with QEMU MVP.
- Shipping native drivers in a commercial installer before years-level safety evidence.

Windows guest support through QEMU is realistic. Windows guest support through a custom hypervisor is not an MVP, beta, or near-term commercial milestone.

## Engineering Traps

### Too-Generic Backend Abstraction

An abstraction that tries to cover QEMU, WHP, Hyper-V, KVM, and AegisVMCore equally will become vague and leaky.

Simplification: model the actual product operations:

- validate environment
- create disk
- build launch plan
- start process/session
- stop process/session
- query state
- capture logs
- report capabilities

Do not expose vCPU, memory, device, MMIO, or hypervisor concepts in the production manager API until a real second backend needs them.

### Snapshot Ambition

Snapshots are a data-loss trap. QEMU supports multiple styles, but mixing internal snapshots, external overlays, running VMs, UEFI vars, and multiple disks can get messy fast.

Simplification:

- MVP: no snapshots or only metadata placeholder.
- Beta: powered-off snapshots only.
- First implementation: copy/clone disk and config, or use qemu-img overlays only when VM is stopped.
- Delay live snapshots indefinitely.

### Console Embedding

Embedding a QEMU display window into WPF can become a time sink. Input capture, focus, DPI, fullscreen, crash behavior, and multi-monitor behavior are all fragile.

Simplification:

- MVP: external QEMU display.
- Beta: optional VNC/SPICE viewer if it is stable.
- Delay custom display pipeline.
- Never block VM lifecycle work on embedded console polish.

### Networking Overreach

Host networking on Windows is a maintenance-heavy space. Bridged, host-only, firewall rules, TAP adapters, Hyper-V switches, DHCP, DNS, and port conflicts can burn months.

Simplification:

- MVP: QEMU user-mode NAT only.
- Beta: port forwarding.
- Advanced: host-only or bridged through existing Windows/QEMU/Hyper-V mechanisms.
- Avoid custom network drivers.

### Native Hypervisor Gravity

The custom hypervisor work is interesting and dangerous. It can consume the project and still not produce a better product for users.

Simplification:

- Treat AegisVMCore as a lab.
- Do not integrate it into the desktop app.
- Do not promise production native virtualization.
- Do not let research milestones block product releases.

### Plugin System Too Early

A plugin system creates compatibility, security, docs, versioning, and support obligations.

Simplification:

- MVP/Beta: no third-party plugins.
- Use internal feature modules.
- Add manifest and permissions only when there is a real plugin use case.
- Native driver access should stay blocked.

### Productization Too Early

Licensing, accounts, offline validation, feature tiers, and update infrastructure are real work. Building them before a useful beta risks wasted effort.

Simplification:

- MVP: no licensing.
- Beta: feature flags only.
- Production: simple offline license file if needed.
- Delay accounts and paid tiers until users prove demand.

## Unnecessary Complexity To Remove

Remove from MVP:

- plugin system
- licensing
- update system
- embedded console
- templates gallery
- scheduled snapshots
- advanced networking
- backend benchmarking
- hybrid backend
- custom storage
- custom guest tools
- AegisVMCore integration
- advanced resource graphs
- crash upload
- GPU/rendering mode selection

Remove from Stable Beta:

- direct WHP backend
- Hyper-V VM management backend
- native storage backend
- native network backend
- marketplace plugins
- enterprise policy
- live snapshots
- live migration
- GPU acceleration
- passthrough

Keep as docs/research only:

- AegisVMCore Windows boot
- native virtual GPU
- native block device
- native NAT stack
- native guest agent
- driver-based introspection

## Scalability And Maintenance Risks

The largest scalability risk is not VM count. It is state complexity:

- VM configs can drift from disk/runtime state.
- Snapshot chains can become unmanageable.
- QEMU arguments can become untestable.
- Logs can become noisy but not useful.
- Multiple backend modes can multiply bugs.
- Plugin compatibility can freeze bad APIs.

Mitigation:

- Keep one stable backend path until it is boring.
- Keep config schemas small and versioned.
- Generate launch plans from structured data.
- Store per-VM runtime state separately from desired config.
- Prefer explicit validation over magic repair.
- Add test fixtures for launch plans and profile migrations.

## Security Risks

High-risk areas:

- command injection or unsafe QEMU args
- support bundles leaking disks, paths, keys, tokens, or logs
- VM disks being modified while running
- snapshot restore over active state
- plugins controlling lifecycle or disks
- automatic update tampering
- driver install/uninstall
- custom networking and firewall mutation
- guest tools file sharing

Mitigation:

- Build commands from argument arrays, not shell strings.
- Preview support bundle manifest.
- Exclude disks/ISOs/memory dumps by default.
- Use powered-off-only destructive disk operations.
- No plugins until permission enforcement exists.
- No silent installs.
- No automatic uploads.
- No production drivers.

## Performance Bottlenecks

Near-term bottlenecks:

- QEMU acceleration availability.
- Disk image format and cache mode.
- Windows Defender scanning VM disks.
- Running logs/metrics on UI thread.
- Excessive polling for process metrics.
- Large log files.
- Snapshot clone time.

Do not try to solve these with a custom hypervisor first. Solve them with:

- WHPX detection and clear diagnostics.
- sane QEMU defaults.
- async process/log handling.
- bounded logs.
- background metrics sampling.
- optional Defender exclusion guidance, not automatic mutation.
- disk operation progress and cancellation.

## Architecture Mistakes To Avoid

- Making the backend interface look like a hypervisor API instead of a VM manager API.
- Letting UI know QEMU argument details.
- Letting QEMU-specific config leak into the generic VM profile without an extension section.
- Treating telemetry as a dumping ground instead of a small event model.
- Putting support, licensing, updates, plugins, and native hypervisor work on the MVP path.
- Building custom drivers because they are interesting, not because the product cannot work without them.
- Treating AegisVMCore as inevitable production backend.

## Revised Roadmap

### Stage 1: Lean MVP

Goal: boot real VMs through QEMU/WHPX with a clean manager.

Build:

- VM profile schema.
- Config store.
- Dashboard.
- Basic create/edit/delete.
- ISO picker.
- Disk creation through `qemu-img`.
- QEMU detection.
- WHPX availability detection.
- Launch plan preview.
- Start/stop/restart.
- External display mode.
- Backend logs.
- Basic diagnostics.
- Mock backend tests.
- QEMU launch-plan tests.

Do not build:

- snapshots
- plugins
- licensing
- embedded console
- custom backend
- advanced networking
- product updater

### Stage 2: Usable Beta

Goal: make simple Windows/Linux test VMs reliable.

Build:

- VM creation wizard.
- OS presets.
- Powered-off snapshot by disk/config clone.
- Disk manager for create/attach/detach/delete.
- Basic resize only if qemu-img path is safe.
- Port forwarding for NAT.
- Log filtering.
- Config backup/restore.
- Support bundle export.
- Crash report export.
- Failed-start recovery.

Do not build:

- live snapshots
- bridged networking unless user demand is clear
- custom guest tools
- plugin marketplace
- native backend integration

### Stage 3: Polished Workstation

Goal: become better than a basic VM launcher for daily local testing.

Build:

- template profiles
- clone VM
- import/export profile
- monitoring history
- advanced QEMU options with guardrails
- VNC/SPICE console if stable
- backend health dashboard
- dependency repair assistant
- portable build and installer
- docs and troubleshooting

Delay:

- scheduled automation
- backend benchmark scoring
- Hyper-V direct backend
- team/enterprise controls

### Stage 4: Commercial Readiness

Goal: ship cleanly and support users without heroic debugging.

Build:

- signed installer
- signed update manifests
- portable archive
- release notes
- support bundle manifest preview
- config migration runner
- uninstall cleanup
- feature flags
- minimal offline license file only if needed

Delay:

- online accounts
- complex tiers
- marketplace
- remote management

### Stage 5: Research Lane

Goal: learn whether AegisVMCore is viable, without risking the product.

Build only in `research/AegisVMCore`:

- driver capability detection
- safe load/unload
- VMX/SVM init
- tiny guest execution
- exit logging
- Linux serial boot progress
- device experiments

Do not integrate with production until:

- dedicated test hosts pass long-run tests
- driver signing exists
- fallback to QEMU is automatic
- no production disk can be touched
- native route can be disabled permanently

## Simplified MVP

The MVP should be smaller than the current plan:

- One production backend: QEMU.
- One acceleration path: WHPX when QEMU supports it.
- One network mode: QEMU user-mode NAT.
- One display strategy: external QEMU window.
- One disk format: qcow2.
- One safe lifecycle: stopped, starting, running, stopping, crashed.
- One logging path: per-VM backend log plus app event log.
- One diagnostics page: QEMU, qemu-img, WHPX, UEFI, disk space, RAM.

MVP success is not "beautiful virtualization platform." MVP success is "I can repeatedly create, boot, stop, and debug a simple VM without touching the command line."

## Recommended Architecture Adjustments

### Make QEMU The Product Baseline

Treat QEMU as the stable execution substrate, not a temporary embarrassment. The product can still be valuable if it gives QEMU a better UI, safer config model, better diagnostics, and better workflows.

### Narrow The Backend Interface

Use:

- `ValidateEnvironment`
- `GetCapabilities`
- `CreateDisk`
- `BuildLaunchPlan`
- `Start`
- `Stop`
- `Kill`
- `QueryState`
- `ReadLogs`

Delay:

- attach live device
- hypercalls
- VM exit introspection
- memory inspection
- native metrics

### Split Config Into Stable And Backend-Specific Sections

Use stable fields for:

- name
- OS type
- CPU count
- RAM
- disks
- ISO
- boot mode
- network mode

Use backend extension fields for:

- QEMU machine type
- accelerator
- display mode
- device model
- cache mode
- monitor port

### Replace Custom Systems With Existing Technology

Rely on:

- QEMU for VM execution.
- qemu-img for disk creation/conversion.
- qcow2/raw for disk images.
- OVMF bundled/discovered firmware for UEFI.
- QEMU user-mode NAT for MVP networking.
- QEMU guest agent before custom guest tools.
- SPICE/VNC before custom display capture.
- Windows installer technology and code signing instead of custom update plumbing.

## High Risk vs Low Risk Feature Map

| Feature | Risk | Recommendation |
| --- | --- | --- |
| VM profiles | Low | Build first |
| QEMU launch plan | Low-medium | Build first with tests |
| QEMU process monitor | Low-medium | Build first |
| External display | Low | MVP |
| WHPX detection | Low | MVP diagnostics |
| User-mode NAT | Low | MVP |
| Powered-off disk clone snapshot | Medium | Beta |
| qemu-img resize/compact | Medium | Beta with guardrails |
| VNC/SPICE embedded viewer | Medium | Workstation |
| Port forwarding | Medium | Beta |
| Bridged networking | High | Delay |
| Live snapshots | High | Avoid |
| Plugin marketplace | High | Delay heavily |
| Online licensing/accounts | Medium-high | Delay |
| Direct WHP VMM | Very high | Research only |
| AegisVMCore driver | Critical | Research only |
| Native storage writes | Critical | Research only |
| GPU passthrough | Critical | Do not pursue for this product path |
| Stealth/anti-detection | Unacceptable | Never build |

## Worth Building vs Not Worth Building

### Worth Building

- QEMU profile manager.
- Launch plan preview.
- Diagnostics that explain why a VM will not boot.
- Safe disk creation and attachment.
- Powered-off snapshots.
- Support bundle export.
- Simple templates.
- Port forwarding UI.
- Import/export profiles.
- Crash/recovery flow.
- Good docs.

### Maybe Worth Building Later

- VNC/SPICE embedded console.
- Advanced QEMU tuning UI.
- Host-only networking through existing adapters.
- QEMU guest agent integration.
- Simple offline license file.
- Internal plugin API for first-party modules.
- Backend comparison reports.

### Probably Not Worth Building

- Custom disk image format.
- Custom NAT implementation.
- Custom guest tools before using QEMU guest agent.
- Custom virtual GPU.
- Hyper-V VM manager backend unless users specifically demand managing Hyper-V VMs.
- Full plugin marketplace.
- Account system before commercial traction.
- Direct WHP VMM for production.

### Never Worth Building

- Stealth features.
- Anti-detection features.
- Hidden kernel components.
- Silent driver installation.
- Automatic upload of private VM evidence.
- Any feature that mutates host networking/security without explicit user action.

## Expected Maintenance Burden

Low burden:

- profile editor
- launch plan generation
- static diagnostics
- mock backend
- docs

Medium burden:

- QEMU detection across installs
- VM lifecycle recovery
- qemu-img disk operations
- support bundle redaction
- installer and update metadata
- UI state for logs and metrics

High burden:

- snapshots
- embedded console
- networking beyond NAT
- advanced tuning UI
- plugin API compatibility
- guest agent integration

Extreme burden:

- kernel drivers
- direct WHP VMM
- native storage
- native networking
- Windows guest compatibility on AegisVMCore
- GPU acceleration and passthrough

## Likely Failure Points

- QEMU path and firmware path detection.
- Command argument escaping and validation.
- Stuck or orphaned QEMU processes.
- VM state mismatch after crash.
- Disk files locked by QEMU.
- Snapshot restore while a VM is active.
- qcow2 chain confusion.
- Host has insufficient RAM or disk space.
- WHPX unavailable due to Windows feature state.
- Network mode promises more than QEMU user-mode NAT provides.
- UI blocks while reading process logs.
- Support bundle accidentally includes sensitive paths or files.
- Config migration corrupts profiles.
- Roadmap pulls the team into AegisVMCore before QEMU app is stable.

## Full Team vs Solo Development

Solo developer can realistically build:

- Lean MVP.
- QEMU manager.
- Basic wizard.
- Basic diagnostics.
- Powered-off snapshot clone.
- Disk manager with limited operations.
- Portable build.
- Docs.

Solo developer should avoid:

- custom hypervisor production work
- driver development beyond learning experiments
- advanced networking
- plugin marketplace
- online licensing
- embedded console if it destabilizes the timeline
- GPU work

Small team required:

- stable beta
- installer/update system
- support bundle polish
- broad Windows host compatibility
- advanced QEMU tuning
- long-run test automation

Full engineering team required:

- direct WHP VMM
- production kernel drivers
- native device model
- native storage/networking
- Windows guest support outside QEMU
- commercial plugin ecosystem
- enterprise release pipeline

## Recommended Priorities

Priority 1:

- QEMU backend reliability.
- Profile/config validation.
- Process lifecycle correctness.
- Clear diagnostics.
- Safe disk operations.
- UI responsiveness.

Priority 2:

- Wizard.
- Powered-off snapshots.
- Support bundle.
- Config backup/migration.
- Manual docs.
- Portable packaging.

Priority 3:

- Templates.
- Port forwarding.
- Monitoring history.
- VNC/SPICE console if practical.
- Installer/signing.

Priority 4:

- Feature flags.
- Offline license file.
- Advanced tuning.
- Host-only networking.
- Release/update flow.

Priority 5:

- AegisVMCore research, entirely separate.
- Backend comparison.
- Hybrid experiments.

## Revised Production Roadmap

### Release 0.1: Internal MVP

Scope:

- QEMU manager.
- VM profiles.
- ISO and disk management.
- external display.
- logs.
- diagnostics.

Exit:

- boot and stop a simple Linux VM five times in a row.
- boot a Windows installer ISO far enough to prove firmware/disk path.
- recover cleanly from missing QEMU, missing ISO, and duplicate launch.

### Release 0.2: Usable Alpha

Scope:

- creation wizard.
- OS presets.
- better settings.
- crash recovery.
- config backups.
- first support bundle export.

Exit:

- non-developer can create a VM from ISO and understand errors.

### Release 0.3: Beta Candidate

Scope:

- powered-off snapshots.
- disk manager.
- port forwarding.
- log filters.
- portable build.
- basic docs.

Exit:

- simple Windows/Linux testing VMs are usable for daily testing.

### Release 0.4: Stable Beta

Scope:

- reliability suite.
- installer draft.
- support bundle manifest preview.
- migration tests.
- template clone.

Exit:

- no known data-loss bugs in supported workflows.

### Release 1.0: Production QEMU Workstation

Scope:

- signed installer.
- portable build.
- update manifest validation.
- support docs.
- privacy/security docs.
- release gates.
- no production native driver.

Exit:

- user can install, create, run, debug, export support info, update, and uninstall cleanly.

### Research Releases

Scope:

- AegisVMCore harness only.
- no production integration.
- dedicated test host only.

Exit:

- research milestones are useful only if they do not destabilize the QEMU product path.
