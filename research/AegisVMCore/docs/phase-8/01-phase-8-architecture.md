# Phase 8 Architecture

Phase 8 introduces the boot research layer between the Phase 7 tiny guest lab and a future operating system boot attempt.

## Layers

```text
harness
  -> firmware experiment config
  -> firmware boot planner
  -> boot event logger
  -> future AegisVMCore controller
  -> future firmware memory mapper
  -> future virtual motherboard
  -> Phase 7 VM/vCPU execution substrate
```

## Design Decision

UEFI with OVMF is the primary research path. Legacy BIOS should remain documentation-only unless there is a specific compatibility reason to study it. UEFI gives us a modern firmware model, standardized boot services, and a practical route toward Windows 11 and modern Linux guests.

## Phase 8 Boundary

Phase 8 may:

- Generate a firmware memory map.
- Validate firmware code and variable-store paths.
- Define ACPI/APIC/timer requirements.
- Emit boot event records.
- Prepare test harness commands.

Phase 8 must not:

- Boot Windows or Linux.
- Emulate disks or networks.
- Add GPU or passthrough features.
- Integrate with the production VM manager.
- Hide virtualization from guests.

