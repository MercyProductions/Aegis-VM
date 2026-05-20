# Network Diagnostics

## Event Names

- `aegisvmcore.network.plan`
- `aegisvmcore.network.schema_check`
- `aegisvmcore.network.smoke`
- `aegisvmcore.network.event.sample`
- `network.packet.queued`
- `network.packet.delivered`
- `network.packet.dropped`
- `network.health.completed`
- `network.dhcp.lease_offered`
- `network.dns.forwarded`
- `network.port_forward.bound`
- `network.port_forward.bind_failed`

## Failure Codes

- `network.nic.missing`
- `network.nic.queue_full`
- `network.packet.dropped`
- `network.dhcp.timeout`
- `network.dns.timeout`
- `network.nat.unavailable`
- `network.hostonly.unavailable`
- `network.isolated.egress_blocked`
- `network.port_forward.conflict`
- `network.port_forward.bind_failed`
- `network.adapter.permission_denied`
- `network.connection.reset`

## Capture Policy

For every networking failure, record:

- VM ID.
- NIC ID.
- Mode.
- Packet direction.
- Protocol.
- Flow source and destination.
- Port forward rule ID when applicable.
- Health check that failed.
- Whether payload logging was enabled.

