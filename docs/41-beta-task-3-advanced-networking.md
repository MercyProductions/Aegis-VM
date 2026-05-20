# Beta Task 3 Advanced Networking Controls

## Scope Decision

This is Stable Beta work, but Windows host networking is a high-maintenance area. The implementation is intentionally conservative:

- NAT through QEMU user-mode networking is supported now.
- Per-VM port forwarding is supported now for NAT.
- Virtual network profiles are persisted now.
- Host-only, bridged, and isolated lab modes are modeled and diagnosed, but QEMU launch is blocked until safe Windows TAP/bridge provisioning exists.
- The app does not install drivers, mutate Windows adapters, alter firewall rules, or silently change host networking.

## Implemented Files

- `src/aegisvm-core/Models.cs`
- `src/aegisvm-host/VirtualNetworkStore.cs`
- `src/aegisvm-host/NetworkDiagnosticsReport.cs`
- `src/aegisvm-host/MvpVmManager.cs`
- `src/aegisvm-hv/QemuBackendAdapter.cs`
- `src/aegisvm-ui/MainWindow.xaml`
- `src/aegisvm-ui/MainWindow.xaml.cs`
- `docs/specs/mvp-vm-profile.schema.json`
- `docs/specs/vm-profile.schema.json`
- `docs/specs/virtual-networks.schema.json`
- `docs/specs/network-diagnostics.schema.json`

## Networking Schema

VM profiles now include:

- `networkMode`: `nat`, `hostOnly`, `internal`, `bridged`, or `disabled`.
- `network.networkProfileId`: selected virtual network profile id.
- `network.adapterModel`: `e1000`, `virtioNet`, `rtl8139`, or `vmXnet3`.
- `network.dhcpEnabled`: recorded DHCP intent.
- `network.dnsEnabled`: recorded DNS intent.
- `network.hostBindAddress`: host bind address for port forwarding.
- `network.guestIpHint`: guest address used in QEMU host forwarding.
- `network.portForwards`: host-to-guest forwarding rules.

Virtual network profiles are stored in:

```text
<app-data>/networks/networks.json
```

Default profiles:

- `Default NAT`: supported QEMU user-mode NAT.
- `Host Only`: research/gated profile.
- `Bridged`: research/gated profile.
- `Isolated Lab`: research/gated profile mapped to internal mode.

## QEMU Networking Command Design

Supported NAT launch:

```powershell
qemu-system-x86_64.exe ... -nic user,model=e1000
```

NAT with port forwarding:

```powershell
qemu-system-x86_64.exe ... -nic user,model=e1000,hostfwd=tcp:127.0.0.1:2222-10.0.2.15:22
```

Disabled networking:

```powershell
qemu-system-x86_64.exe ... -nic none
```

Planned but not enabled:

```powershell
qemu-system-x86_64.exe ... -netdev tap,id=net0,ifname=<tap>,script=no,downscript=no -device e1000,netdev=net0
```

That TAP/bridge path is documented only. It requires explicit adapter provisioning, permissions, cleanup, diagnostics, and user confirmation before it can be production-worthy.

## UI Updates

- Network mode selector now includes NAT, host-only, bridged, isolated/internal, and disabled.
- Virtual network profile selector.
- Adapter model selector.
- DHCP/DNS status toggles.
- Save Network button.
- Network Test button.
- Port forwarding editor with rule list.
- Network status text with clear explanations and recovery guidance.
- Diagnostics are also copied into the backend diagnostics panel for easier support export.

## Diagnostics Rules

- NAT passes because QEMU user-mode networking requires no host drivers.
- Disabled networking passes with a clear no-network explanation.
- Host-only fails launch diagnostics because Windows adapter provisioning is not implemented yet.
- Bridged fails launch diagnostics because bridge/TAP setup is not implemented yet.
- Internal/isolated lab fails launch diagnostics because no virtual switch/NAT service exists yet.
- Invalid or non-IPv4 host/guest IPs fail.
- Ports outside `1..65535` fail.
- Duplicate enabled host/protocol/port rules fail.
- In-use TCP/UDP host ports fail before launch unless the VM is already running.
- DHCP/DNS toggles are recorded and displayed; for QEMU user-mode NAT, they are advisory because QEMU owns the built-in DHCP/DNS behavior.

## Testing Checklist

- Build with `dotnet build AegisVM.slnx -m:1 -v:minimal`.
- Open an existing VM and select `NAT`.
- Select `Default NAT`, adapter `E1000`, DHCP on, DNS on, then save.
- Add `tcp` host port `2222` to guest port `22`.
- Click `Test` and confirm diagnostics pass if port `2222` is free.
- Generate a QEMU launch preview and confirm it includes `-nic user,model=e1000,hostfwd=tcp:127.0.0.1:2222-10.0.2.15:22`.
- Add a duplicate rule and confirm diagnostics fail with a clear duplicate-port explanation.
- Occupy a TCP host port, add that port as a forward, and confirm diagnostics report a conflict.
- Select `Disabled` and confirm the launch preview includes `-nic none`.
- Select `HostOnly`, `Bridged`, or `Internal` and confirm launch preview is blocked with a clear gated-mode explanation.
- Close and reopen the app and confirm network mode, adapter, DHCP/DNS intent, and port rules persist.

## Known Limitations

- No host-only adapter is created yet.
- No bridged adapter or Windows bridge/TAP setup is created yet.
- No DHCP/DNS service is implemented by AegisVM yet.
- No firewall rules are created.
- No guest connectivity probe exists without a guest agent.
- DNS/DHCP toggles are advisory for QEMU user-mode NAT.

## Next Task

Beta Task 4 should focus on VM templates and creation-flow quality: use OS-specific defaults to choose sane CPU, RAM, disk, firmware, network adapter, and warning text before the VM is created.
