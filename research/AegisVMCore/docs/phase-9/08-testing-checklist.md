# Testing Checklist

## Safe Host Tests

Run these on the normal development host:

```powershell
dotnet build .\research\AegisVMCore\AegisVMCore.Research.slnx
dotnet run --project .\research\AegisVMCore\harness\src\AegisVMCore.Harness\AegisVMCore.Harness.csproj -- linux-schema-check
dotnet run --project .\research\AegisVMCore\harness\src\AegisVMCore.Harness\AegisVMCore.Harness.csproj -- linux-schema-check --config .\research\AegisVMCore\experiments\linux-boot.sample.json
dotnet run --project .\research\AegisVMCore\harness\src\AegisVMCore.Harness\AegisVMCore.Harness.csproj -- linux-boot-plan
dotnet run --project .\research\AegisVMCore\harness\src\AegisVMCore.Harness\AegisVMCore.Harness.csproj -- linux-boot-event-sample
```

With a real kernel:

```powershell
dotnet run --project .\research\AegisVMCore\harness\src\AegisVMCore.Harness\AegisVMCore.Harness.csproj -- inspect-bzimage --kernel C:\Path\To\bzImage
dotnet run --project .\research\AegisVMCore\harness\src\AegisVMCore.Harness\AegisVMCore.Harness.csproj -- linux-boot-plan --config .\research\AegisVMCore\experiments\linux-boot.sample.json --inspect-kernel
```

## Dedicated Test Host Tests

Only after the guest-entry code exists and is gated:

- Driver load/unload loop passes.
- Host capability probe confirms VT-x or AMD-V readiness.
- One VM and one vCPU can be created and destroyed repeatedly.
- Linux boot memory can be populated and freed repeatedly.
- COM1 serial capture returns deterministic text from a synthetic guest.
- Tiny Linux kernel reaches serial output or produces a structured failure.
- Driver unload succeeds after every failed boot.

## Regression Tests

- `dotnet build AegisVM.slnx` still passes.
- The main desktop app does not reference `research/AegisVMCore`.
- QEMU backend functionality remains untouched.

