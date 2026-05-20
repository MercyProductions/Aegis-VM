# Device Emulation and UEFI Requirements

CPU virtualization alone does not boot an operating system. Guests expect a full virtual machine platform.

## Minimal Platform Pieces

For a serious Windows or Linux guest path, AegisVMCore eventually needs:

- UEFI firmware.
- Firmware variable storage.
- ACPI tables.
- APIC and interrupt routing.
- Timers.
- PCI/PCIe topology.
- Storage controller.
- Network adapter.
- Display adapter or framebuffer.
- Keyboard and pointer input.
- Serial or debug console.

## UEFI Path

The practical route is to study OVMF/EDK2-style firmware requirements rather than writing firmware from scratch.

The VMM must provide:

- Initial CPU state expected by firmware.
- Memory map.
- ROM or flash mapping.
- Firmware variable backend.
- ACPI tables.
- Basic display path.
- Block device path for ISO and disk boot.

UEFI is not a Phase 5 boot target. Phase 5 should produce a dependency map and later prove firmware entry only after tiny guest payloads work.

## Device Emulation Strategy

Initial device model should live in usermode:

- Safer crash behavior.
- Easier logging and debugging.
- Easier plugin evolution.
- Smaller kernel attack surface.

Kernel fast paths can be considered later for high-frequency devices or shared memory rings, but only after correctness is proven.

## Early Devices to Study

| Device | Reason |
| --- | --- |
| Debug I/O port | Tiny guest payload communication |
| Serial port | Simple logging path for firmware and guests |
| Local APIC | Interrupt delivery |
| Timer | Guest timekeeping and scheduling |
| Minimal framebuffer | Firmware display path |
| Virtio block or NVMe | Disk boot path research |
| Virtio net | Later network path research |

## Windows Guest Reality

Windows guest support requires careful ACPI, interrupt, storage, display, and input behavior. It also needs stable timekeeping and shutdown/reboot semantics.

The first custom-engine Windows boot milestone should be "firmware reaches boot manager or produces a precise missing-device trace," not "install Windows."

