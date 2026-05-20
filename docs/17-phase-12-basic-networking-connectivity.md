# Phase 12 Basic Networking and Controlled VM Connectivity

Phase 12 adds the AegisVMCore networking research layer for safe, predictable Linux guest connectivity.

This phase is still isolated from the production VM manager. It does not install host network drivers, mutate Windows networking, or replace the QEMU backend.

## Goal

The success condition is controlled connectivity:

- Linux guest can eventually get DHCP in NAT or host-only mode.
- NAT mode permits explicit outbound connectivity and optional port forwards.
- Host-only mode permits host/guest lab traffic without internet egress.
- Isolated lab mode blocks host and internet egress.
- Packet queue behavior is deterministic.
- Failures are explained by network diagnostics and packet/event logs.

## Networking Architecture

```text
guest virtio-net device
  -> virtual NIC abstraction
  -> TX/RX packet queues
  -> network mode policy
  -> NAT / host-only / isolated adapter
  -> DHCP and DNS services
  -> optional port forwarding
  -> packet/event logs
  -> network diagnostics
```

The executable Phase 12 code is a harness model:

- `NetworkModels.cs`
- `NetworkPlanner.cs`
- `network-plan`
- `network-schema-check`
- `network-smoke`
- `network-event-sample`

## Virtual NIC Design

The initial NIC target is virtio-net because Linux supports it well and it avoids legacy NIC quirks. The research model defines:

- NIC ID.
- NIC model.
- MAC address.
- MTU.
- Queue depth.
- DHCP flag.
- DNS forwarding flag.
- Traffic logging flag.

Queue policy starts simple: one TX queue and one RX queue per NIC. Multi-queue, checksum offload, segmentation offload, and high-throughput paths come later.

## Network Modes

| Mode | Behavior |
| --- | --- |
| NAT | Private guest subnet with controlled outbound connectivity and explicit inbound port forwards |
| Host-only | Guest can talk to host services on a private subnet, no internet egress |
| Isolated lab | Guest can talk only to VMs in the same lab network, no host or internet egress |

## UI Settings Plan

The future UI should expose:

- Per-VM mode selector: NAT, host-only, isolated lab.
- NIC model selector.
- MAC address with regenerate action.
- DHCP toggle and lease range display.
- DNS forwarding toggle.
- Port forwarding table.
- Traffic logging level.
- Health panel for DHCP, DNS, NAT, host-only adapter, port binds, and queue drops.

## Coding Order

1. Add networking models.
2. Add default network plan.
3. Add packet queue simulator.
4. Add NAT/host-only/isolated policy checks.
5. Add port forward conflict detection.
6. Add health check model.
7. Add schema and sample config.
8. Add harness smoke test.
9. Add guest-visible virtio-net queue research.
10. Add DHCP server prototype.
11. Add DNS forwarding prototype.
12. Add controlled NAT adapter.
13. Add host-only adapter.
14. Add isolated lab switch.
15. Wire to real VM exits behind a gated Linux smoke command.

## Testing Checklist

- Network schema parses.
- Sample network config parses.
- Packet queue enforces capacity.
- Packet queue delivers in order.
- DHCP discover/offer path is represented.
- NAT egress policy allows controlled outbound flow.
- Isolated lab mode blocks egress.
- Port forward rules have no host binding conflicts.
- Health checks pass or warn predictably.
- Production app remains isolated from AegisVMCore.

## Known Limitations

- No Windows host networking changes are made.
- No TAP/WFP/Hyper-V switch integration exists yet.
- NAT, DHCP, DNS, and port forwarding are modeled but not connected to a real guest.
- virtio-net is not yet guest-visible.
- No production integration, stealth behavior, GPU passthrough, or advanced Windows guest support is included.

