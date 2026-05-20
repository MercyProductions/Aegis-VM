# Block and Virtio Research

## Early Block Device

The first block target should be boring and read-only:

- Fixed 512-byte logical sectors.
- Bounds-checked reads.
- No writeback cache.
- No host file mutation during research.
- Disposable test images only.

This gives Linux a future path beyond initramfs without risking user data.

## Virtio Block Direction

Virtio block should be the preferred long-term simple storage target because Linux has mature virtio drivers and the model avoids emulating legacy IDE/SATA quirks.

Phase 10 should only research:

- PCI transport shape.
- Feature negotiation.
- Queue setup.
- Queue notification.
- Read request flow.
- Interrupt completion flow.

Do not implement writable virtio block until:

- Snapshot safety exists.
- Crash-consistent disk policy exists.
- Device reset behavior is reliable.
- Queue descriptor validation is hardened.

