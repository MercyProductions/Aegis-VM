# Known Remaining Risks

These risks are intentionally documented so the project does not overstate readiness.

## Native Hypervisor Readiness

AegisVMCore is not production-ready. VMX/SVM initialization, guest execution, Linux boot research, virtual hardware, storage, networking, guest tools, Windows compatibility, display, and reliability work are still research tracks.

Risk response: keep AegisVMCore isolated and block stable native promotion until safety and reliability gates pass.

## Driver Safety

Driver signing, IOCTL authorization, crash-safe unload proof, and production install/uninstall flow are not complete.

Risk response: no silent driver install, no stable channel native driver access, and explicit driver safety checklist before promotion.

## Production Signing

Production signing and update infrastructure are not configured.

Risk response: stable releases stay blocked until binaries and update manifests are signed and verified.

## Plugin Enforcement

The plugin permission model is designed but runtime enforcement still needs implementation.

Risk response: do not enable third-party plugins until manifest validation, permission evaluation, signed plugin checks, and audit logs exist.

## Native Storage Integrity

Native storage write paths are not proven safe for production disks.

Risk response: avoid mixed active writers, keep QEMU as disk owner for stable VMs, and require integrity checks before native storage promotion.

## Support Bundle Privacy

Support export policy exists, but UI preview and redaction workflows still need implementation.

Risk response: keep export local, exclude sensitive files by default, and require manifest preview before adding remote support upload.

## Hybrid Complexity

Hybrid mode can become difficult to reason about if many subsystems are replaced at once.

Risk response: replace one subsystem at a time, keep route ownership explicit, run comparison tests, and preserve QEMU fallback.

## Security Review Drift

The threat model can become stale as guest tools, plugins, native drivers, networking, and display features evolve.

Risk response: repeat threat model review monthly and before any release that expands guest integration or driver access.
