# What Not To Build Yet

Phase 5 is preparation. It should not become a half-built production hypervisor.

Do not build yet:

- A production replacement for the QEMU backend.
- Automatic driver install from the desktop app.
- Any driver loaded on normal user machines.
- Windows guest boot support.
- Full Windows guest compatibility.
- Windows 11 Secure Boot and TPM support in AegisVMCore.
- Hyper-V enlightenment exposure to real Windows guests.
- Production Linux guest boot support.
- UEFI boot in the custom engine.
- GPU acceleration.
- advanced 3D acceleration.
- virgl, Venus, or DirectX guest GPU acceleration.
- production virtual GPU driver.
- Writable block devices in the custom engine.
- Live snapshot restore.
- Save-state suspend/resume.
- Production network adapter integration.
- TAP/WFP/Hyper-V switch integration.
- Production guest tools installer.
- Automatic guest tools installation from the host.
- Shared folder write support.
- Binary clipboard sync.
- Drag/drop file transfer.
- PCI passthrough or USB passthrough.
- Nested virtualization.
- Live migration.
- Save-state/resume for custom vCPU state.
- Snapshot integration with custom guest memory.
- Network device acceleration.
- Kernel-mode device emulation beyond what is required for research.
- A privileged service that runs all the time.
- A public installer for AegisVMCore.
- destructive unattended stress loops.
- automatic force-restart after repeated crashes.
- raw guest memory collection in crash reports by default.

Do not change yet:

- The default backend remains QEMU.
- Existing VM profile schema remains compatible.
- Existing QEMU VM runtime folders remain unchanged.
- Existing UI controls should not imply AegisVMCore can boot real VMs.

Research is allowed to expose an "experimental diagnostics only" backend later, but it should be visibly separated from daily-use VM controls.
