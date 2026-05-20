# VMX/SVM Initialization Checklist

This checklist must be completed before enabling `AEGIS_ENABLE_UNSAFE_VMX_SVM_EXPERIMENTS`.

## Shared Checks

- Run on a dedicated test machine.
- Kernel debugger attached or ready.
- Test signing enabled.
- Harness load/unload passes repeatedly.
- `QUERY_HOST_CAPS` confirms virtualization support.
- Hyper-V/VBS/HVCI conflict status is understood.
- Per-processor execution strategy is defined.
- All allocations have explicit teardown paths.

## Intel VMX Checklist

- CPUID.1:ECX.VMX is set.
- `IA32_FEATURE_CONTROL` is locked and permits VMXON outside SMX.
- CR0 fixed bits are applied from `IA32_VMX_CR0_FIXED0` and `IA32_VMX_CR0_FIXED1`.
- CR4 fixed bits are applied from `IA32_VMX_CR4_FIXED0` and `IA32_VMX_CR4_FIXED1`.
- CR4.VMXE is set only on processors being initialized.
- VMXON region is page-aligned, nonpaged, and initialized with the VMCS revision id.
- VMCS region is page-aligned, nonpaged, and initialized with the VMCS revision id.
- VMXON failure unwinds every processor that already succeeded.
- VMXOFF runs before freeing VMXON or VMCS memory.

## AMD SVM Checklist

- CPUID.80000001H:ECX.SVM is set.
- Firmware has not disabled SVM.
- EFER.SVME is enabled only after validation.
- Host save area is allocated and registered.
- VMCB is allocated, aligned, and zero-initialized.
- Intercepts are configured for CPUID, MSR, I/O, HLT, and shutdown.
- NPT is disabled until the memory map is ready, or configured with a tiny safe identity map.
- Shutdown clears active state before freeing VMCB memory.

## Entry Gate

No guest entry until:

- VMX/SVM enable/disable works repeatedly.
- VMCS/VMCB initialization validates without entering guest mode.
- Telemetry can be read after failure.
- The unload path works after failed initialization.

