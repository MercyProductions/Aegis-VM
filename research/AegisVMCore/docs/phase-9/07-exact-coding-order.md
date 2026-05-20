# Exact Coding Order

1. Add `LinuxBootConfig`, `BzImageInspectionResult`, `LinuxBootPlan`, and `LinuxBootEvent`.
2. Add `LinuxBootPlanner` with default config, config validation, `bzImage` inspection, memory map generation, and diagnostics list.
3. Add `aegisvmcore-linux-boot.schema.json`.
4. Add `linux-boot.sample.json`.
5. Add harness commands:
   - `linux-boot-plan`
   - `linux-schema-check`
   - `inspect-bzimage`
   - `linux-boot-event-sample`
6. Add boot fixture conventions under `experiments/`.
7. Implement guest memory population in the controller.
8. Add a COM1 serial emulator.
9. Add minimal PIT/PIC behavior.
10. Add VM-exit routing for serial, timer, HLT, CPUID, MSR, and unhandled I/O/MMIO.
11. Add `linux-boot-smoke --allow-guest-run`.
12. Run the smoke only on a dedicated debugger-ready test host.

The first five items are the current safe implementation target. Items 7 through 12 are the next gated research step.

