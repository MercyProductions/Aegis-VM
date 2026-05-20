# Fault Handling Strategy

The lab must fail closed.

## Recoverable Faults

- Invalid VM handle.
- Invalid vCPU handle.
- Guest code not loaded.
- Guest RIP outside memory.
- Guest program too large.
- Unsafe gate closed.

These return structured status and leave the driver loaded.

## Fatal Faults

- VM entry fails after hardware state is partially initialized.
- Unexpected triple fault.
- EPT/NPT root is invalid.
- Per-processor virtualization state cannot be shut down.

These mark the lab VM faulted and block further entry attempts until destroy.

## Harness Policy

- Stop after the first failed lab step.
- Always try to destroy the lab VM in `finally`.
- Keep JSON Lines logs even when a step fails.
- Never auto-retry guest entry.

