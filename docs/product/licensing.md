# Licensing

AegisVM supports a planned free and paid tier model. The current implementation defines the architecture and validation contracts; it does not connect to a real payment or account service yet.

## Tiers

Community:

- local VM creation.
- QEMU backend.
- basic snapshots.
- support bundle export.
- self-service docs.

Pro:

- snapshot timeline.
- custom templates.
- basic automation.
- priority issue workflow.

Workstation:

- advanced networking.
- scheduled snapshots.
- deeper local diagnostics.
- preview features.

Enterprise:

- offline signed license files.
- managed policy.
- enterprise support metadata.
- future admin deployment.

## Offline Validation

Offline validation uses a signed license file. The planned flow is:

1. Parse license file.
2. Validate required fields.
3. Verify signature with a pinned public key.
4. Check tier, expiration, binding, and features.
5. Cache last-known-good state for grace-period operation.

Signature verification is not implemented yet.

## Failure Behavior

If validation fails:

- Community features stay available.
- running VMs are not stopped only because of licensing.
- diagnostics and support export remain available.
- paid-only features show a clear disabled state.
