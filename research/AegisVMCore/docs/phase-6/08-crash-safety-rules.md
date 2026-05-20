# Crash Safety Rules

Phase 6 succeeds only if the system can recover from failed initialization.

## Hard Rules

- Do not run VMX/SVM experiments on a daily-use machine.
- Do not continue after the first unexpected driver failure.
- Do not enable guest entry until load/unload and capability probes are repeatable.
- Do not free VMXON, VMCS, VMCB, host save, bitmap, or EPT/NPT memory while any vCPU can still run.
- Do not unload with active virtualization state.
- Do not ignore Hyper-V/VBS conflict warnings.
- Do not expose the driver through the desktop app.

## Failure Handling

- Any failed per-processor init must unwind processors already initialized.
- Any failed VMCS/VMCB setup must free all allocated structures.
- Any failed guest entry must mark the vCPU faulted and block further entries.
- Any telemetry read failure must keep the driver loaded for debugger inspection unless the test plan says otherwise.

## Unload Preconditions

- No user handles.
- No active VM contexts.
- No active vCPU contexts.
- No active VMX/SVM state.
- No pending DPC/work item/timer callbacks.
- No mapped guest memory.

