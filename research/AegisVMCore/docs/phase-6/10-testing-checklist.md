# Testing Checklist

## Safe Usermode Tests

- `dotnet build research\AegisVMCore\AegisVMCore.Research.slnx`
- `dotnet run --project research\AegisVMCore\harness\src\AegisVMCore.Harness\AegisVMCore.Harness.csproj -- schema-check`
- `dotnet run --project research\AegisVMCore\harness\src\AegisVMCore.Harness\AegisVMCore.Harness.csproj -- diagnostics`
- Confirm JSON Lines logs are written under `research\AegisVMCore\logs`.

## Driver Skeleton Tests

- Build WDK driver.
- Confirm `.sys`, `.inf`, and `.cat` exist after signing.
- Load driver once with harness.
- Query version.
- Query caps after the client command exists.
- Read telemetry after the client command exists.
- Stop and delete service.
- Repeat load/unload 20 times.

## VMX/SVM Tests

Run only after skeleton tests pass:

- Enable compile gate.
- Confirm Hyper-V/VBS conflicts are absent or intentionally controlled.
- Initialize and immediately shut down virtualization with no guest.
- Repeat per-processor enable/disable.
- Fail one processor intentionally in a debug build and verify unwind.
- Confirm unload works after failed init.

## Tiny Guest Tests

Run only after VMX/SVM enable/disable is reliable:

- Create VMCS/VMCB.
- Create tiny memory region.
- Execute CPUID.
- Exit on debug I/O.
- Exit on HLT.
- Read telemetry.
- Shutdown virtualization.
- Unload driver.

