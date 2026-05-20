# Crash-Safe Cleanup

Cleanup is part of the hypervisor, not an afterthought.

## Current Cleanup

- `LAB_DESTROY_VM` frees guest memory and the lab VM context.
- Driver unload calls `AegisLabShutdownAll`.
- `lab-smoke` destroys the VM in a `finally` block.
- Only one lab VM can exist, reducing leaked object risk.

## Future Cleanup With Real Entry

1. Block new lab IOCTLs.
2. Stop vCPU entry loop.
3. Save final register snapshot.
4. Disable interrupt injection.
5. Tear down VMCS/VMCB state.
6. Tear down EPT/NPT tables.
7. Free guest memory.
8. Clear handles.
9. Write telemetry.

## Invariants

- No guest memory free while vCPU can run.
- No VMCS/VMCB free while CPU may reference it.
- No EPT/NPT free before guest entry is impossible.
- No successful unload while virtualization state is active.

