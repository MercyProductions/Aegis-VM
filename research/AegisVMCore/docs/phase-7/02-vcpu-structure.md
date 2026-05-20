# vCPU Structure

Phase 7 supports one vCPU under one lab VM.

## vCPU Fields

- vCPU handle.
- vCPU index.
- created flag.
- exit count.
- last exit reason.
- register snapshot.

## Initial Register State

| Register | Value |
| --- | --- |
| RIP | guest code load address, default `0x1000` |
| RSP | `guest_memory_size - 0x10` |
| RFLAGS | `0x2` |
| General registers | zero |

## Future Hardware State

When real guest entry is enabled, this structure becomes the seed for:

- Intel VMCS guest-state fields.
- AMD VMCB state-save area.
- Host-state tracking.
- Exit qualification capture.
- Instruction-length accounting.

