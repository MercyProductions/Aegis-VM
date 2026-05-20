# Safe Test Harness Plan

The AegisVMCore harness is a manually-run research tool. It should prove safety before the desktop app ever talks to the driver.

## Harness Goals

- Verify host prerequisites.
- Exercise driver load/unload behavior.
- Probe CPU virtualization capabilities.
- Run tiny controlled guest payloads only after earlier levels pass.
- Produce structured logs that can be attached to crash reports.

## Required Environment

- Windows 11 test host.
- WDK installed for driver build and signing.
- Test signing configured only on the dedicated test machine.
- Administrator console for driver install/uninstall tests.
- Kernel debugging available before VMX/SVM run-loop experiments.
- Recovery media or restore point for early kernel experiments.

## Harness Levels

| Level | Name | Description | Kernel risk |
| --- | --- | --- | --- |
| L0 | Static contract check | Validate schemas, docs, and ABI definitions | None |
| L1 | Usermode diagnostics | Check CPU vendor, OS version, Hyper-V/VBS state, RAM, disk, and admin rights | None |
| L2 | Driver lifecycle | Load, query version, unload, repeat | Low |
| L3 | Capability probe | Driver reports VMX/SVM/EPT/NPT/MSR bitmap support without enabling virtualization | Low |
| L4 | Enable/disable virtualization | Enter and leave VMX root or enable/disable SVM per core with no guest | Medium |
| L5 | VMCS/VMCB init | Allocate structures, initialize host/guest fields, tear down | Medium |
| L6 | Tiny guest halt loop | Run one vCPU with a small payload that exits through HLT or I/O | High |
| L7 | Exit matrix | Exercise CPUID, MSR, I/O, EPT/NPT fault, and interrupt-window exits | High |
| L8 | Firmware experiment | Attempt UEFI firmware path with strict rollback | Very high |
| L9 | Integration services model | Validate storage, networking, and guest tools policies in usermode only | None |
| L10 | Windows compatibility model | Validate Windows UEFI, ACPI, device, diagnostics, and failure-capture plans in usermode only | None |
| L11 | Display console model | Validate framebuffer, dirty rectangles, input, resize, fallback console, and metrics in usermode only | None |
| L12 | Reliability model | Validate profiler, exit analytics, resource tracking, watchdogs, crash reports, and stress definitions in usermode only | None |

## Harness Command Shape

The first harness should be a .NET console app or PowerShell wrapper that can run only non-invasive checks:

```text
AegisVMCore.Harness diagnostics
AegisVMCore.Harness driver-version
AegisVMCore.Harness load-unload --repeat 20
AegisVMCore.Harness caps
AegisVMCore.Harness vmxon-smoke --requires-kd
AegisVMCore.Harness run-tiny-guest --requires-kd --trace
AegisVMCore.Harness guest-tools-smoke
AegisVMCore.Harness windows-guest-smoke
AegisVMCore.Harness display-smoke
AegisVMCore.Harness reliability-smoke
```

## Logging Requirements

- Write one JSON Lines log per run under `research/AegisVMCore/logs`.
- Include run id, host name hash, OS build, CPU vendor, feature bits, driver version, and test level.
- Never log raw guest memory by default.
- Capture structured errors with component, operation, status code, and recovery action.
- Flush logs before driver unload and after every failed IOCTL.

## Failure Policy

- If a test fails, the harness stops at that level.
- A failed driver load must not trigger automatic retries.
- A failed vCPU run must force VM destruction and driver state validation.
- Any bug check, hang, or unrecoverable driver condition demotes the milestone back to the previous safe level.
