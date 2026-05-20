# vCPU and VM-Exit Lifecycle

AegisVMCore should model vCPUs explicitly. The vCPU lifecycle is the heart of scheduling, pause/resume, crash reporting, and debugging.

## vCPU States

| State | Meaning |
| --- | --- |
| `Created` | Usermode requested a vCPU, but hardware structures are not initialized |
| `Initialized` | VMCS/VMCB and memory mappings are ready |
| `Runnable` | vCPU can enter guest mode |
| `Running` | A host thread is inside guest execution |
| `Exiting` | Hardware returned control to the driver |
| `Paused` | User requested pause or scheduler withheld execution |
| `Stopping` | Teardown requested |
| `Faulted` | An unrecoverable exit or driver error occurred |
| `Destroyed` | vCPU resources are released |

## Run Loop Shape

The usermode controller should drive the loop through a blocking `RUN_VCPU` operation, or through a worker model owned by the controller.

```text
while vm is running:
  prepare interrupt window and pending events
  enter guest
  receive exit reason
  write structured exit event
  dispatch exit
  if exit needs usermode device emulation:
    return to controller
  if stop or pause requested:
    leave loop
```

## Exit Classes

| Exit class | Initial handling |
| --- | --- |
| CPUID | Emulate based on virtual CPU policy |
| HLT | Mark vCPU idle or stopped for tiny payload |
| I/O port | Route to debug console or device emulator |
| RDMSR/WRMSR | Emulate known MSRs, reject unknown writes |
| EPT/NPT violation | Distinguish MMIO, permission fault, and invalid mapping |
| External interrupt | Record and resume if safe |
| Interrupt window | Inject pending virtual interrupt later |
| Control register access | Validate guest mode transitions |
| Triple fault/shutdown | Mark VM crashed |

## Scheduling Notes

Phase 5 should not build a custom CPU scheduler. The first implementation can dedicate one host thread per vCPU and let Windows schedule those threads.

Later tuning can explore:

- CPU affinity and pinning.
- Priority classes.
- vCPU overcommit policy.
- Halt polling.
- Coalesced wakeups.
- NUMA awareness.

## Debugging Fields

Every exit record should capture:

- VM id.
- vCPU id.
- Timestamp.
- Exit reason.
- Guest RIP.
- Guest RSP.
- Exit qualification.
- Handler name.
- Handler result.
- Whether usermode emulation is required.

