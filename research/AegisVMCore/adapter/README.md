# AegisVMCore Future Backend Adapter

This folder is for the future adapter that connects AegisVMCore to the existing backend abstraction.

Phase 5 status:

- Design only.
- No production project reference.
- No VM launch support.
- No driver loading from the UI.

Future behavior:

- Report environment status.
- Build dry-run launch plans.
- Surface harness logs.
- Refuse production VM launch until tiny guest and unload milestones pass.

The adapter must coexist with QEMU. It is an optional backend, not a replacement.

