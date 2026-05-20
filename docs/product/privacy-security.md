# Privacy And Security

## Local Data

AegisVM stores VM profiles, disks, logs, diagnostics, exports, and settings locally. Installed mode uses `%LOCALAPPDATA%\AegisVM`. Portable mode uses `AegisVMData` beside the executable.

## Support Bundles

Support bundles are local exports. They include logs, diagnostics, VM profile JSON, settings, and a manifest.

Excluded by default:

- VM disks.
- ISO files.
- memory dumps.
- private license tokens.
- credentials.

No automatic upload is performed. The user decides whether to share a bundle.

## Crash Reports

Crash reporting is export-first. Automatic crash upload is not enabled in Phase 18.

## Licensing

Offline license validation should use signed files and pinned public keys. Real signature validation is planned, not complete.

## Drivers

AegisVMCore research drivers are not installed by the production app. Future driver installation must be explicit, signed, reversible, and visible.
