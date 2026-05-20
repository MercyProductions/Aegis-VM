# Minimal Linux Boot Architecture

Phase 9 is a direct Linux boot experiment. It skips firmware for now so the first real OS target is debuggable, serial-first, and small enough to reason about.

## Boundary

Phase 9 may:

- Inspect a Linux x86 `bzImage`.
- Generate a Linux boot protocol load plan.
- Define guest memory placement for kernel, initramfs, command line, and `boot_params`.
- Define the minimal serial/timer/interrupt device model needed for early boot.
- Prepare a future gated harness command that runs one Linux vCPU.

Phase 9 must not:

- Boot Windows.
- Integrate with the production VM manager.
- Add GPU, disk, network, PCI passthrough, or stealth behavior.
- Replace the QEMU backend.
- Run guest code without an explicit research harness safety flag.

## Runtime Shape

```text
AegisVMCore.Harness
  -> LinuxBootConfig
  -> LinuxBootPlanner
  -> bzImage inspection
  -> guest memory population plan
  -> future AegisVMCore controller calls
  -> driver VM/vCPU substrate
  -> serial/timer/interrupt exit handlers
  -> structured boot diagnostics
```

## Success Signal

The first success signal is text from the Linux kernel on COM1:

```text
console=ttyS0,115200 earlyprintk=serial,ttyS0,115200
```

Anything beyond serial output is bonus. Phase 9 is successful once real Linux boot progress is visible and failures are captured cleanly.

