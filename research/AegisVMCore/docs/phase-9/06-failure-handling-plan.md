# Failure Handling Plan

The Linux boot lab should fail closed. Every guest run needs a deterministic stop condition and cleanup path.

## Stop Conditions

Stop the run when:

- Guest emits a kernel panic line.
- Serial output has been quiet beyond the configured timeout.
- VM exit count exceeds the configured cap.
- HLT occurs before the success marker.
- Triple fault or shutdown exit occurs.
- An unhandled I/O port or MMIO range is accessed.
- Host cancellation is requested.

## Cleanup Rules

- Stop the vCPU before freeing guest memory.
- Disable active VMX/SVM state before releasing per-CPU structures.
- Free EPT/NPT mappings after guest memory is no longer reachable by a vCPU.
- Close serial capture files after the final boot event is written.
- Return a structured result rather than throwing from normal guest failure.

## Recovery Rules

- A failed Linux boot must not leave a loaded VM object.
- A failed device emulation path must not crash the host process.
- A repeated run should start from a fresh VM context.
- Kernel driver unload must remain blocked while any VM/vCPU object is alive.

