# AegisVMCoreDrv

This is the placeholder for the future Windows kernel driver.

Phase 6 adds a WDK skeleton with:

- Driver entry.
- Clean unload.
- Device object creation.
- Symbolic link creation.
- `GET_VERSION` IOCTL.
- `QUERY_HOST_CAPS` IOCTL.
- `READ_TELEMETRY` IOCTL.
- Structured internal state.
- Gated VMX/SVM initialization stubs.
- Phase 7 lab VM/vCPU/guest-code/register plumbing.
- No real VM entry unless unsafe VMX/SVM experiments are explicitly enabled.

Driver work must happen on a dedicated test environment with test signing and kernel debugging ready.
