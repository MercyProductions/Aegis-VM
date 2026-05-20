# Testing Checklist

- Guest tools schema parses.
- Sample guest tools config parses.
- `guest-tools-plan` emits the default plan.
- Message sequence numbers are monotonic.
- Heartbeat is considered healthy before timeout.
- Guest info contains OS and primary IP fields.
- Graceful shutdown command receives an ack in the smoke model.
- Shared folder valid relative path is allowed.
- Shared folder traversal path is rejected.
- Clipboard text payload inside the limit is allowed.
- Clipboard payload over the limit is rejected.
- Event sample emits a structured guest tools event.
- Production `AegisVM.slnx` still builds.
- Research solution still builds.
- AegisVMCore remains absent from the production solution.

Future guest-side tests:

- Agent starts in a tiny Linux initramfs.
- Agent opens the expected channel path.
- Host receives hello and heartbeat.
- Host receives guest info.
- Host requests time sync.
- Host requests graceful shutdown.
- Shared folder read returns expected bytes.
- Clipboard sync works with redaction.
