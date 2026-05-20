# Testing Checklist

## Safe Tests

- Build main app solution.
- Build AegisVMCore research solution.
- Build WDK driver skeleton.
- Run `tiny-guest-plan`.
- Run `schema-check`.
- Confirm normal `lab-smoke` refuses without `--allow-guest-run`.
- Confirm `lab-smoke --allow-guest-run` refuses when driver is not loaded.

## Driver-Loaded Tests

Run only on a dedicated test host:

- Load signed test driver.
- Run `driver-version`.
- Run `driver-caps`.
- Run `lab-smoke --allow-guest-run`.
- Confirm result is `UnsafeGateClosed` for normal skeleton build.
- Run `driver-telemetry`.
- Unload driver.

## Unsafe-Gate Tests

Run only after Phase 6 VMX/SVM init is proven:

- Build with `AEGIS_ENABLE_UNSAFE_VMX_SVM_EXPERIMENTS`.
- Create EPT/NPT identity map for lab memory.
- Enter guest.
- Handle CPUID exit.
- Handle I/O port exit.
- Handle HLT exit.
- Destroy VM.
- Unload driver.

