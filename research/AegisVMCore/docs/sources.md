# Official Sources

These are the primary references for AegisVMCore research. Prefer official vendor and Microsoft material over blog posts when implementing kernel or virtualization behavior.

## CPU Virtualization

- Intel 64 and IA-32 Architectures Software Developer's Manuals: https://www.intel.com/content/www/us/en/developer/articles/technical/intel-sdm.html
- AMD64 Architecture Programmer's Manual Volume 2: System Programming: https://docs.amd.com/v/u/en-US/24593_3.44_APM_Vol2

## Windows Hypervisor and Driver Platform

- Hyper-V APIs and Windows Hypervisor Platform overview: https://learn.microsoft.com/en-us/virtualization/api/
- Building a Driver with the WDK: https://learn.microsoft.com/en-us/windows-hardware/drivers/develop/building-a-driver
- Signing a Driver During Development and Testing: https://learn.microsoft.com/en-us/windows-hardware/drivers/develop/signing-a-driver-during-development-and-testing
- Windows Driver Signing Tutorial: https://learn.microsoft.com/en-us/windows-hardware/drivers/install/windows-driver-signing-tutorial
- Test-Signing Driver Packages: https://learn.microsoft.com/en-us/windows-hardware/drivers/install/test-signing-driver-packages

## Firmware and Platform Boot

- UEFI specifications: https://uefi.org/specifications
- ACPI Specification 6.6: https://uefi.org/specs/ACPI/6.6/
- TianoCore OVMF documentation: https://www.tianocore.org/tianocore-wiki.github.io/platforms-packages/platform-ports/ovmf.html
- Windows UEFI firmware requirements: https://learn.microsoft.com/en-us/windows-hardware/design/device-experiences/oem-uefi
- UEFI requirements used by Windows components: https://learn.microsoft.com/en-us/windows-hardware/drivers/bringup/uefi-requirements-that-apply-to-all-windows-platforms
- Windows ACPI firmware implementation requirements: https://learn.microsoft.com/en-us/windows-hardware/design/component-guidelines/acpi-firmware-implementation-requirements

## Linux Boot

- Linux x86 boot protocol: https://docs.kernel.org/arch/x86/boot.html
- Linux kernel parameters: https://docs.kernel.org/admin-guide/kernel-parameters.html

## Virtual Devices

- OASIS Virtual I/O Device 1.3 specification: https://docs.oasis-open.org/virtio/virtio/v1.3/virtio-v1.3.html
- Linux serial console admin guide: https://docs.kernel.org/admin-guide/serial-console.html
- Linux PCI subsystem documentation: https://docs.kernel.org/PCI/index.html

## Display and Console

- QEMU virtio-gpu documentation: https://www.qemu.org/docs/master/system/devices/virtio-gpu.html
- OASIS virtio GPU device: https://docs.oasis-open.org/virtio/virtio/v1.3/virtio-v1.3.html
- Direct3D 11 textures: https://learn.microsoft.com/en-us/windows/win32/direct3d11/overviews-direct3d-11-resources-textures-intro
- Direct3D 11 rendering pipeline: https://learn.microsoft.com/en-us/windows/win32/direct3dgetstarted/understand-the-directx-11-2-graphics-pipeline

## Storage

- QEMU disk image formats: https://www.qemu.org/docs/master/system/images
- QEMU qcow2 image file format: https://www.qemu.org/docs/master/interop/qcow2.html
- QEMU qemu-img tool documentation: https://www.qemu.org/docs/master/tools/qemu-img.html

## Networking

- OASIS virtio network device: https://docs.oasis-open.org/virtio/virtio/v1.3/virtio-v1.3.html
- DHCP protocol RFC 2131: https://www.rfc-editor.org/rfc/rfc2131
- DNS protocol RFC 1035: https://www.rfc-editor.org/rfc/rfc1035
- Microsoft WinNAT overview: https://learn.microsoft.com/en-us/virtualization/hyper-v-on-windows/user-guide/setup-nat-network

## Guest Integration

- QEMU Guest Agent: https://www.qemu.org/docs/master/interop/qemu-ga.html
- QEMU Guest Agent Protocol Reference: https://www.qemu.org/docs/master/interop/qemu-ga-ref.html
- OASIS virtio console device: https://docs.oasis-open.org/virtio/virtio/v1.3/virtio-v1.3.html
- SPICE agent protocol: https://www.spice-space.org/agent-protocol.html

## Windows Guests

- Hyper-V Top-Level Functional Specification: https://learn.microsoft.com/en-us/virtualization/hyper-v-on-windows/tlfs/tlfs
- virtio-win Windows guest drivers: https://github.com/virtio-win/kvm-guest-drivers-windows
- BCDEdit /debug: https://learn.microsoft.com/en-us/windows-hardware/drivers/devtest/bcdedit--debug
- BCDEdit /set boot options: https://learn.microsoft.com/en-us/windows-hardware/drivers/devtest/bcdedit--set
- Bug Check Code Reference: https://learn.microsoft.com/en-us/windows-hardware/drivers/debugger/bug-check-code-reference2

## Performance and Reliability

- Event Tracing for Windows reference: https://learn.microsoft.com/en-us/windows/win32/etw/event-tracing-reference
- Instrumenting code with ETW: https://learn.microsoft.com/en-us/windows-hardware/test/weg/instrumenting-your-code-with-etw
- Windows Performance Recorder and Analyzer troubleshooting: https://learn.microsoft.com/en-us/troubleshoot/windows-server/support-tools/support-tools-xperf-wpa-wpr
- .NET diagnostic tools overview: https://learn.microsoft.com/en-us/dotnet/core/diagnostics/
- dotnet-counters: https://learn.microsoft.com/en-us/dotnet/core/diagnostics/dotnet-counters

## Source Use Policy

- Intel and AMD manuals are authoritative for CPU structures, control bits, entry/exit behavior, and nested paging semantics.
- Microsoft Learn is authoritative for driver build, signing, deployment, and Windows Hypervisor Platform behavior.
- Linux kernel documentation is authoritative for `bzImage`, `boot_params`, initrd/initramfs handoff, and kernel command-line behavior.
- OASIS virtio and UEFI ACPI specifications are authoritative for virtio and ACPI table behavior.
- Microsoft Direct3D documentation is authoritative for host-side Windows texture and rendering pipeline concepts.
- QEMU documentation is authoritative for qcow2 and qemu-img behavior.
- QEMU virtio-gpu documentation is a practical reference for display device modes, while OASIS virtio remains the protocol authority.
- QEMU Guest Agent documentation is a useful reference for host/guest operations such as guest info, time setting, file operations, and command allow/block lists.
- SPICE agent documentation is a useful reference for clipboard and display-integration concepts, but AegisVMCore should keep its own conservative security model.
- Microsoft Learn is authoritative for Windows UEFI, ACPI, Hyper-V interface, BCDEdit, and bugcheck behavior.
- virtio-win is the primary upstream reference for Windows virtio driver source and packaging notes.
- Microsoft ETW, WPR/WPA, and .NET diagnostics documentation are authoritative for future Windows-side profiling and trace collection.
- IETF RFCs are authoritative for DHCP and DNS protocol behavior.
- Secondary sources can explain concepts, but implementation decisions must trace back to official manuals or observed harness results.
