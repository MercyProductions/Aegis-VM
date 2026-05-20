# Known Blockers

- Windows is strict about ACPI correctness.
- APIC, IOAPIC, timer, and PCI mistakes can look like random boot hangs.
- Windows 11 requires Secure Boot and TPM research for a realistic supported path.
- Virtio storage and network require Windows guest drivers.
- Driver signing and Secure Boot compatibility can block third-party drivers.
- Hyper-V enlightenments require precise CPUID, MSR, and hypercall behavior.
- Display can go blank after firmware handoff without meaning the guest is dead.
- Useful BSOD capture needs guest debug or dump configuration.
- Windows guest tools are separate from this phase.
- GPU passthrough and advanced graphics acceleration are out of scope.
