# Phase 6 - AegisVMCore Minimal Hypervisor Prototype

Phase 6 creates an isolated experimental prototype lane for AegisVMCore. It does not integrate with the production VM manager, does not replace QEMU, and does not try to boot a full operating system.

## Scope

Phase 6 focuses on the smallest safe proof path:

- Detect host virtualization prerequisites.
- Detect Hyper-V/VBS conflict indicators.
- Build a signed test-driver layout.
- Load and unload the driver through an explicit harness command.
- Query driver version and host capability data.
- Prepare VMX/SVM initialization gates.
- Define VM exit telemetry.
- Enforce crash-safe shutdown rules before guest execution.

## Added Project Structure

```text
research/AegisVMCore/
  AegisVMCore.Research.slnx
  controller/src/AegisVMCore.Controller/
  harness/src/AegisVMCore.Harness/
  driver/AegisVMCoreDrv/
    AegisVMCoreDrv.vcxproj
    include/
    src/
    package/
  docs/phase-6/
```

## Current Prototype Behavior

The usermode harness can run safe diagnostics now:

```powershell
dotnet run --project "research\AegisVMCore\harness\src\AegisVMCore.Harness\AegisVMCore.Harness.csproj" -- diagnostics
```

The driver skeleton exposes version, capability, and telemetry IOCTL shapes. VMX/SVM initialization is intentionally behind the `AEGIS_ENABLE_UNSAFE_VMX_SVM_EXPERIMENTS` compile-time gate.

## Phase 6 Research Docs

- [Isolated Project Structure](../research/AegisVMCore/docs/phase-6/01-isolated-project-structure.md)
- [Kernel Driver Layout](../research/AegisVMCore/docs/phase-6/02-kernel-driver-layout.md)
- [Usermode Controller Layout](../research/AegisVMCore/docs/phase-6/03-usermode-controller-layout.md)
- [Test Signing Setup Notes](../research/AegisVMCore/docs/phase-6/04-test-signing-setup.md)
- [Safe Load/Unload Flow](../research/AegisVMCore/docs/phase-6/05-safe-load-unload-flow.md)
- [VMX/SVM Initialization Checklist](../research/AegisVMCore/docs/phase-6/06-vmx-svm-initialization-checklist.md)
- [VM Exit Logging Plan](../research/AegisVMCore/docs/phase-6/07-vm-exit-logging-plan.md)
- [Crash Safety Rules](../research/AegisVMCore/docs/phase-6/08-crash-safety-rules.md)
- [Exact Coding Order](../research/AegisVMCore/docs/phase-6/09-exact-coding-order.md)
- [Testing Checklist](../research/AegisVMCore/docs/phase-6/10-testing-checklist.md)

## Production Safety

The main Aegis VM app remains unchanged. AegisVMCore lives under `research/`, has its own solution, and is not referenced from `AegisVM.slnx`.

