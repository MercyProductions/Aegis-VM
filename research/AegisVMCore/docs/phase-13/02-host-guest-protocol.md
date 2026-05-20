# Host/Guest Protocol

The Phase 13 protocol is message based. It is not a shell, RPC free-for-all, or privileged backdoor into the guest.

## Envelope

Every message carries:

```json
{
  "messageId": "stable-guid",
  "kind": "heartbeat",
  "direction": "guestToHost",
  "sequence": 4,
  "timestampUtc": "2026-05-19T00:00:00Z",
  "payload": {}
}
```

## Message Kinds

| Kind | Direction | Purpose |
| --- | --- | --- |
| `hello` | guest to host | Agent version, capabilities, protocol version |
| `heartbeat` | guest to host | Liveness, monotonic time, agent version |
| `guestInfo` | guest to host | OS, hostname, IP, uptime, feature state |
| `timeSyncRequest` | host to guest | Host UTC and skew tolerance |
| `timeSyncResponse` | guest to host | Applied, skipped, or failed |
| `clipboardOffer` | either | Metadata for a clipboard transfer |
| `clipboardData` | either | Text payload within policy limits |
| `sharedFolderList` | host to guest | Exposed folder definitions |
| `sharedFolderRead` | guest to host | Read request for an allowed shared file |
| `sharedFolderWrite` | guest to host | Future write request, disabled by default |
| `shutdown` | host to guest | Graceful shutdown request |
| `reboot` | host to guest | Graceful reboot request |
| `screenResizeHint` | host to guest | Research-only display size hint |
| `dragDropOffer` | either | Research-only drag/drop metadata |
| `ack` | either | Command accepted/completed |
| `error` | either | Structured failure |

## Rules

- Guest sends `hello` before the host trusts feature messages.
- Sequence numbers must increase per channel.
- Host commands require `ack` or `error`.
- Payloads are size capped.
- Clipboard and file payload contents are redacted from host logs.
- Unknown messages produce warnings and are ignored.
