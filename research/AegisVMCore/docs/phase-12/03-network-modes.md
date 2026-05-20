# Network Modes

## NAT

NAT mode gives the guest a private subnet and controlled outbound connectivity.

Rules:

- Guest uses DHCP.
- Guest receives a private address.
- DNS forwarding can use the host resolver.
- Inbound traffic requires explicit port forwarding.
- Traffic logs record flow summaries.

## Host-Only

Host-only mode creates a private host/guest lab network.

Rules:

- No internet egress.
- No LAN bridge.
- Host services are reachable only on the host-only subnet.
- Good for SSH, API tests, and offline labs.

## Isolated Lab

Isolated lab mode blocks host and internet access.

Rules:

- No internet egress.
- No host services.
- Optional cross-VM traffic within the same lab network.
- Good for destructive tests and repeatable integration labs.

