# Phase 6 Isolated Project Structure

Phase 6 introduces a research-only build lane. It is intentionally outside the production app solution.

```text
research/AegisVMCore/
  AegisVMCore.Research.slnx
  controller/
    src/AegisVMCore.Controller/
      AegisVMCore.Controller.csproj
      DriverClient.cs
      DriverServiceController.cs
      HostDiagnostics.cs
      JsonlLogWriter.cs
      Models.cs
  harness/
    src/AegisVMCore.Harness/
      AegisVMCore.Harness.csproj
      Program.cs
  driver/
    AegisVMCoreDrv/
      AegisVMCoreDrv.vcxproj
      include/
        AegisVmCoreDrv.h
        AegisVmCoreIoctl.h
      src/
        Driver.c
        Device.c
        Capability.c
        Telemetry.c
        VmxIntel.c
        SvmAmd.c
      package/
        AegisVMCoreDrv.inf
  docs/phase-6/
  logs/
```

## Isolation Rules

- `AegisVMCore.Research.slnx` is separate from `AegisVM.slnx`.
- The WPF desktop app has no project reference to the controller, harness, or driver.
- The QEMU backend remains the only real VM launch backend.
- Driver commands are available only from the harness and require explicit safety flags.
- VMX/SVM initialization is compile-gated and unavailable in normal skeleton builds.

## Build Targets

- Research controller: .NET 8 class library.
- Research harness: .NET 8 console app.
- Research driver: WDK WDM x64 driver project.

