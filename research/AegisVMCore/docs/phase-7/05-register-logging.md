# Register Logging System

Register visibility is the main proof that the hypervisor controls guest execution.

## Register Snapshot

The Phase 7 ABI includes:

- RIP.
- RSP.
- RFLAGS.
- RAX, RBX, RCX, RDX.
- RSI, RDI, RBP.
- CR0, CR3, CR4.

## Logging Points

- After vCPU creation.
- Before guest entry.
- After each VM exit.
- On faulted exit.
- Before VM destruction.

## Harness Output

`lab-smoke --allow-guest-run` serializes VM info, vCPU info, run result, and register snapshot to JSON. In normal skeleton builds, the run result contains `UnsafeGateClosed`.

