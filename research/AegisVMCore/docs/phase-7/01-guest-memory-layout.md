# Guest Memory Layout

The Phase 7 lab uses a tiny fixed guest physical memory map. It is intentionally smaller than a real VM memory model.

## Initial Layout

| Guest physical range | Purpose |
| --- | --- |
| `0x0000-0x0FFF` | Reserved guard and null page |
| `0x1000-0x10FF` | Tiny guest code |
| `0x2000-0x7FFF` | Scratch region |
| `0x8000-end` | Initial stack top is `memory_size - 0x10` |

Default memory size is `0x10000` bytes. The driver clamps requests to a safe range and stores one active lab VM at a time.

## Current Implementation

The skeleton driver allocates nonpaged memory for the lab guest buffer and copies the tiny guest program into that buffer. It does not yet create real EPT/NPT tables in the normal build.

## Safety Rules

- Guest memory is zeroed by `ExAllocatePool2`.
- Guest code is limited to 256 bytes.
- The load RIP must fit inside the allocated guest memory.
- Only one lab VM exists at a time.
- Guest memory is freed on explicit destroy and driver unload.

