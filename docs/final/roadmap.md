# Long-Term Roadmap

This roadmap assumes AegisVM grows from a stable QEMU-backed workstation into a hybrid platform and only later into native virtualization.

## Three Months

Theme: stable product shell.

Goals:

- First-run setup wizard.
- Backend dependency setup and repair assistant.
- Support bundle preview.
- In-app help center.
- More complete release notes flow.
- QEMU workflow hardening for simple Windows and Linux testing VMs.

Exit criteria:

- A new user can install, select or install QEMU, create a VM, boot an ISO, export logs, and recover from common failures.

## Six Months

Theme: hybrid backend maturity.

Goals:

- Native lifecycle shadow controller.
- Memory parity validator.
- Storage metadata parity checker.
- Backend comparison UI.
- Fallback recovery UI.
- Plugin manifest and permission evaluator.

Exit criteria:

- At least two native shadow subsystems produce useful comparison reports without owning production VM execution.

## Twelve Months

Theme: native subsystem promotion.

Goals:

- Native device registry experiments.
- Native networking policy experiments.
- AegisVMCore Linux boot reliability work.
- Signed driver path.
- Driver unload stress testing.
- Isolated native test profiles.

Exit criteria:

- Native experimental mode can run isolated test profiles with clear recovery and no impact on QEMU-only mode.

## Future

Theme: commercial-grade native virtualization.

Goals:

- Windows guest boot path.
- Virtual display acceleration research.
- GPU acceleration research.
- Enterprise policy controls.
- Stable third-party plugin ecosystem.
- Native storage and networking promotion if reliability data supports it.

Exit criteria:

- Stable release gates pass without critical blockers and native functionality has proven isolation, rollback, and long-run reliability.
