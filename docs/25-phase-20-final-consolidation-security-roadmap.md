# Phase 20: Final Consolidation, Security Hardening, and Roadmap

Phase 20 turns the phased virtualization work into a maintainable platform program. The goal is not to declare the native hypervisor complete; it is to define the boundaries, release gates, security model, and maintenance rhythm that keep AegisVM from becoming fragile as QEMU, hybrid backend work, and AegisVMCore evolve in parallel.

## Success Condition

AegisVM is release-ready only when:

- The product shell remains backend-agnostic.
- QEMU-only mode is stable and recoverable.
- Experimental native components are isolated behind explicit migration gates.
- Plugin permissions are default-deny for sensitive actions.
- Drivers are never installed silently.
- Support bundles are local, previewable, and privacy-safe.
- Release gates block stable releases when signing, schema validation, support export safety, or build health fails.
- Known limitations are documented instead of hidden.

## Final Architecture Audit

The platform is consolidated into these ownership layers:

- `src/aegisvm-core`: shared primitives, contracts, schema helpers, and IDs.
- `src/aegisvm-backends`: backend adapter implementations, with QEMU as the production baseline.
- `src/aegisvm-host`: lifecycle orchestration, release/product/migration/consolidation services, and policy validation.
- `src/aegisvm-ui`: desktop shell and user workflow surface.
- `research/AegisVMCore`: native virtualization research only.
- `tools`: release, product, backend migration, and consolidation checks.
- `docs`: architecture, phase plans, specs, product docs, and final operational policies.

The architecture rule is simple: UI asks the host/controller layer for work, host routes through backend-neutral contracts, and no production workflow calls AegisVMCore directly until native readiness gates pass.

## Security Hardening Summary

Phase 20 defines a threat model for guest escape, disk corruption, plugin abuse, support bundle privacy leaks, update tampering, driver faults, backend tampering, and misconfiguration.

The near-term security posture is conservative:

- QEMU-only mode remains the stable release path.
- Hybrid mode is opt-in and must have fallback.
- Native driver paths remain blocked from stable release.
- Guest tools, shared folders, and plugin APIs require permission review before broad use.
- Support bundles exclude disks, ISOs, secrets, and license tokens by default.
- All update and installer work must be signed before stable distribution.

## Release Readiness Gates

Stable release is blocked unless:

- Main solution builds.
- AegisVMCore research solution builds when included in the release validation run.
- Release, product, backend migration, and consolidation schemas validate.
- Portable artifact layout is reproducible.
- Support bundle export is local, previewable, and excludes sensitive data.
- Production binaries and manifests are signed.
- Known release blockers are documented in release notes.

Warnings that do not block the QEMU-only app, but block native promotion:

- AegisVMCore driver unload proof is incomplete.
- Native storage writes are not integrity-proven.
- Plugin permission enforcement is not implemented.
- Third-party plugin API is not stable.

## Plugin API Rules

Plugins must declare a manifest, an API version, and exact permissions. Sensitive permissions are default-deny and require consent; disk management, lifecycle control, experimental backend access, and native driver access also require signed plugins.

Native driver access is not available on the stable channel. Experimental backend plugins can only run against explicitly marked lab profiles.

## Testing Matrix

Testing is organized by operating mode:

- QEMU-only: stable user workflows, VM launch plans, snapshots, disks, logs, support export.
- Hybrid: route ownership, comparison reports, fallback recovery, native shadow subsystem checks.
- Native experimental: AegisVMCore harness tests, driver safety, Linux boot research, device model experiments.
- Fallback recovery: crash loops, failed starts, disk integrity warnings, and rollback behavior.

## Maintenance Plan

Maintenance cadence:

- Weekly: triage crashes, backend warnings, support reports, and docs gaps.
- Monthly: review threat model, plugin permissions, dependency versions, and privacy policy.
- Every release candidate: run all check scripts, build artifacts, validate manifests, review release notes, and export a dry-run support bundle.
- Before any native-driver release: repeat the driver safety checklist and unload stress testing.

## Roadmap

Three months: polish the stable QEMU shell, first-run setup, dependency detection, support bundle preview, and help center.

Six months: mature hybrid backend mode with lifecycle shadowing, memory comparison, storage metadata parity, and fallback recovery UI.

Twelve months: promote selected native subsystems only after comparison tests pass, with signed driver path and isolated test profiles.

Future: pursue commercial-grade native virtualization, Windows guest compatibility, GPU research, enterprise policy, and a stable plugin ecosystem.

## Phase 20 Deliverables

- [Final Architecture Report](final/architecture-report.md)
- [Security Hardening Plan](final/security-hardening-plan.md)
- [Release Readiness Checklist](final/release-readiness-checklist.md)
- [Plugin API Rules](final/plugin-api-rules.md)
- [Testing Matrix](final/testing-matrix.md)
- [Maintenance Plan](final/maintenance-plan.md)
- [Roadmap](final/roadmap.md)
- [Known Remaining Risks](final/known-remaining-risks.md)
- [Platform Consolidation Schema](specs/platform-consolidation.schema.json)
- `tools/consolidation/Check-PlatformConsolidation.ps1`
