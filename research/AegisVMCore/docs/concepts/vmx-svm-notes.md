# VT-x, AMD-V, VMCS, and VMCB Notes

This document captures the CPU virtualization concepts AegisVMCore must understand before driver implementation.

## Intel VT-x / VMX Overview

Intel VT-x exposes VMX operation. A VMM runs in VMX root operation. Guests run in VMX non-root operation. Transitions from guest to host are VM exits, and transitions from host to guest are VM entries.

Key setup concepts:

- CPUID reports whether VMX is supported.
- `IA32_FEATURE_CONTROL` controls whether VMX is enabled and locked by firmware.
- CR0 and CR4 must satisfy fixed-bit masks reported by VMX MSRs.
- A VMXON region is allocated per logical processor and initialized with the VMCS revision id.
- A VMCS region stores guest state, host state, execution controls, exit controls, and entry controls.
- `VMLAUNCH` enters a vCPU for the first time. `VMRESUME` re-enters it after exits.
- EPT is Intel's second-level address translation mechanism.

Initial research should not assume unrestricted guest, posted interrupts, APIC virtualization, or VMFUNC support. Each feature must be detected.

## AMD-V / SVM Overview

AMD-V exposes Secure Virtual Machine instructions and structures. The VMM runs in host mode. Guest execution is entered with `VMRUN`, using a Virtual Machine Control Block.

Key setup concepts:

- CPUID reports whether SVM is supported.
- `EFER.SVME` enables SVM where allowed.
- The VMCB contains guest state, intercept controls, nested paging controls, and event injection fields.
- `VM_HSAVE_PA` points to the host save area used by SVM.
- NPT is AMD's second-level address translation mechanism.
- Intercepts define which guest operations exit to the VMM.

AMD and Intel should share high-level Aegis concepts, but the low-level initialization code should remain vendor-specific.

## VMCS vs VMCB

| Area | Intel VMCS | AMD VMCB |
| --- | --- | --- |
| Guest state | VMCS guest-state fields | VMCB state-save area |
| Host state | VMCS host-state fields | Host save area plus host state handling |
| Controls | Pin, primary, secondary, exit, entry controls | Intercept vectors and control fields |
| Memory virtualization | EPT pointer | NPT control and nested CR3 |
| MSR handling | MSR bitmaps and MSR load/store lists | MSR permission map and intercepts |
| I/O handling | I/O bitmaps | I/O permission map |

## CPUID Virtualization

CPUID exits let AegisVMCore control what the guest sees:

- Hide unsupported or unsafe host features.
- Expose a stable virtual CPU model.
- Report hypervisor presence when paravirtual features exist.
- Prevent nested virtualization exposure until deliberately supported.

Initial policy should expose a conservative baseline CPU. Performance feature passthrough can come later.

## MSR Handling

MSR reads and writes can be allowed, denied, emulated, or trapped.

Initial MSR policy:

- Allow only the minimum required safe MSRs.
- Intercept unknown MSRs.
- Log guest access attempts.
- Return architecturally sane defaults for common guest probes.
- Never let guest writes alter host-critical MSRs.

## VM Exits

Early VM exits to handle:

- CPUID.
- HLT.
- RDMSR and WRMSR.
- I/O port access.
- EPT/NPT violations.
- Interrupt window.
- External interrupt.
- Shutdown or triple fault.
- Control register access.

Every exit should produce a structured event with VM id, vCPU id, reason, guest RIP, qualification, and handler result.

## Hypercalls

A hypercall is a deliberate guest-to-hypervisor ABI. AegisVMCore should not invent a production hypercall ABI in Phase 5.

Allowed research use:

- Tiny test payload can use a debug I/O port or synthetic CPUID leaf to signal the harness.
- Future paravirtual drivers may use a versioned hypercall page or vendor leaf.

Rule: no guest-visible ABI becomes stable until the security model exists.

