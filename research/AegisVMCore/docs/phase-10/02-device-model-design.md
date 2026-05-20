# Device Model Design

The Phase 10 device model is descriptor-first. Devices describe their address ranges and interrupt lines before they become active emulators.

## Core Types

- `VirtualMotherboardPlan`
- `VirtualDeviceDescriptor`
- `VirtualAddressRange`
- `VirtualInterruptLine`
- `VirtualBusAccess`
- `VirtualBusRouteResult`
- `VirtualHardwareEvent`

## Device Registry

The registry owns routing:

```text
PIO/MMIO exit
  -> VirtualBusAccess
  -> VirtualDeviceRegistry.Route()
  -> device handler or unhandled diagnostic
```

Every unhandled access should include:

- Address space.
- Address.
- Width.
- Access type.
- Last vCPU RIP when available.
- Current boot stage.

## First Device Set

The first virtual motherboard includes:

- 16550-compatible COM1 at PIO `0x3F8`, IRQ 4.
- i8254 PIT at PIO `0x40-0x43`, IRQ 0.
- 8259 PIC pair at PIO `0x20/0x21` and `0xA0/0xA1`.
- Local APIC MMIO at `0xFEE00000`.
- I/O APIC MMIO at `0xFEC00000`.
- Minimal ACPI producer.
- PCI config mechanism 1 at `0xCF8/0xCFC`.
- Read-only early block design target.
- Virtio block PCI research target.

## Serial Device

Serial is the only harness-mode device in this phase. It supports:

- TX byte capture.
- Divisor latch writes.
- Line Status Register reads.
- Panic text scan.

Full 16550 interrupts, FIFO behavior, modem control, and receive path are later tasks.

