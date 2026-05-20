# Security Hardening Plan

Security hardening for AegisVM is built around explicit trust boundaries: host process, backend process, guest VM, virtual disk, plugin, driver, support bundle, and update channel.

## Threat Model

Primary threats:

- Guest escape through device emulation, guest tools, shared folders, display/input handling, or native hypervisor bugs.
- Disk corruption through unsafe snapshot restore, mixed storage ownership, or failed migrations.
- Plugin abuse through VM lifecycle control, disk changes, log access, support bundle export, or native driver access.
- Privacy leakage through support bundles, logs, crash reports, profiles, license files, or private file paths.
- Supply-chain tampering through unsigned installers, update manifests, backend binaries, or plugins.
- Driver faults that leave VMX/SVM state enabled, leak memory, or crash the host.

## Permission Boundaries

Default stance:

- Backend adapters run with explicit launch plans and per-VM runtime directories.
- Plugins are default-deny for sensitive actions.
- Drivers are research-only unless signed, reviewed, explicitly installed, and reversible.
- Support export is local-first and previewable.
- Updates and release artifacts must be signed before stable channel distribution.

## VM Isolation Guarantees

AegisVM can only claim these guarantees for the current product path:

- Stable VM isolation is delegated to QEMU and the host OS.
- The app validates launch plans, runtime folders, disk paths, and process state.
- The app prevents duplicate launches and unsafe profile mutation.
- The app preserves QEMU fallback when hybrid/native routes are enabled.

AegisVM must not claim production-grade native isolation until AegisVMCore passes driver, memory, device, storage, networking, and long-run reliability gates.

## Driver Safety Review

Native driver work must satisfy:

- explicit user installation
- signed binary and catalog
- least-privilege IOCTL surface
- caller authorization
- per-CPU cleanup on unload
- crash-safe VMX/SVM disable path
- no hidden persistence
- no silent install
- no production installer dependency until release gates pass

## Support Evidence Policy

Support bundles must exclude VM disks, ISO images, secrets, license tokens, private keys, and full memory dumps by default. Users must see a manifest before export.

No automatic upload is allowed for logs, crash reports, support bundles, profile files, or diagnostics evidence. Upload can be added later only as an explicit, user-initiated action with a visible manifest and redaction controls.

## Plugin Security

Plugin loading requires:

- manifest validation
- API version pinning
- declared permissions
- user consent for sensitive permissions
- signed plugin requirement for lifecycle, disk, export, experimental backend, and native driver permissions
- audit logging for granted and denied calls

`NativeDriverAccess` is blocked on the stable channel.

## Update Security

Stable updates require:

- signed release manifests
- signed binaries
- checksum validation
- rollback path
- release notes
- blocked downgrade unless explicitly approved
- no forced kernel driver installation

## Hardening Backlog

- Implement plugin permission evaluator in the runtime plugin loader.
- Add support bundle manifest preview UI.
- Add release signature validation before update installation.
- Add signed plugin verification.
- Add threat model review to release checklist.
- Add driver IOCTL authorization tests before native driver promotion.
