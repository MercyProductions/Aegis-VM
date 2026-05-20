# Phase 8 - Minimal Firmware and Boot Research Layer

Phase 8 prepares AegisVMCore for a future firmware boot path without attempting a full Windows or Linux boot. It remains isolated from the production VM manager.

## Scope

Phase 8 adds:

- Firmware boot architecture.
- OVMF/UEFI loading plan.
- BIOS vs UEFI comparison.
- Guest physical memory map design.
- Minimal virtual motherboard model.
- vCPU firmware startup-state design.
- ACPI, APIC, and timer research notes.
- Firmware configuration schema.
- Boot event logging model.
- Harness commands for firmware plans and config validation.

## Research Files

- [Phase 8 Architecture](../research/AegisVMCore/docs/phase-8/01-phase-8-architecture.md)
- [Firmware Boot Roadmap](../research/AegisVMCore/docs/phase-8/02-firmware-boot-roadmap.md)
- [Virtual Hardware Requirements](../research/AegisVMCore/docs/phase-8/03-virtual-hardware-requirements.md)
- [Memory Map Design](../research/AegisVMCore/docs/phase-8/04-memory-map-design.md)
- [ACPI, APIC, and Timer Notes](../research/AegisVMCore/docs/phase-8/05-acpi-apic-timer-notes.md)
- [Firmware Config Schema Updates](../research/AegisVMCore/docs/phase-8/06-config-schema-updates.md)
- [Early Boot Diagnostics](../research/AegisVMCore/docs/phase-8/07-early-boot-diagnostics.md)
- [Firmware Experiment Harness](../research/AegisVMCore/docs/phase-8/08-test-harness-firmware-experiments.md)
- [Exact Coding Order](../research/AegisVMCore/docs/phase-8/09-exact-coding-order.md)
- [Testing Checklist](../research/AegisVMCore/docs/phase-8/10-testing-checklist.md)

## Safe Harness Commands

```powershell
dotnet run --project "research\AegisVMCore\harness\src\AegisVMCore.Harness\AegisVMCore.Harness.csproj" -- firmware-plan
dotnet run --project "research\AegisVMCore\harness\src\AegisVMCore.Harness\AegisVMCore.Harness.csproj" -- firmware-schema-check
dotnet run --project "research\AegisVMCore\harness\src\AegisVMCore.Harness\AegisVMCore.Harness.csproj" -- boot-event-sample
```

These commands do not enter guest mode, load firmware, or start a VM. They generate and validate the plan.

