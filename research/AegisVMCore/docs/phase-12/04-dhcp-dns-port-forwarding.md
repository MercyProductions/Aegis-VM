# DHCP, DNS, and Port Forwarding

## DHCP

The first DHCP service should support:

- Discover.
- Offer.
- Request.
- Ack.
- Router option for NAT mode.
- DNS option when DNS forwarding is enabled.
- Lease range validation.

Keep leases deterministic and short-lived during research.

## DNS Forwarding

DNS forwarding should:

- Listen on the guest gateway IP.
- Use the host resolver by default.
- Be disabled in isolated lab mode.
- Log timeout and NXDOMAIN summaries.
- Avoid payload logging unless verbose lab diagnostics are enabled.

## Port Forwarding

Port forwards must include:

- Rule ID.
- Protocol.
- Host address.
- Host port.
- Guest address.
- Guest port.
- Enabled flag.

Rules:

- Host binding conflicts block startup.
- Inbound NAT is disabled unless a rule is enabled.
- Port forwards apply to NAT mode only at first.

