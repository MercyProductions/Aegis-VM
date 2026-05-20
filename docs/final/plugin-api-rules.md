# Plugin API Rules

The plugin API exists to extend AegisVM without letting untrusted code become part of the trusted VM control plane.

## Manifest Requirements

Every plugin must declare:

- plugin ID
- display name
- publisher
- plugin version
- supported AegisVM API version
- permissions
- entry point
- checksum or signature metadata
- support URL or local support contact

Plugins without a valid manifest are not loaded.

## Permission Model

Default-allowed permission:

- `ReadVmMetadata`: read VM IDs, names, guest OS labels, and lifecycle state.

Default-deny sensitive permissions:

- `ModifyVmProfiles`
- `StartStopVm`
- `ReadLogs`
- `ExportSupportBundle`
- `NetworkConfiguration`
- `DiskManagement`
- `ExperimentalBackend`
- `NativeDriverAccess`

Sensitive permissions require user consent. Lifecycle, disk, export, experimental backend, and native driver permissions require signed plugins.

## Deny Rules

Plugins are denied when:

- manifest schema is invalid
- plugin API version is unsupported
- requested permission is not declared
- user has disabled the plugin
- plugin is unsigned and requests a signed-only permission
- VM is running and the plugin requests destructive disk/profile changes
- native route readiness gates are failing
- stable channel blocks native driver access

## Audit Rules

AegisVM must log:

- plugin load result
- manifest validation failure
- permission grant
- permission denial
- VM lifecycle request
- disk management request
- support bundle export request
- experimental backend request

Audit logs should include plugin ID, permission, VM ID when applicable, result, and reason.

## Stable API Rules

Before third-party plugin support is considered stable:

- permission evaluator must be implemented
- plugin manifest schema must be versioned
- signed plugin verification must exist
- UI must show granted permissions
- user must be able to disable plugins
- plugin failures must not crash the host app
- native driver access must remain unavailable on stable channel
