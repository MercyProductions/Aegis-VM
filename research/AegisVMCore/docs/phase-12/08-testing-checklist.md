# Testing Checklist

## Safe Host Tests

```powershell
dotnet build .\research\AegisVMCore\AegisVMCore.Research.slnx
dotnet run --project .\research\AegisVMCore\harness\src\AegisVMCore.Harness\AegisVMCore.Harness.csproj -- network-plan
dotnet run --project .\research\AegisVMCore\harness\src\AegisVMCore.Harness\AegisVMCore.Harness.csproj -- network-schema-check
dotnet run --project .\research\AegisVMCore\harness\src\AegisVMCore.Harness\AegisVMCore.Harness.csproj -- network-schema-check --config .\research\AegisVMCore\experiments\network.sample.json
dotnet run --project .\research\AegisVMCore\harness\src\AegisVMCore.Harness\AegisVMCore.Harness.csproj -- network-smoke
dotnet run --project .\research\AegisVMCore\harness\src\AegisVMCore.Harness\AegisVMCore.Harness.csproj -- network-event-sample
```

## Smoke Expectations

- Packet queue capacity is enforced.
- Packet queue delivers FIFO.
- DHCP discover/offer is represented.
- NAT egress is allowed.
- Isolated lab egress is blocked.
- Port forwarding has no conflicts.
- Health checks pass or warn predictably.

## Dedicated Test Host Tests

Only after real guest networking exists:

- Linux guest receives DHCP lease.
- Linux guest can resolve DNS in NAT mode.
- Linux guest can ping or connect outbound in NAT mode.
- Host can connect to guest through an enabled port forward.
- Host-only mode reaches host services but not internet.
- Isolated mode blocks host and internet access.
- Queue overflow produces clear diagnostics.

