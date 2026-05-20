# EPT/NPT Mapping Plan

EPT/NPT mapping is required before real guest entry can safely happen.

## Initial Mapping

Map one contiguous guest physical range:

```text
GPA 0x0000 -> host lab guest memory page 0
GPA 0x1000 -> host lab guest memory page 1
...
```

Permissions:

- Null/guard page: no access once violation handling is ready.
- Code page: read/execute.
- Scratch/stack pages: read/write.

## Intel EPT

The Intel path needs:

- EPT PML4.
- PDPT.
- Page directories/tables for the lab range.
- EPT pointer in VMCS.
- EPT violation exit handling.

## AMD NPT

The AMD path needs:

- Nested CR3 root.
- Nested page tables for the lab range.
- NPT enabled in VMCB.
- NPF exit handling.

## Not Yet

- Large pages.
- Dirty tracking.
- MMIO holes.
- Multiple memory slots.
- User-provided memory buffers.

