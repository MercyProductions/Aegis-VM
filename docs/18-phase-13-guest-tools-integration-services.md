# Phase 13 Guest Tools, Integration Services, and Quality-of-Life Features

Phase 13 adds the guest integration research layer for AegisVMCore. It is still separate from the production VM manager and does not replace the QEMU backend.

The goal is to make Linux guests feel smoother once AegisVMCore can boot them: heartbeat, guest OS/IP reporting, graceful shutdown, safe shared folders, text clipboard sync, time sync, and future screen resize and drag/drop research.

## Scope

Phase 13 may:

- Define a lightweight guest agent architecture.
- Define a host-to-guest protocol.
- Model guest heartbeat, guest info, time sync, graceful shutdown, clipboard, and shared folders.
- Add schema, sample config, event names, smoke tests, and docs.

Phase 13 must not:

- Install a guest package.
- Wire guest tools into production VM launch.
- Expose a custom engine as a daily-use backend.
- Add GPU passthrough, stealth behavior, or advanced Windows guest support.

## Architecture

```text
host controller
  -> guest tools service
  -> per-VM virtio-serial channel
  -> guest agent
  -> feature handlers
  -> guest OS services
```

The preferred first transport is a virtio-serial style channel because it is a familiar paravirtual pattern for guest agents and maps cleanly to small request/response messages. Future transports can include vsock or a shared-memory fast path, but they must keep the same message envelope.

## Guest Agent

The initial guest agent target is Linux only. It should run as a restricted guest service and expose feature modules:

- Heartbeat.
- Guest info.
- Time sync.
- Graceful shutdown/reboot.
- Text clipboard sync.
- Shared folder file transfer.
- Screen resize and drag/drop research stubs.

Windows guest tools are deferred until the Linux path is reliable.

## Host/Guest Protocol

Every message uses a stable envelope:

- `messageId`
- `kind`
- `direction`
- `sequence`
- `timestampUtc`
- `payload`

The guest sends `Hello` first. Heartbeat and guest info are guest-to-host. Clipboard, shared folders, time sync, shutdown, and reboot are command/ack flows.

## Security Model

Guest tools are convenience features, not a trust boundary bypass. The host treats the guest agent as untrusted input.

- Guest tools are opt-in per VM.
- Shared folders are explicit and default read-only.
- Traversal and absolute paths are rejected.
- Clipboard sync is text-only in Phase 13.
- Payload contents are redacted from logs.
- Guest tools failure must not stop or crash the VM.

## Executable Phase 13 Work

The research controller now includes:

- `GuestToolsModels.cs`
- `GuestToolsPlanner.cs`
- `guest-tools-plan`
- `guest-tools-schema-check`
- `guest-tools-smoke`
- `guest-tools-event-sample`

The smoke test validates message sequencing, heartbeat health, guest OS/IP reporting, graceful shutdown ack modeling, shared folder path policy, and clipboard size policy.

## Success Condition

The near-term success condition is a Linux guest that can report status, expose a guest IP, shut down cleanly, sync time, and use safe shared data channels. The current phase builds the host-side contract and smoke tests before any guest package is installed.

## Known Limitations

- No real guest agent service exists yet.
- No virtio-serial device is wired to AegisVMCore VM exits yet.
- Shared folders are modeled as policy and transfer design, not a mounted filesystem.
- Clipboard sync is text-only and smoke-test simulated.
- Screen resize and drag/drop remain research-only.
