# Serial Console Output Design

Serial is the first console because it is simple, text-based, and visible before graphics, disks, or networking exist.

## Device Model

Implement a minimal 16550-compatible COM1:

| Field | Value |
| --- | ---: |
| I/O base | `0x3F8` |
| IRQ | 4 |
| Baud | 115200 |
| Mode | polled first, interrupts later |

The first version can be conservative:

- Trap writes to transmitter holding register.
- Append bytes to a per-boot serial buffer.
- Mirror printable text into JSONL boot events.
- Report reads with enough Line Status Register behavior for Linux to continue.
- Add interrupt behavior after polled output works.

## Kernel Command Line

Use:

```text
console=ttyS0,115200 earlyprintk=serial,ttyS0,115200 panic=-1 init=/init
```

The output pipeline should preserve both raw bytes and decoded UTF-8/ASCII text.

## Diagnostics

Emit:

- `linux.serial.byte`
- `linux.serial.line`
- `linux.serial.timeout`
- `linux.kernel.panic`

Panic detection can start as text scanning for common panic markers in the serial stream.

