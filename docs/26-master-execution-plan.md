# Master Execution Plan

This plan consolidates Phases 1-20 into one production roadmap. It is written for implementation: what to build first, what to delay, what stays experimental, what blocks release, and how the project moves from a polished QEMU/WHPX-backed VM manager toward long-term native virtualization research.

The custom hypervisor is not the first milestone. The first real milestone is a professional VM manager with backend-agnostic architecture and a working QEMU/WHPX path.

## Final Project Vision

AegisVM is a modern Windows virtualization workstation focused on predictable performance, clean UX, observability, modular backends, safe VM lifecycle control, and a long-term path toward native virtualization.

The product should feel like a premium VM environment:

- Fast profile creation and boot workflows.
- Clean VM dashboard, lifecycle controls, logs, timeline, diagnostics, and resource graphs.
- Reliable QEMU-backed execution first.
- Backend-neutral architecture so QEMU, WHPX, Hyper-V APIs, remote backends, and future AegisVMCore can coexist.
- Explicit safety boundaries around disks, snapshots, plugins, support bundles, drivers, and native hypervisor research.
- Native AegisVMCore work remains isolated until safety, testing, and fallback requirements are proven.

## Final Architecture Summary

```text
AegisVM Desktop UI
  |
  v
Host Orchestration Layer
  - VM profiles
  - lifecycle state machine
  - config validation
  - diagnostics
  - logging and telemetry
  - release/product/consolidation policy
  |
  v
Backend Abstraction Layer
  - IBackendAdapter
  - launch plans
  - capabilities
  - metrics
  - logs
  - fallback policy
  |
  +--> QEMU backend, production baseline
  +--> WHPX acceleration through QEMU, near-term performance path
  +--> Hyper-V/WHP adapters, future hosted backend
  +--> Hybrid native routes, experimental only
  +--> AegisVMCore adapter, future research integration only

Research Lane
  |
  +--> research/AegisVMCore
       - driver/controller/harness
       - VMX/SVM experiments
       - tiny guest lab
       - firmware and Linux boot research
       - device/storage/network/display research
       - never part of stable app until promoted through gates
```

## Product Tracks

1. MVP: polished QEMU/WHPX-backed VM manager.
2. Stable Beta: reliable daily-use workstation for simple Windows/Linux testing VMs.
3. Advanced Workstation: tuning, templates, automation, monitoring, networking, recovery.
4. Experimental AegisVMCore: isolated custom virtualization research and subsystem experiments.
5. Commercial Product Release: installer, updates, docs, licensing, support, security gates.

## Phase-by-Phase Checklist

| Phase | Track | Outcome | Release Status |
| --- | --- | --- | --- |
| 1 | MVP | Desktop shell, VM profiles, config, lifecycle states, mock backend, logs, telemetry | Required first |
| 2 | MVP | QEMU adapter, launch plans, ISO boot, disk creation, NAT, process logs | Required first |
| 3 | Stable Beta | creation wizard, snapshots, disk manager, reliability checks, diagnostics, UI polish | Required for beta |
| 4 | Advanced Workstation | backend selection, tuning, networks, templates, automation, monitoring, recovery | Beta-plus |
| 5 | Experimental AegisVMCore | research folder, driver notes, harness plan, future adapter design | Research only |
| 6 | Experimental AegisVMCore | minimal hypervisor prototype, driver skeleton, safe load/unload | Research only |
| 7 | Experimental AegisVMCore | tiny guest execution lab, vCPU, EPT/NPT plan, VM exits | Research only |
| 8 | Experimental AegisVMCore | firmware/boot research, memory map, motherboard model | Research only |
| 9 | Experimental AegisVMCore | minimal Linux boot path and serial output target | Research only |
| 10 | Experimental AegisVMCore | virtual hardware layer, device registry, timers, interrupts | Research only |
| 11 | Experimental AegisVMCore | storage persistence, block device, snapshot metadata | Research only |
| 12 | Experimental AegisVMCore | NAT/host-only/isolated networking research | Research only |
| 13 | Experimental AegisVMCore | guest agent, heartbeat, shared folder, clipboard, time sync | Research only |
| 14 | Experimental AegisVMCore | Windows guest compatibility research | Research only |
| 15 | Experimental AegisVMCore | framebuffer display and console design | Research only |
| 16 | Stable Beta plus Research | profiling, watchdogs, crash reports, reliability reports | Required before production |
| 17 | Commercial Product | installer, portable mode, dependencies, signing, updates, uninstall | Required for release |
| 18 | Commercial Product | licensing, docs, help, support bundles, feature flags | Required for release |
| 19 | Advanced plus Research | QEMU-only, hybrid, native experimental, fallback recovery | Required before native migration |
| 20 | Commercial Product | final audit, threat model, release gates, plugin rules, maintenance roadmap | Required before release |

## Dependency Order

Critical path:

1. Build the host app shell and backend abstraction.
2. Implement QEMU backend with safe launch plans.
3. Implement VM profile, disk, ISO, network, and settings persistence.
4. Add VM creation wizard and dashboard workflows.
5. Add reliability checks and diagnostics.
6. Add snapshots and disk manager for powered-off VMs.
7. Add release/package/support foundations.
8. Harden logging, telemetry, crash response, and config migration.
9. Add advanced workstation features.
10. Add productization and commercial release gates.
11. Continue AegisVMCore research in isolation.
12. Only after proven research, expose hybrid routes behind explicit flags.

Dependency rules:

- QEMU backend must work before WHPX tuning matters.
- Config validation must exist before automation.
- Disk safety must exist before snapshots are enabled.
- Support bundle redaction must exist before support workflows.
- Plugin permission enforcement must exist before third-party plugins.
- Driver signing and crash-safe unload proof must exist before native driver integration.
- Backend comparison tests must exist before native subsystem replacement.

## What Must Be Built First

Build these before any native hypervisor milestone:

- WPF desktop shell or equivalent native Windows UI.
- VM profile model and schema.
- `IBackendAdapter` and backend capability model.
- Mock backend for deterministic UI/lifecycle testing.
- QEMU backend adapter.
- QEMU path detection and dependency warnings.
- Per-VM folders for runtime, config, disks, logs, and snapshots.
- Safe launch plan builder and launch preview.
- ISO boot support.
- Disk creation through `qemu-img`.
- CPU/RAM/network config.
- VM state machine.
- Process monitoring and crash detection.
- Log console and event timeline.
- Diagnostics page.
- VM creation wizard.

## What Should Be Delayed

Delay these until the MVP and beta are stable:

- Native hypervisor integration into production app.
- GPU acceleration beyond basic display/console support.
- GPU passthrough.
- Live migration.
- Live snapshots.
- Complex bridged networking automation.
- Advanced Windows guest tools.
- Third-party plugin marketplace.
- Remote management service.
- Enterprise policy controls.
- Account/licensing enforcement that can block local usage.

## What Should Remain Experimental

Keep these in `research/AegisVMCore` until promotion gates pass:

- VT-x/AMD-V VMX/SVM initialization.
- Kernel driver loading and unload.
- VMCS/VMCB setup.
- Tiny guest execution.
- EPT/NPT memory management.
- Firmware boot experiments.
- Minimal Linux boot.
- Native virtual device model.
- Native storage writes.
- Native networking.
- Guest tools for native guests.
- Windows guest compatibility.
- Native display pipeline.
- Native performance profiler.

## What Should Never Enter Production

Never ship these:

- Stealth features.
- Anti-detection features.
- Hidden drivers.
- Silent kernel driver installation.
- Forced host networking changes.
- Forced update or dependency installation without consent.
- Automatic upload of support bundles, logs, crash reports, disks, or profiles.
- Guest disk or ISO inclusion in support bundles by default.
- Native driver access for unsigned or untrusted plugins.
- VM disk writes from two active owners at the same time.
- Experimental native backend as the only recovery path.

## MVP

MVP definition: a polished backend-agnostic VM manager that can create a VM profile, attach an ISO, create a virtual disk, allocate CPU/RAM, boot through QEMU with WHPX acceleration when available, show logs/status, and recover from common startup failures.

Estimated timeline: 8-12 weeks with 2-3 engineers. Add 4-6 weeks if the UI is built from scratch and no shared desktop framework exists.

### Required Features

- Desktop dashboard.
- Create/edit/delete VM profiles.
- JSON config store.
- VM lifecycle state machine.
- Mock backend.
- QEMU backend.
- QEMU path detection.
- Launch plan preview.
- ISO picker.
- Disk creation.
- CPU/RAM settings.
- NAT networking.
- UEFI firmware detection.
- Start/stop/restart/pause/resume where supported.
- Live backend logs.
- Basic CPU/RAM/process metrics.
- Diagnostics page.
- Settings page.
- Portable data folder support.

### Technical Blockers

- Reliable QEMU detection on Windows.
- Safe command generation.
- UEFI firmware path differences.
- Process cleanup after failed starts.
- Preventing duplicate launches.
- Config schema stability.
- Basic UI responsiveness while backend work runs.

### Testing Requirements

- Unit tests for profile validation.
- Unit tests for launch plan generation.
- Mock backend lifecycle tests.
- QEMU missing dependency test.
- Invalid ISO/disk path tests.
- Duplicate launch test.
- Process crash detection test.
- Manual boot smoke test with one Linux ISO and one Windows installer ISO.

### Success Criteria

- User can create a VM, attach ISO, create disk, boot QEMU, view logs, stop VM, and relaunch.
- App remains usable when QEMU is missing.
- No production feature depends on AegisVMCore.
- All VM launches go through backend abstraction.

### Coding Order

1. Define VM profile/domain models.
2. Define `IBackendAdapter`.
3. Implement config store.
4. Implement mock backend.
5. Build dashboard and editor UI.
6. Add logging/event timeline.
7. Implement QEMU discovery.
8. Implement QEMU launch plan builder.
9. Implement disk creation.
10. Implement process monitor.
11. Add diagnostics.
12. Add launch preview and error messages.
13. Add MVP smoke tests.

## Stable Beta

Stable Beta definition: AegisVM can realistically replace basic VirtualBox usage for simple Windows/Linux test VMs, with snapshots, disk management, diagnostics, recovery, and a polished VM creation flow.

Estimated timeline: 4-6 months total from project start with 3-5 engineers.

### Required Features

- VM creation wizard.
- OS templates and recommendations.
- Powered-off snapshots.
- Snapshot timeline and notes.
- Snapshot restore safety checks.
- Disk manager: create, attach, detach, resize, clone, compact when supported.
- Better console controls with external fallback.
- Backend health check.
- Virtualization support check.
- RAM/disk/network diagnostics.
- Failed boot detection.
- Stale runtime cleanup.
- Log filtering.
- Resource graphs.
- Crash report export.
- Config backups and migration.

### Technical Blockers

- Snapshot semantics with QEMU/qcow2.
- Safe disk resize/compact operations.
- Console embedding or reliable fallback.
- Accurate boot failure detection without guest tools.
- Diagnostics reliability across different Windows host setups.
- Avoiding data loss during snapshot restore.

### Testing Requirements

- Snapshot create/restore/delete tests on powered-off VMs.
- Disk attach/detach tests.
- Disk resize guard tests.
- Config backup and restore tests.
- Failed-start rollback tests.
- Diagnostics test suite.
- Long-run repeated start/stop test.
- UI smoke tests for wizard, dashboard, details, logs, and settings.

### Success Criteria

- User can create and run simple Windows/Linux testing VMs repeatedly.
- Snapshot restore never runs against an active VM.
- Disk operations are explainable and guarded.
- Backend crashes are detected and surfaced.
- Support bundle can be exported locally without disks or ISOs.

### Coding Order

1. Build VM creation wizard.
2. Add OS templates and recommended defaults.
3. Add snapshot metadata model.
4. Implement safe powered-off snapshot operations.
5. Add disk manager.
6. Add diagnostics module.
7. Add crash report model.
8. Add config backup/migration.
9. Add log filtering and event timeline.
10. Add UI polish and accessibility pass.
11. Run beta reliability suite.

## Advanced Workstation

Advanced Workstation definition: AegisVM becomes a serious virtualization workstation with tuning, templates, automation, virtual networks, monitoring, recovery, and backend comparison tools.

Estimated timeline: 6-9 months total from project start for the QEMU-backed workstation; 9-12 months if deeper networking and console embedding are included.

### Required Features

- Backend selection per VM.
- WHPX acceleration controls and checks.
- Backend fallback policy.
- Backend benchmark/scoring.
- CPU pinning options.
- Disk cache and IO thread settings.
- Network adapter model selection.
- Storage controller selection.
- Boot priority editor.
- Virtual network editor.
- NAT, host-only, isolated lab mode.
- Port forwarding rules.
- VM templates and cloning.
- Automation hooks.
- Scheduled snapshots.
- Monitoring history.
- Boot time and uptime tracking.
- Crash frequency tracking.
- Recovery assistant.

### Technical Blockers

- Safe backend fallback without corrupting state.
- QEMU monitor integration quality.
- Windows host networking complexity.
- Template cloning safety.
- Scheduling and automation security.
- Accurate metrics collection without guest tools.
- Preventing advanced settings from making profiles unbootable.

### Testing Requirements

- Backend fallback tests.
- Launch comparison tests.
- Network mode tests.
- Port forwarding tests.
- Template clone tests.
- Automation hook tests.
- Scheduled snapshot retention tests.
- Benchmark repeatability tests.
- Monitoring persistence tests.

### Success Criteria

- Advanced users can tune VMs without leaving the app.
- Broken tuning choices produce clear validation errors.
- Network modes are explicit and diagnosable.
- Templates reduce setup time.
- Automation cannot bypass safety checks.
- QEMU-only mode remains stable even when hybrid features exist.

### Coding Order

1. Add backend capability registry.
2. Add per-VM backend selection.
3. Add advanced settings drawer.
4. Add tuning validation.
5. Add virtual network editor.
6. Add template gallery.
7. Add clone flow.
8. Add automation hooks.
9. Add monitoring history.
10. Add backend benchmark.
11. Add fallback recovery UI.
12. Add regression suite.

## Experimental AegisVMCore

Experimental AegisVMCore definition: isolated native virtualization research that proves safe CPU virtualization, tiny guest execution, Linux boot progress, virtual devices, storage, networking, guest tools, display, and reliability before any production integration.

Estimated timeline: 12-24 months for meaningful native Linux guest progress; 24-36+ months for credible Windows guest work. This should run in parallel with product development, not block it.

### Required Features

- Separate research solution.
- Usermode controller and harness.
- Research-only WDK driver.
- Capability detection.
- Safe load/unload flow.
- VMX/SVM initialization.
- VMCS/VMCB setup.
- VM exit logging.
- Tiny guest execution.
- Guest memory and EPT/NPT mapping.
- Firmware and Linux boot research.
- Serial console.
- Minimal virtual motherboard.
- Basic block device.
- Basic networking model.
- Guest tools protocol.
- Windows compatibility checklist.
- Framebuffer display research.
- Profiling, watchdogs, and reliability reports.

### Technical Blockers

- Windows kernel driver safety.
- Host crash risk.
- Hyper-V/VBS conflicts.
- VMX/SVM per-CPU lifecycle correctness.
- EPT/NPT correctness.
- Interrupt/timer correctness.
- Device model complexity.
- Disk corruption risk.
- Windows guest compatibility complexity.
- Driver signing and release process.

### Testing Requirements

- Research solution build.
- Harness schema tests.
- Driver load/unload tests on dedicated test hosts.
- VMX/SVM init and cleanup tests.
- Tiny guest exit sequence tests.
- EPT/NPT fault tests.
- Linux boot serial output tests.
- Device model trap tests.
- Storage integrity tests.
- Network packet queue tests.
- Long-run host stability tests.

### Success Criteria

- AegisVMCore can initialize and unload without host instability.
- Tiny guest code can run and exit with register state logged.
- Linux can boot far enough to print serial output.
- Virtual devices produce deterministic logs.
- Native storage is never used on production disks until integrity is proven.
- Production app remains functional and unaffected.

### Coding Order

1. Keep research solution isolated.
2. Finish driver safety and IOCTL boundaries.
3. Prove VMX/SVM init/unload.
4. Prove tiny guest execution.
5. Add EPT/NPT mapping.
6. Add serial console path.
7. Add firmware/Linux boot plan.
8. Add minimal virtual devices.
9. Add storage read-only experiments first.
10. Add networking simulation before host integration.
11. Add guest tools only after Linux guest stability.
12. Add display fallback.
13. Add profiling and watchdogs.
14. Add backend adapter only as a gated experimental route.

## Commercial Product Release

Commercial Product Release definition: a clean installable product with stable QEMU-backed VM workflows, release signing, update system, documentation, support tooling, licensing/feature tiers, security policy, and maintenance gates.

Estimated timeline: 9-15 months total for a credible QEMU-backed commercial release with a small team; 18+ months if advanced networking, embedded console, and full commercial licensing are included.

### Required Features

- Windows installer.
- Portable build.
- First-run setup.
- Backend dependency checker.
- QEMU locator and repair assistant.
- Signed binaries and manifests.
- Update launcher integration.
- Config migration.
- Safe uninstall.
- Support bundle export.
- Quick start and troubleshooting docs.
- Privacy/security docs.
- Release notes system.
- Feature flags.
- License tiers and offline validation plan.
- Final security threat model.
- Plugin API rules.
- Release quality gates.

### Technical Blockers

- Code signing setup.
- Update manifest signing.
- Dependency installation policy.
- Support bundle privacy review.
- Config migration compatibility.
- License validation design.
- Installer rollback and uninstall safety.
- Clear separation from research drivers.

### Testing Requirements

- Installer install/upgrade/uninstall tests.
- Portable mode tests.
- Update dry-run tests.
- Config migration tests.
- Signed manifest verification tests.
- Dependency checker tests.
- Support bundle redaction tests.
- License file parse tests.
- Feature flag tests.
- Release candidate smoke suite.

### Success Criteria

- User can install, configure backend, create VM, boot VM, export support bundle, update app, and uninstall cleanly.
- No hidden driver install.
- No automatic support upload.
- Stable release is blocked if signing, schema validation, support export safety, or build health fails.
- Docs are good enough for self-service setup and troubleshooting.

### Coding Order

1. Finalize portable layout.
2. Build first-run setup.
3. Build dependency checker and QEMU locator.
4. Build support bundle export with manifest preview.
5. Build config migration runner.
6. Build installer.
7. Add signing pipeline.
8. Add update manifest validation.
9. Add docs/help center.
10. Add feature flag service.
11. Add license file parser.
12. Run release readiness gates.

## Staffing and Skill Requirements

Minimum practical team:

- 1 desktop application engineer: WPF/WinUI, UI state, app shell, accessibility, diagnostics UX.
- 1 backend/platform engineer: process management, QEMU integration, config, storage operations, lifecycle state.
- 1 QA/reliability engineer: smoke tests, regression tests, install tests, long-run VM testing.

Recommended serious team:

- 1 product/UX designer.
- 2 desktop engineers.
- 2 backend/platform engineers.
- 1 Windows systems engineer.
- 1 virtualization/hypervisor researcher.
- 1 QA automation engineer.
- 1 release/security engineer.
- 1 technical writer/support engineer.

AegisVMCore specialist skills:

- Windows kernel driver development.
- Intel VT-x and AMD-V.
- EPT/NPT memory virtualization.
- x86 interrupt/timer/APIC behavior.
- Firmware and Linux boot.
- Virtual device models.
- Crash dump analysis.
- Secure driver signing and deployment.

## Risk Assessment

| Risk | Severity | Track | Mitigation |
| --- | --- | --- | --- |
| QEMU detection and launch inconsistency | Medium | MVP | explicit path settings, diagnostics, launch preview |
| Snapshot or disk corruption | High | Beta | powered-off-only restore, backups, integrity checks |
| Windows host networking complexity | Medium | Advanced | start with NAT, add host-only/bridged slowly |
| Plugin abuse | High | Commercial | default-deny permissions, signed plugins, audit log |
| Support bundle privacy leak | High | Commercial | exclusions, manifest preview, no automatic upload |
| Unsigned or unsafe driver | Critical | AegisVMCore | research isolation, signing gate, no silent install |
| Host crash from native hypervisor bugs | Critical | AegisVMCore | dedicated test hosts, crash-safe unload, no production dependency |
| Scope creep into native hypervisor too early | Critical | All | QEMU MVP first, native research separate |
| Product release without signing/update safety | High | Commercial | release gates block stable |
| Hybrid backend state corruption | High | Advanced | one subsystem at a time, QEMU fallback, comparison tests |

## Realistic Timeline Estimates

Small team, focused scope:

- MVP: 8-12 weeks.
- Stable Beta: 4-6 months total.
- Advanced Workstation: 6-9 months total.
- Commercial Product Release: 9-15 months total.
- AegisVMCore meaningful Linux progress: 12-24 months parallel.
- AegisVMCore Windows guest credibility: 24-36+ months parallel.

Solo developer estimate:

- MVP: 3-5 months.
- Stable Beta: 8-12 months.
- Advanced Workstation: 12-18 months.
- Commercial Release: 18-24 months.
- Native hypervisor research: multi-year.

## Release Definitions

### MVP Release

MVP can ship to internal testers when:

- VM profiles work.
- QEMU backend boots a VM.
- Launch preview and logs exist.
- Missing dependency warnings are clear.
- Stop/crash handling works.
- The app does not depend on AegisVMCore.

### Stable Beta Release

Beta can ship to external testers when:

- Wizard, snapshots, disk manager, diagnostics, support bundle, and crash reporting are reliable.
- Simple Windows/Linux test VM workflows work repeatedly.
- QEMU-only mode is stable.
- Known limitations are documented.

### Production Release

Production can ship when:

- Installer and portable build are stable.
- Artifacts are signed.
- Update manifest validation exists.
- Support bundles are privacy-safe.
- Config migrations are backed up and tested.
- Release/product/backend/consolidation checks pass.
- Native driver features are absent or clearly research-gated.

## Long-Term Expansion Plan

After production release:

1. Improve QEMU console integration.
2. Add stronger guest tools for QEMU-backed VMs.
3. Improve advanced networking with clear diagnostics.
4. Add team/enterprise policy only after local product is stable.
5. Add plugin SDK after permission enforcement exists.
6. Add hybrid backend comparison tools.
7. Promote native subsystems one at a time only after comparison and fallback tests pass.
8. Continue AegisVMCore Linux boot work before Windows guest work.
9. Treat GPU acceleration and passthrough as separate advanced research programs.
10. Keep QEMU-only fallback until native backend has years-level reliability evidence.

## Immediate Developer Checklist

Start here:

1. Run `dotnet build AegisVM.slnx -m:1`.
2. Launch the desktop app.
3. Verify mock backend lifecycle.
4. Configure QEMU path.
5. Create a VM profile.
6. Attach ISO.
7. Create qcow2 disk.
8. Preview launch plan.
9. Boot with QEMU.
10. Capture logs and process state.
11. Add failing tests for any broken workflow.
12. Fix MVP reliability before adding advanced features.

Then move to:

1. Wizard.
2. Snapshot safety.
3. Disk manager.
4. Diagnostics.
5. Support bundle.
6. Release packaging.
7. Product docs.
8. Advanced workstation features.
9. AegisVMCore research in parallel, isolated from production.
