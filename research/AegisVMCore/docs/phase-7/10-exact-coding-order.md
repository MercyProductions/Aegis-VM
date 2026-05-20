# Exact Coding Order

1. Add lab IOCTL structs and exit reason enum.
2. Add one-VM, one-vCPU kernel lab state.
3. Allocate and free guest memory.
4. Load fixed-size tiny guest code into guest memory.
5. Add register snapshot ABI.
6. Add safe `RUN_VCPU` result that reports `UnsafeGateClosed`.
7. Add harness `tiny-guest-plan`.
8. Add harness `lab-smoke`.
9. Add driver-loaded tests for create/load/run/destroy plumbing.
10. Add EPT/NPT table builders.
11. Add VMCS/VMCB guest state population.
12. Add CPUID exit handler.
13. Add I/O port exit handler.
14. Add HLT exit handler.
15. Add final register capture after each exit.
16. Add faulted-state cleanup and unload stress tests.

