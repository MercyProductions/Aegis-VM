# AegisVMCore Folder Structure

The research tree is separate from `src/` so the production app stays stable.

```text
research/AegisVMCore/
  README.md
  AegisVMCore.Research.slnx
  adapter/
    README.md
  controller/
    README.md
    src/
      AegisVMCore.Controller/
  docs/
    research-roadmap.md
    folder-structure.md
    driver-usermode-boundary.md
    test-harness-plan.md
    minimal-hypervisor-milestones.md
    risks-limitations.md
    not-yet.md
    next-coding-tasks.md
    sources.md
    concepts/
      vmx-svm-notes.md
      memory-virtualization.md
      vcpu-exit-lifecycle.md
      device-emulation-uefi.md
    driver/
      windows-driver-requirements.md
      crash-safe-unload.md
    milestones/
    phase-6/
    phase-7/
    phase-8/
    phase-9/
    phase-10/
    phase-11/
    phase-12/
    phase-13/
    phase-14/
    phase-15/
    phase-16/
  driver/
    AegisVMCoreDrv/
      README.md
      AegisVMCoreDrv.vcxproj
      include/
      src/
      package/
  experiments/
    README.md
    guest-tools.sample.json
    windows-guest.sample.json
    display.sample.json
    reliability.sample.json
  harness/
    README.md
    SafeHarnessPlan.md
    src/
      AegisVMCore.Harness/
  logs/
    README.md
  specs/
    aegisvmcore-driver-ioctl.md
    aegisvmcore-adapter-contract.md
    aegisvmcore-telemetry-events.md
    aegisvmcore-firmware-config.schema.json
    aegisvmcore-linux-boot.schema.json
    aegisvmcore-virtual-hardware.schema.json
    aegisvmcore-storage.schema.json
    aegisvmcore-network.schema.json
    aegisvmcore-guest-tools.schema.json
    aegisvmcore-windows-guest.schema.json
    aegisvmcore-display.schema.json
    aegisvmcore-reliability.schema.json
```

## Ownership

- `adapter/` is for future backend adapter design. It should not be referenced by `src/aegisvm-hv` until the research backend becomes selectable and safe.
- `controller/` is for the future usermode process/library that talks to the driver.
- `driver/` is for WDK driver notes and later driver source. It must not be loaded automatically by the desktop app.
- `harness/` is for explicit, manually-run safety tests.
- `experiments/` is for throwaway research notes and one-off traces.
- `logs/` is for local harness outputs. Long logs should not be committed into a future repository.
- `specs/` contains stable contracts that can later be promoted into production code.

## Promotion Rule

Research code can move into production only after:

1. It has a repeatable test harness.
2. It has clear failure behavior.
3. It does not require disabling production backend features.
4. It can be selected per VM without changing existing QEMU profiles.
5. It supports structured logs and diagnostics.
