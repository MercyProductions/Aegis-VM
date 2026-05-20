# MVP Task 8 - Virtual Disk Manager

## Scope

Task 8 adds a minimal virtual disk manager to the MVP desktop app. It supports creating, attaching, detaching, validating, and safely deleting VM disk metadata and backing files. It does not add a custom storage engine, live disk hotplug, advanced resize, compaction, or clone workflows.

## Files Created

- `docs/36-mvp-task-8-virtual-disk-manager.md`
- `docs/specs/mvp-disk-metadata.schema.json`

## Files Edited

- `src/aegisvm-host/AegisPaths.cs`
- `src/aegisvm-host/MvpVmManager.cs`
- `src/aegisvm-ui/MainWindow.xaml`
- `src/aegisvm-ui/MainWindow.xaml.cs`
- `README.md`

## Disk Metadata Model

The MVP disk manager uses the existing `VirtualDiskDefinition` model:

- `id`
- `displayName`
- `path`
- `capacityGb`
- `format`
- `bus`
- `isSparse`
- `isAttached`
- `sizeOnDiskBytes`
- `notes`
- `createdAt`

Supported MVP formats:

- `qcow2`
- `raw`

## Storage Layout

Each VM already owns a disk folder:

```text
%LOCALAPPDATA%\AegisVM\vms\<vm-id>\disks\
```

Backing images are created in that folder:

```text
%LOCALAPPDATA%\AegisVM\vms\<vm-id>\disks\<safe-name>.qcow2
%LOCALAPPDATA%\AegisVM\vms\<vm-id>\disks\<safe-name>.raw
```

Per-disk metadata manifests are stored separately:

```text
%LOCALAPPDATA%\AegisVM\vms\<vm-id>\disks\metadata\<disk-id>.disk.json
```

The VM profile also stores the disk list so the dashboard can load without scanning disk folders.

## QEMU Disk Creation

Disk creation is delegated to `qemu-img.exe` through the QEMU backend adapter.

Command shape:

```text
qemu-img.exe create -f qcow2 <disk-path> <capacity>G
qemu-img.exe create -f raw <disk-path> <capacity>G
```

The manager owns path selection and safety policy. The adapter owns process execution and log capture.

## UI Updates

The dashboard now includes a `Virtual Disks` panel below the VM profile list.

Controls:

- `Create`: creates a qcow2/raw disk and saves metadata.
- `Attach`: marks the selected disk as attached.
- `Detach`: marks the selected disk as detached after confirmation.
- `Delete`: removes metadata and, after warning, deletes the backing file only if it is inside the VM disk folder.
- `Clone`: placeholder only.
- `Resize`: placeholder only.

The grid shows:

- attached state
- disk name
- format
- capacity
- size on disk
- full path

## Safety Rules

- MVP supports only qcow2 and raw disks.
- New disks are created under the selected VM disk folder.
- Deleting a backing file is allowed only inside that VM disk folder.
- Metadata files are stored under `disks/metadata`.
- Attach, detach, and delete require the VM to be stopped.
- Deleting an attached disk requires a warning confirmation.
- Start validation rejects unsupported disk formats and empty paths.
- If an attached disk previously existed and is now missing, QEMU start refuses to recreate it automatically.
- Clone and resize are placeholders in Task 8.

## Test Checklist

1. Build with `dotnet build AegisVM.slnx -m:1`.
2. Run the app and select a VM.
3. Choose `qcow2`, enter a name and size, then click `Create`.
4. Confirm the disk appears in the grid as attached.
5. Confirm the disk file exists under `vms/<vm-id>/disks`.
6. Confirm the metadata file exists under `vms/<vm-id>/disks/metadata`.
7. Detach the disk and confirm the backing file remains.
8. Attach the disk again and confirm metadata updates.
9. Delete the attached disk and confirm a warning appears.
10. Confirm delete removes metadata and only deletes the backing file when it is under the VM disk folder.
11. Select QEMU backend and click `Preview Launch`; confirm attached disks appear in the launch plan.
12. Remove an attached disk backing file after it has existed and confirm start refuses to recreate it silently.
13. Click `Clone` and `Resize`; confirm they log placeholder messages only.

## Next Task

MVP Task 9 should add automated tests and injectable seams:

- disk path safety tests
- disk manifest write/delete tests
- qemu-img creation tests with a fake process runner
- start validation tests for missing/unsupported disks
- UI-independent manager tests for attach, detach, and delete
