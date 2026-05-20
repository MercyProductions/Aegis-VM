# Test Checklist

## Safe Host Tests

Run these on the normal development host:

```powershell
dotnet build .\research\AegisVMCore\AegisVMCore.Research.slnx
dotnet run --project .\research\AegisVMCore\harness\src\AegisVMCore.Harness\AegisVMCore.Harness.csproj -- hardware-plan
dotnet run --project .\research\AegisVMCore\harness\src\AegisVMCore.Harness\AegisVMCore.Harness.csproj -- hardware-schema-check
dotnet run --project .\research\AegisVMCore\harness\src\AegisVMCore.Harness\AegisVMCore.Harness.csproj -- hardware-schema-check --config .\research\AegisVMCore\experiments\virtual-hardware.sample.json
dotnet run --project .\research\AegisVMCore\harness\src\AegisVMCore.Harness\AegisVMCore.Harness.csproj -- hardware-smoke
dotnet run --project .\research\AegisVMCore\harness\src\AegisVMCore.Harness\AegisVMCore.Harness.csproj -- device-event-sample
```

## Smoke Expectations

- PIO/MMIO ranges have no overlaps.
- Required Linux boot devices are present.
- COM1 PIO writes route to `serial.com1`.
- Unknown PIO access returns unhandled.
- Serial output captures `OK\n`.
- Panic text capture detects `Kernel panic`.

## Dedicated Test Host Tests

Only after guest-entry wiring exists:

- Serial output is stable across repeated Linux boot attempts.
- PIT timer calibration no longer stalls.
- IRQ0 and IRQ4 are delivered or logged as lost.
- ACPI checksum failure stops before guest entry.
- PCI config reads return deterministic values.
- Block access outside image bounds fails cleanly.
- Driver unload succeeds after failed boot attempts.

