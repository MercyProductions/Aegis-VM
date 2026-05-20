# Exact Coding Order

Phase 6 should move in this order.

1. Build and run the .NET research harness.
2. Run `diagnostics` and save JSON Lines logs.
3. Build the WDK driver skeleton without VMX/SVM enabled.
4. Test-sign the driver package on a dedicated test host.
5. Use the harness `load-unload` command for one cycle.
6. Use `driver-version` while the driver is loaded.
7. Add `QUERY_HOST_CAPS` parsing to `DriverClient`.
8. Add harness command `driver-caps`.
9. Run 20 load/unload cycles.
10. Add read-telemetry command.
11. Add per-processor state structs, but do not execute VMXON/VMRUN.
12. Add Intel VMX MSR/fixed-bit validation.
13. Add AMD SVM MSR validation.
14. Enable VMX/SVM init behind `AEGIS_ENABLE_UNSAFE_VMX_SVM_EXPERIMENTS` on a debugger-attached test machine.
15. Prove enable/disable with no guest entry.
16. Add VMCS/VMCB allocation and validation.
17. Add tiny guest memory allocation and fixed payload.
18. Enter guest once and exit via HLT.
19. Expand exit logging to CPUID, I/O, MSR, HLT, and fault paths.
20. Only after all of that, consider a diagnostics-only adapter visible in the main app.

