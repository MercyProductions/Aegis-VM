# Kernel and Initramfs Loader Design

The Phase 9 loader owns only enough work to satisfy the Linux x86 boot protocol for a tiny kernel/initramfs boot.

## bzImage Inspection

The loader reads the setup header and records:

- Setup sector count.
- Boot flag at `0x1FE`.
- `HdrS` magic at `0x202`.
- Protocol version.
- Load flags.
- 32-bit entry address hints.
- Initrd maximum address.
- Command line size limit.
- Payload offset and payload length when provided.
- Kernel alignment and relocation hints.

## Load Steps

1. Open kernel image and validate the setup header.
2. Copy setup sectors into the low-memory setup area.
3. Locate the protected-mode payload.
4. Copy the payload to the configured kernel load address.
5. Write the kernel command line and terminate it with `\0`.
6. Load initramfs, align it, and place it near the top of guest RAM.
7. Fill `boot_params` with header, E820 map, command line pointer, ramdisk pointer, and ramdisk size.
8. Prepare the vCPU entry state for the chosen Linux handoff path.

## Initramfs Target

The first initramfs should be tiny and deterministic:

- BusyBox or a custom static `/init`.
- Serial output on startup.
- Panic or poweroff on failure.
- No disk or network dependency.

## Rejection Rules

The loader should fail before guest entry when:

- Kernel file is missing.
- Header magic is missing.
- Image is not detected as a `bzImage`.
- Command line exceeds the kernel-reported limit.
- Initramfs would overlap the kernel, setup area, command line, or reserved ranges.

