# Safe Load/Unload Flow

The first proof of a hypervisor driver is not guest execution. It is boring, repeatable load and unload.

## Manual Flow

1. Build the driver with WDK.
2. Test-sign the driver package.
3. Reboot the dedicated test host with test signing enabled.
4. Run harness diagnostics.
5. Load the driver.
6. Query driver version.
7. Query capability report.
8. Read telemetry.
9. Stop the driver.
10. Delete the service entry.
11. Repeat.

## Harness Flow

```powershell
dotnet run --project "research\AegisVMCore\harness\src\AegisVMCore.Harness\AegisVMCore.Harness.csproj" -- `
  load-unload `
  --driver "C:\Path\To\AegisVMCore.sys" `
  --repeat 20 `
  --replace-service `
  --i-understand-this-is-kernel-code `
  --requires-dedicated-test-machine
```

The harness uses `sc.exe` under explicit flags. It does not install the driver package through the production app.

## Success Criteria

- Load succeeds.
- `driver-version` succeeds while loaded.
- Stop succeeds.
- Delete succeeds.
- Repeated cycles do not leak service entries.
- Event logs do not show driver unload failures.
- No bug checks, hangs, or stale device objects.

