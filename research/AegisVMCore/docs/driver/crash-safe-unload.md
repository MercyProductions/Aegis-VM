# Crash-Safe Unload Behavior

Crash-safe unload is a first-class feature, not cleanup paperwork. A hypervisor driver that cannot reliably stop should not run guests.

## Unload Preconditions

The driver unload path requires:

- No active user handles.
- No active VM contexts.
- No running vCPU threads.
- No pending VM entries.
- No outstanding DPCs, timers, work items, or callbacks.
- No per-core VMX/SVM state left enabled.
- No mapped guest memory ranges.

## Stop Order

1. Mark driver state as stopping.
2. Reject new VM and vCPU requests.
3. Signal all vCPU run loops to stop.
4. Wait with bounded timeouts.
5. Force VM contexts into teardown if safe.
6. Disable virtualization state on each processor.
7. Free VMCS/VMCB, VMXON, host save, bitmap, and EPT/NPT memory.
8. Flush telemetry.
9. Delete symbolic link and device object.

## Failure Handling

- If a vCPU does not stop within the timeout, record a fatal unload blocker and refuse normal unload.
- If per-core VMX/SVM disable fails, record CPU id and status.
- If teardown is partial, keep the failure visible in the harness output.
- Never pretend unload succeeded when privileged CPU state may still be active.

## Telemetry on Unload

Unload records should include:

- Driver version.
- Active object counts.
- Per-core virtualization state.
- Last VM exit reason per vCPU.
- Last failing IOCTL.
- Allocation counters.
- Final unload status.

