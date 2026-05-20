# Guest Memory Layout Update

The Phase 9 layout is designed for a small Linux direct-boot path, not a full firmware boot.

| Region | Base | Size | Attributes | Purpose |
| --- | ---: | ---: | --- | --- |
| Null guard | `0x00000000` | `0x1000` | none | Trap null pointer access |
| Boot params zero page | `0x00007000` | `0x1000` | read/write | Linux `struct boot_params` |
| Real-mode setup | `0x00010000` | setup sectors | read/write | Setup block copied from `bzImage` |
| Kernel command line | `0x00020000` | `0x1000` | read-only | Null-terminated command line |
| Protected-mode kernel | `0x00100000` | reserved window | execute/read | Kernel payload loading area |
| Initramfs | high guest RAM | file size aligned | read-only | Optional initramfs/initrd |
| Legacy range | `0x000A0000` | `0x60000` | trap | Legacy holes and device traps |
| I/O APIC | `0xFEC00000` | `0x1000` | trap | Interrupt controller placeholder |
| Local APIC | `0xFEE00000` | `0x100000` | trap | Local APIC placeholder |

## E820 Plan

The first E820 map should report:

- Usable RAM from `0x00001000` to below the legacy hole.
- Reserved legacy hole from `0x000A0000` to `0x00100000`.
- Usable RAM from `0x00100000` to the top of configured guest RAM, excluding explicitly reserved initramfs if needed by the chosen handoff.
- Reserved APIC MMIO ranges.

## Placement Rules

- Keep `boot_params`, setup, and command line below 1 MB.
- Keep the protected-mode kernel at or above 1 MB.
- Put initramfs near the top of guest RAM and below the kernel header `initrd_addr_max` limit when present.
- Align large payloads to page boundaries.
- Never map host memory writable unless the guest really needs to write it.

