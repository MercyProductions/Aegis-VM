# Phase 9 Minimal Linux Boot Prototype

Phase 9 moves AegisVMCore from tiny synthetic guest code toward the simplest real operating system boot path: a tiny Linux kernel and initramfs with serial console output.

This is still an isolated research layer. It does not integrate with the production VM manager, does not replace QEMU, and does not attempt Windows boot.

## Goal

The success condition is narrow:

1. Load a Linux x86 `bzImage`.
2. Load an optional initramfs.
3. Build the Linux boot protocol handoff state.
4. Run one vCPU with minimal virtual hardware.
5. Capture early kernel progress through COM1 serial output.
6. Stop safely on panic, triple fault, HLT, timeout, or unhandled VM exit.

## Architecture

```text
harness
  -> linux boot config
  -> bzImage inspector
  -> linux boot planner
  -> future guest memory mapper
  -> future serial/PIT/PIC/APIC device model
  -> Phase 7 VM/vCPU execution substrate
```

The Phase 9 code added now is the planning and validation layer:

- `LinuxBootConfig` describes kernel, initramfs, command line, memory, serial, and timer settings.
- `LinuxBootPlanner` inspects the Linux setup header and emits a concrete load plan.
- `aegisvmcore-linux-boot.schema.json` defines the experiment config contract.
- Harness commands let the plan run without entering guest mode.

## Guest Memory Layout

| Region | Address | Purpose |
| --- | ---: | --- |
| Null guard | `0x00000000` | Trap null access |
| Boot params zero page | `0x00007000` | Linux `struct boot_params` handoff |
| Real-mode setup | `0x00010000` | Setup sectors copied from `bzImage` |
| Kernel command line | `0x00020000` | Null-terminated command line |
| Protected-mode kernel | `0x00100000` | Main kernel payload load window |
| Initramfs | High guest RAM | Optional initramfs/initrd |
| Legacy I/O/MMIO traps | `0x000A0000` range and I/O ports | Serial, timer, PIC/APIC traps |
| Local APIC | `0xFEE00000` | APIC placeholder/trap |
| I/O APIC | `0xFEC00000` | I/O APIC placeholder/trap |

The first boot target should use 256 MB of guest RAM and a command line like:

```text
console=ttyS0,115200 earlyprintk=serial,ttyS0,115200 panic=-1 init=/init
```

## Loader Design

The loader should:

1. Read the `bzImage` setup header.
2. Verify the `0xAA55` boot flag and `HdrS` header magic.
3. Reject non-`bzImage` payloads for this phase.
4. Copy setup sectors to the low-memory setup area.
5. Copy the protected-mode kernel payload to `0x00100000`.
6. Place initramfs near the top of guest RAM.
7. Populate `boot_params`, E820 entries, command line pointer, ramdisk address, and ramdisk size.
8. Initialize one vCPU to the selected Linux entry path.

Phase 9 should prefer direct Linux boot protocol experiments over UEFI/OVMF boot. Firmware boot remains Phase 8 research.

## Minimal Virtual Hardware

Phase 9 needs only the hardware that early Linux cannot avoid:

- 16550-compatible COM1 serial at I/O `0x3F8`, IRQ 4.
- PIT channel 0 behavior for early timer calibration.
- PIC compatibility or a conservative interrupt path for timer/serial delivery.
- Local APIC discovery/trapping, even if one-vCPU mode starts with simple behavior.
- E820 memory map via `boot_params`.
- CPUID/MSR policy that does not advertise unsupported devices or CPU features.

No GPU, disk controller, networking, PCI passthrough, or Windows-specific device model belongs in this phase.

## Diagnostics

The boot diagnostics system should emit structured events for:

- Missing or invalid kernel image.
- Initramfs path or placement failure.
- Command line too long.
- No serial output before timeout.
- Unhandled I/O port exit.
- Unhandled MMIO exit.
- Timer calibration timeout.
- Kernel panic text detected.
- Triple fault or shutdown exit.

## Exact Coding Order

1. Complete the schema, config model, boot planner, and harness commands.
2. Add a host-side Linux boot fixture folder for local kernels and initramfs images.
3. Implement guest memory population for `boot_params`, setup sectors, kernel payload, command line, and initramfs.
4. Add a COM1 serial device model and serial text capture.
5. Add minimal PIT/PIC behavior.
6. Add boot exit diagnostics for I/O, MMIO, HLT, panic, and triple fault.
7. Add a gated `linux-boot-smoke --allow-guest-run` harness command.
8. Run only on a dedicated test machine with kernel debugging prepared.

## Testing Checklist

- `linux-schema-check` parses the schema.
- `linux-schema-check --config <path>` validates the experiment config.
- `inspect-bzimage --kernel <path>` detects a real `bzImage`.
- `linux-boot-plan --config <path> --inspect-kernel` emits the memory map and loader steps.
- Missing kernel and initramfs paths produce clear warnings or errors.
- Guest entry remains gated until the driver path is explicitly enabled.
- The production QEMU-backed app still builds and runs without referencing AegisVMCore.

