# Guest Tools Architecture

Phase 13 adds a controlled guest integration layer.

```text
AegisVMCore controller
  -> GuestToolsService
  -> per-VM channel endpoint
  -> guest agent protocol
  -> Linux guest agent modules
```

## Components

| Component | Responsibility |
| --- | --- |
| GuestToolsService | Owns feature policy, channel lifecycle, message validation, redaction, and event logs |
| ChannelEndpoint | Encapsulates virtio-serial first, with future vsock/shared-memory support |
| ProtocolDispatcher | Routes messages by kind, sequence, direction, and VM ID |
| HeartbeatMonitor | Tracks guest liveness without changing VM lifecycle state |
| GuestInfoCache | Stores guest OS, IP, hostname, uptime, and agent version |
| SharedFolderBroker | Validates paths and transfer policy before host filesystem access |
| ClipboardBroker | Enforces text-only, size-limited, user-enabled clipboard sync |
| PowerCommandBroker | Sends graceful shutdown/reboot requests and waits for ack/error |

## Boundary

The guest agent is optional. A VM must keep running if guest tools fail, time out, or are not installed.

The VM lifecycle manager remains authoritative for started, stopped, paused, crashed, and forced-stop states. Guest tools can report a graceful action, but they cannot redefine the VM state machine.

## First Transport

Use a virtio-serial style control channel first:

- It is small enough for message envelopes.
- It avoids network dependency.
- It is appropriate for heartbeat, info, time sync, and power commands.
- It keeps file transfer metadata separate from future bulk transfer paths.

Future transports may use vsock or shared memory, but only behind the same protocol contract.
