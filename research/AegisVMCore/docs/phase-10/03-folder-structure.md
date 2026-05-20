# Folder Structure

Phase 10 keeps the same research-only layout.

```text
research/AegisVMCore/
  controller/
    src/AegisVMCore.Controller/
      VirtualHardwareModels.cs
      VirtualHardwarePlanner.cs
  docs/
    phase-10/
      01-updated-architecture.md
      02-device-model-design.md
      03-folder-structure.md
      04-coding-order.md
      05-test-checklist.md
      06-known-limitations.md
      07-interrupt-timer-acpi-pci-notes.md
      08-block-and-virtio-research.md
  experiments/
    virtual-hardware.sample.json
  specs/
    aegisvmcore-virtual-hardware.schema.json
```

No Phase 10 file should be referenced by `AegisVM.slnx`.

