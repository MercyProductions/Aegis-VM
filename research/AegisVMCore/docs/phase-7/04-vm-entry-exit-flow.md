# VM Entry/Exit Flow

Phase 7 separates the safe control path from real guest entry.

## Safe Skeleton Flow

```text
harness
  -> open driver
  -> create lab VM
  -> create vCPU
  -> load tiny guest bytes at 0x1000
  -> request run
  -> driver returns UnsafeGateClosed
  -> read register snapshot
  -> destroy lab VM
```

## Future Hardware Flow

```text
run vCPU
  -> validate VM/vCPU handles
  -> validate guest code loaded
  -> ensure virtualization initialized
  -> map guest memory through EPT/NPT
  -> populate VMCS/VMCB guest state
  -> enter guest
  -> receive VM exit
  -> capture exit reason and registers
  -> handle CPUID/I/O/HLT
  -> return structured result to usermode
```

## Gate

Real entry is unavailable unless `AEGIS_ENABLE_UNSAFE_VMX_SVM_EXPERIMENTS` is defined. The default build always returns an `UnsafeGateClosed` result.

