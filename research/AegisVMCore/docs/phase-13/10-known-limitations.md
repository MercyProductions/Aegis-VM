# Known Limitations

- No real guest agent is built yet.
- No guest package, installer, systemd unit, or initramfs hook exists yet.
- No virtio-serial device is wired into AegisVMCore VM exits.
- No shared folder filesystem exists.
- Shared folder writes are disabled by design.
- Clipboard is text-only.
- Screen resize is only a research hint.
- Drag/drop is only a research note.
- Guest IP reporting depends on the future guest agent and is advisory.
- Windows guest tools are out of scope for Phase 13.
- The production QEMU backend remains unchanged.
