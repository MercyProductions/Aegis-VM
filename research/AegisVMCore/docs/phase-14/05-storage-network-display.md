# Storage, Network, and Display Compatibility

## Storage

Use AHCI/SATA fallback for first Windows PE and installer boot. It gives the best chance of seeing a disk without adding third-party drivers during the earliest experiments.

virtio-scsi and virtio-blk remain performance tracks. They require a driver ISO and a careful driver-signing story.

Storage diagnostics:

- command type.
- LBA and byte count.
- status and sense/error result.
- flush and barrier completion.
- reset request.
- timeout.

## Network

Networking is optional for first boot. Start with no NIC or one fallback adapter. Use virtio-net later only with explicit driver ISO handling.

Network diagnostics:

- link state.
- driver detection.
- DHCP attempt.
- interrupt count.
- packet queue errors.

## Display

Use UEFI GOP and a basic framebuffer path first. The first requirement is seeing Windows setup or proving why the display went blank.

Display diagnostics:

- framebuffer address.
- width, height, stride, pixel format.
- mode-set request.
- dirty-region updates.
- blank-screen detection.

Accelerated graphics waits until the boot path is stable.
