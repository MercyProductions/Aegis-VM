# Phase 7 - Minimal Guest Execution Lab

Phase 7 moves AegisVMCore from driver initialization toward a tiny controlled guest execution lab. This is still not a full VM and remains isolated from the production VM manager.

## Scope

Phase 7 adds:

- Guest memory allocation contract.
- Single-VM, single-vCPU lab state.
- Tiny guest program definition.
- Guest code loading IOCTL.
- vCPU register snapshot model.
- Run-vCPU result and exit reason model.
- Telemetry events for lab VM, vCPU, guest load, and blocked run attempts.
- Harness commands for tiny guest planning and lab smoke tests.

Normal builds do not enter guest mode. `RUN_VCPU` returns an `UnsafeGateClosed` lab exit result unless the driver is explicitly built with `AEGIS_ENABLE_UNSAFE_VMX_SVM_EXPERIMENTS`.

## Research Files

- [Guest Memory Layout](../research/AegisVMCore/docs/phase-7/01-guest-memory-layout.md)
- [vCPU Structure](../research/AegisVMCore/docs/phase-7/02-vcpu-structure.md)
- [Test Guest Program Design](../research/AegisVMCore/docs/phase-7/03-test-guest-program.md)
- [VM Entry/Exit Flow](../research/AegisVMCore/docs/phase-7/04-vm-entry-exit-flow.md)
- [Register Logging System](../research/AegisVMCore/docs/phase-7/05-register-logging.md)
- [EPT/NPT Mapping Plan](../research/AegisVMCore/docs/phase-7/06-ept-npt-mapping-plan.md)
- [Fault Handling Strategy](../research/AegisVMCore/docs/phase-7/07-fault-handling-strategy.md)
- [Crash-Safe Cleanup](../research/AegisVMCore/docs/phase-7/08-crash-safe-cleanup.md)
- [Testing Checklist](../research/AegisVMCore/docs/phase-7/09-testing-checklist.md)
- [Exact Coding Order](../research/AegisVMCore/docs/phase-7/10-exact-coding-order.md)

## Safe Harness Commands

```powershell
dotnet run --project "research\AegisVMCore\harness\src\AegisVMCore.Harness\AegisVMCore.Harness.csproj" -- tiny-guest-plan
```

`lab-smoke` requires an already-loaded signed test driver and an explicit flag:

```powershell
dotnet run --project "research\AegisVMCore\harness\src\AegisVMCore.Harness\AegisVMCore.Harness.csproj" -- lab-smoke --allow-guest-run
```

In the current safe skeleton build, this exercises VM/vCPU/guest-load/register plumbing and reports `UnsafeGateClosed` instead of entering guest mode.

