# Test Guest Program Design

The first test guest is not an operating system, bootloader, or firmware. It is a tiny deterministic instruction sequence.

## Program

```asm
cpuid
mov al, 0x41
out 0xE9, al
hlt
```

Bytes:

```text
0F A2 B0 41 E6 E9 F4
```

## Expected Exit Sequence

| Instruction | Expected reason |
| --- | --- |
| `cpuid` | CPUID intercept |
| `out 0xE9, al` | I/O port intercept |
| `hlt` | HLT intercept and clean stop |

## Why This Program

- It has no firmware dependencies.
- It does not require disk, network, GPU, or device emulation.
- It creates clear, known exits.
- It can run in a tightly controlled lab memory region.

