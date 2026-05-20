# Virtual NIC Design

The first target is virtio-net research.

## NIC Fields

- ID: `net0`.
- Model: `virtioNet`.
- MAC address: locally administered `02:AE:...`.
- MTU: 1500.
- Queue depth: 256.
- DHCP: enabled by default for NAT and host-only.
- DNS forwarding: enabled only where egress is allowed.
- Traffic logging: flow summary by default.

## Queue Model

Start with:

- One TX queue.
- One RX queue.
- Fixed capacity.
- Drop-on-overflow with structured diagnostics.
- FIFO ordering.
- Packet metadata logging only.

Later:

- Multi-queue.
- Checksum offload.
- Segmentation offload.
- Receive-side scaling.
- Virtqueue descriptor validation.

## Packet Metadata

Each packet record includes:

- Packet ID.
- Direction.
- Protocol.
- Source.
- Destination.
- Byte length.
- Timestamp.
- Result.

Payload logging stays off by default.

