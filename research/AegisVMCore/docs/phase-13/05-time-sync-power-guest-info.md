# Time Sync, Power, and Guest Info

## Time Sync

Time sync should be conservative:

- On boot, allow a one-time correction if the skew exceeds the configured threshold.
- During runtime, prefer gradual adjustment.
- Log host timestamp, guest reported timestamp, skew, decision, and result.
- Do not loop aggressively if the guest clock service rejects changes.

## Graceful Power

Power commands are guest requests:

- `shutdown`
- `reboot`

The agent should acknowledge receipt quickly, then report completion or failure. The host should keep watching the VM lifecycle through the backend. A timeout becomes a warning, not an automatic force stop.

## Guest Info

Guest info should include:

- OS family.
- OS name or distribution ID.
- Kernel version.
- Hostname.
- Primary IP address.
- Agent version.
- Uptime.
- Feature status.

The host can show this in the VM detail page, but guest-reported state remains advisory.
