# Shared Folder and Clipboard Design

## Shared Folders

The first shared folder model is not a kernel filesystem driver. It is a controlled file transfer broker:

```text
guest request
  -> channel message
  -> path policy
  -> permission policy
  -> bounded host file access
  -> chunked response
```

Initial shared folders should be read-only. Write support comes later after crash-safe temporary files, rename-on-commit, metadata checks, conflict handling, and audit logs exist.

## File Transfer Metadata

Each transfer should include:

- Folder ID.
- Guest relative path.
- Operation.
- Offset and length for chunking.
- Expected total size.
- Request ID.
- Policy decision.

## Clipboard

Clipboard sync starts as text-only:

- Host-to-guest text.
- Guest-to-host text.
- Maximum payload size.
- Redacted logs.
- Explicit enablement.

Binary data and drag/drop are separate features. They should reuse file-transfer policy instead of bypassing it.
