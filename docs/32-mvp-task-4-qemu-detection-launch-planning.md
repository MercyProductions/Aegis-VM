# MVP Task 4 - QEMU Detection and Launch Planning

## Scope

Task 4 adds QEMU backend detection and launch-plan preview only. It does not boot a VM, create disks, start QEMU, or replace the mock lifecycle backend.

The MVP boundary is:

- Mock backend remains the only backend allowed to change VM runtime state.
- QEMU can be selected per VM as a preview target.
- QEMU health checks and launch plans are safe read/preview operations.
- Generated launch plans are saved as preview artifacts under the per-VM config folder.

## Files Created

- `docs/32-mvp-task-4-qemu-detection-launch-planning.md`
- `docs/specs/mvp-qemu-launch-plan.schema.json`

## Files Edited

- `src/aegisvm-hv/BackendAdapterModels.cs`
- `src/aegisvm-hv/QemuBackendAdapter.cs`
- `src/aegisvm-host/MvpVmManager.cs`
- `src/aegisvm-ui/MainWindow.xaml`
- `src/aegisvm-ui/MainWindow.xaml.cs`
- `docs/specs/mvp-vm-profile.schema.json`
- `README.md`

## Backend Adapter Design

The existing `IBackendAdapter` contract remains the backend abstraction.

For Task 4, the MVP manager owns a dedicated `QemuBackendAdapter` instance used only for:

- `ValidateEnvironment`
- `BuildLaunchPlan`

The desktop app does not wrap QEMU as the active lifecycle backend. `Start` is intentionally blocked when a VM is set to QEMU Preview so accidental real execution cannot happen in this phase.

## Detection Rules

QEMU detection checks:

- `AEGISVM_QEMU_PATH`
- common Windows install paths
- `PATH`

`qemu-img.exe` detection checks:

- `AEGISVM_QEMU_IMG_PATH`
- common Windows install paths
- `PATH`

Firmware detection checks common edk2/OVMF paths near QEMU and under `C:\Program Files`.

Health also checks:

- QEMU version through `qemu-system-x86_64.exe --version`
- Windows Hypervisor Platform feature state
- Hyper-V feature state
- dependency capability availability

## Launch Plan Schema

Launch previews are serialized to:

`<AegisVMData>/vms/<vm-id>/config/qemu-launch-plan.preview.json`

Schema:

- `docs/specs/mvp-qemu-launch-plan.schema.json`

Main fields:

- `vmId`
- `backendId`
- `executablePath`
- `workingDirectory`
- `runtimeDirectory`
- `diskDirectory`
- `configDirectory`
- `logPath`
- `firmwarePath`
- `monitorPort`
- `arguments`
- `warnings`
- `validationErrors`
- `createdAt`

## Safe Argument Validation

QEMU preview generation uses `ProcessStartInfo.ArgumentList` semantics, not shell string execution.

Validation rejects:

- non-`qemu-system-x86_64.exe` executable targets
- control characters in launch arguments
- non-absolute runtime/config directories
- missing QEMU executable
- invalid CPU or memory values
- missing ISO paths
- occupied QEMU monitor port

Warnings are non-blocking and include:

- missing firmware for UEFI profiles
- missing disk file that would be created in a later phase
- unsupported network modes falling back to QEMU user-mode NAT
- future GPU passthrough settings

## UI Layout

The dashboard now includes:

- per-VM backend target selector: `Mock` or `QEMU Preview`
- `Save Backend`
- `Validate QEMU`
- backend status text
- QEMU path
- QEMU version and acceleration state
- dependency/capability warning list
- `Preview Launch`
- read-only launch command and argument preview

## Error Handling Rules

- Missing QEMU does not crash the app; it reports `MissingDependency`.
- Missing `qemu-img.exe` reports a warning because Task 4 does not create disks.
- Missing firmware reports a warning because some non-UEFI profiles may still plan.
- Invalid launch input is captured in `validationErrors`.
- QEMU Preview cannot start a VM in MVP Task 4.
- Preview generation persists the plan only after the VM runtime/config folders exist.

## Test Checklist

1. Build with `dotnet build AegisVM.slnx -m:1`.
2. Run the app with `dotnet run --project "src\aegisvm-ui\AegisVM.Desktop.csproj"`.
3. Create or select a mock VM profile.
4. Change `Backend Target` to `QEMU Preview` and click `Save Backend`.
5. Click `Validate QEMU`.
6. Confirm missing QEMU shows a dependency warning instead of crashing, or installed QEMU shows path/version/capabilities.
7. Click `Preview Launch`.
8. Confirm the preview panel shows the exact executable and argument list.
9. Confirm `<AegisVMData>/vms/<vm-id>/config/qemu-launch-plan.preview.json` exists.
10. Confirm clicking `Start` while QEMU Preview is selected does not boot QEMU.
11. Switch backend target back to `Mock` and confirm mock start/stop still works.

## Next Task

MVP Task 5 should add automated tests and testable seams for:

- QEMU path detection with injected paths
- launch-plan validation
- backend selection persistence
- QEMU Preview start blocking
- launch-plan JSON serialization
