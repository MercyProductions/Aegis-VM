# MVP Task 3 - VM Creation Wizard

## Scope

Task 3 adds a guided creation flow for persisted mock VM profiles. It remains an MVP feature and does not connect to real virtualization, QEMU, WHPX, disk creation, or process launch.

## Files Created

- `src/aegisvm-host/MvpVmCreationRequest.cs`
- `src/aegisvm-ui/CreateVmWizardWindow.xaml`
- `src/aegisvm-ui/CreateVmWizardWindow.xaml.cs`
- `docs/31-mvp-task-3-vm-creation-wizard.md`

## Files Edited

- `src/aegisvm-host/MvpVmManager.cs`
- `src/aegisvm-ui/MainWindow.xaml`
- `src/aegisvm-ui/MainWindow.xaml.cs`
- `docs/specs/mvp-vm-profile.schema.json`
- `README.md`

## UI Layout

The dashboard keeps the selected-profile editor from Task 2 and changes the creation entry point to `New VM...`.

The wizard is a modal two-step flow:

1. `Basics`
   - VM name
   - OS type
   - installer ISO path with browse button
   - backend selector fixed to `Mock`
   - CPU core count
   - memory in MB
   - disk size in GB
   - network mode
2. `Review`
   - read-only creation summary
   - validation result list
   - final create action

## Validation Logic

Creation validation lives in `MvpVmManager.ValidateCreationRequest` so UI and host logic share one rule set.

Rules:

- VM name is required and limited to 120 characters.
- CPU count must be between 1 and 64.
- RAM must be at least 512 MB.
- Disk size must be at least 1 GB.
- Network mode must be `Nat` or `Disabled` for MVP.
- Backend must be `mock`.
- ISO path is optional, but when provided it must point to an existing `.iso` file.

## Config Schema

The MVP profile schema now includes:

- `osType`
- optional `isoPath`
- `hardware.firmwareMode`
- `hardware.enableUefi`
- `hardware.enableSecureBoot`
- `disks[]` metadata for the primary mock system disk
- `metadata` for implementation-owned keys such as `mvp.backend`

The wizard creates disk metadata only. It does not allocate or write a real virtual disk file.

## Failure Behavior

- Invalid wizard input blocks creation and shows validation messages.
- Host validation is repeated before persistence.
- Failed creation logs an error in the dashboard.
- No partial real VM runtime exists in this phase, so rollback is limited to not saving an invalid profile.

## Test Checklist

1. Build with `dotnet build AegisVM.slnx -m:1`.
2. Run the app with `dotnet run --project "src\aegisvm-ui\AegisVM.Desktop.csproj"`.
3. Click `New VM...`.
4. Try creating with an empty name and confirm validation blocks creation.
5. Enter a valid name, OS type, CPU, RAM, disk size, NAT network, and no ISO.
6. Confirm the review screen shows the selected values.
7. Click `Create` and confirm the VM appears on the dashboard.
8. Confirm selected VM details show ISO and primary disk metadata.
9. Start and stop the VM with the mock backend.
10. Close and reopen the app and confirm the wizard-created profile persists.
11. Confirm the profile JSON includes `osType`, `isoPath`, `disks`, and `metadata`.

## Next Task

MVP Task 4 should add focused automated tests for:

- creation request validation
- wizard-created profile persistence
- corrupt profile quarantine regression
- mock lifecycle state persistence
- import/export profile safety
