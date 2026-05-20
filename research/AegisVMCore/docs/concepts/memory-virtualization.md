# Memory Virtualization

Memory virtualization is one of the core pieces that separates a real VMM from a process launcher. AegisVMCore needs a simple model first, then more advanced mappings.

## Translation Path

In a modern hardware-assisted VM:

```text
guest virtual address
  -> guest page tables
guest physical address
  -> EPT or NPT
host physical address
```

The guest owns its virtual-to-guest-physical page tables. The VMM owns guest-physical-to-host-physical translation through EPT on Intel or NPT on AMD.

## Initial Memory Model

Start with fixed guest physical memory slots:

- Low RAM region.
- MMIO hole.
- High RAM region if needed later.
- Firmware ROM range later.
- Device MMIO ranges later.

For tiny guest tests, use a single contiguous low memory range and an identity-style EPT/NPT map.

## EPT/NPT Responsibilities

- Map guest physical pages to host pages.
- Enforce read, write, and execute permissions.
- Trap MMIO accesses by leaving ranges unmapped or permission-restricted.
- Support large pages where safe.
- Support dirty tracking later for snapshots and migration.
- Tear down mappings safely before freeing host pages.

## Dirty Tracking

Snapshot and rollback eventually need changed-page tracking. Early research can use coarse strategies:

- Write-protect pages and record write faults.
- Use hardware dirty/accessed bits where available.
- Track whole-memory snapshots only for tiny payloads.

Production snapshots must coordinate CPU stop, disk flush, device state, and memory state. That is not Phase 5.

## MMIO Holes

Device emulation depends on trapping reads and writes to specific guest physical ranges:

- APIC range.
- HPET or timer ranges.
- PCI configuration access path.
- Framebuffer.
- Firmware regions.
- Virtio or synthetic device registers.

Initial research should log MMIO traps before emulating complex behavior.

## Safety Rules

- Guest memory mappings must never expose arbitrary host memory.
- Usermode buffers must be pinned or copied safely before the driver uses them.
- Memory teardown must be tied to VM context lifetime.
- Mapping changes must not race with running vCPUs.
- Failed mapping operations must unwind all partial allocations.

