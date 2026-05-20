# Networking Architecture

Phase 12 introduces a controlled networking layer for Linux guest experiments.

```text
guest packet
  -> virtual NIC
  -> TX/RX queue
  -> mode policy
  -> NAT, host-only, or isolated adapter
  -> DHCP/DNS/port-forward services
  -> diagnostics and logs
```

## Boundary

Phase 12 may:

- Define virtual NIC configuration.
- Simulate packet queues.
- Define NAT, host-only, and isolated mode policy.
- Define DHCP and DNS forwarding behavior.
- Define port-forward rules.
- Emit network health checks and event logs.

Phase 12 must not:

- Install host network drivers.
- Modify Windows networking.
- Integrate into the production VM manager.
- Add stealth or anti-detection features.
- Add complex networking, bridges, VLANs, or VPN support.

## Success Signal

The first guest success signal should be a Linux guest getting a lease and resolving/pinging through a controlled NAT or host-only path. Before real guest networking, the harness must prove queue ordering, policy decisions, and diagnostics.

