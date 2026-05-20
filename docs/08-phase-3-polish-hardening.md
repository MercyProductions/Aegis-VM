# Phase 3: Polish, Reliability, and Daily-Use Hardening

Phase 3 turns the QEMU-backed manager into a more usable virtualization app. It does not build a custom hypervisor. The goal is a stable control plane that can handle simple Windows and Linux test VMs while keeping the backend interface replaceable.

## Updated Folder Structure

```text
VM/
  docs/
    08-phase-3-polish-hardening.md
    specs/
      vm-profile.schema.json
  src/
    aegisvm-core/
      Models.cs
    aegisvm-hv/
      IBackendAdapter.cs
      QemuBackendAdapter.cs
      BackendAdapterModels.cs
      BackendWorkspace.cs
    aegisvm-host/
      AegisPlatformController.cs
      VmProfileValidator.cs
      HostDiagnosticsService.cs
      AegisPaths.cs
      VmProfileStore.cs
      AegisLogStore.cs
    aegisvm-ui/
      MainWindow.xaml
      MainWindow.xaml.cs
```

## Implementation Checklist

Implemented:

- VM creation wizard with OS type, ISO, preset, CPU/RAM, disk, firmware, network, console mode, and summary validation.
- Performance presets: Low Resource, Balanced, Performance, Developer Mode, Gaming/Test Mode.
- Snapshot timeline with create, restore, delete, notes, disk captures, and restore safety checks.
- Virtual disk manager with create missing disk, resize, clone, compact, attach, detach, format, size, and path display.
- Console tab with external display fallback, fullscreen-next-boot mode, pause/resume, and Ctrl+Alt+Del injection through QEMU monitor.
- Reliability checks for missing ISO, missing disks, invalid CPU/RAM, duplicate launches, QEMU dependency issues, and monitor port conflicts.
- QEMU crash detection for unexpected process exits.
- Recovery from stale runtime state after exited QEMU processes.
- Diagnostics module for backend health, QEMU tools, UEFI firmware, disk space, runtime folders, virtualization support, WHPX, Hyper-V, RAM, and networking.
- Log filter by severity.
- Portable app folder support through `AEGISVM_HOME` or a `portable.aegisvm` marker beside the executable.
- Updated config schema for Phase 3 fields.

## UI Screen Breakdown

Dashboard:

- VM list with state, guest, CPU/RAM, network, disk, ISO.
- Selected VM status, boot progress, last error, controls, live metrics.
- Recent events and logs.

New VM Wizard:

- OS type.
- ISO picker.
- performance preset.
- CPU/RAM recommendations.
- disk size.
- UEFI/BIOS choice.
- network mode.
- console mode.
- summary and validation before creation.

Console:

- External QEMU display placeholder.
- display mode controls.
- fullscreen-next-boot.
- pause/resume.
- send Ctrl+Alt+Del.
- live logs.

Snapshots:

- snapshot name and notes.
- snapshot timeline.
- create, restore, delete.
- restore safety message.

Disks:

- attached/detached disk list.
- format, bus, capacity, size on disk, path.
- create, resize, clone, compact, attach, detach.

Configure:

- direct VM profile editor.
- JSON config preview.
- QEMU launch preview.

Diagnostics:

- host/backend diagnostics.
- selected VM validation issues.

Logs:

- severity filter.
- refresh and clear view.

Settings:

- backend status.
- QEMU executable.
- qemu-img.
- firmware path.
- profile, disk, and log directories.

## Config Schema Updates

Added profile fields:

- `osType`
- `preset`
- `consoleMode`
- `bootProgress`
- `lastError`

Added hardware fields:

- `firmwareMode`

Added disk fields:

- `format`
- `isAttached`
- `sizeOnDiskBytes`
- `notes`

Expanded snapshot fields:

- `state`
- `sourceState`
- `directory`
- `disks[]`

## Snapshot Data Model

```text
VmSnapshotDefinition
  Id
  Name
  CreatedAt
  Kind
  State
  SourceState
  Notes
  Directory
  Disks[]

VmSnapshotDisk
  DiskId
  OriginalPath
  SnapshotPath
  CapacityGb
  Format
  SizeOnDiskBytes
```

Current safety policy:

- Snapshots are powered-off disk-copy snapshots.
- Restore requires the VM to be stopped.
- Restore backs up overwritten disk files before copying snapshot disks back.
- Running-memory snapshots are intentionally not implemented yet.

## Disk Manager Data Model

```text
VirtualDiskDefinition
  Id
  DisplayName
  Path
  CapacityGb
  Format
  Bus
  IsSparse
  IsAttached
  SizeOnDiskBytes
  Notes
  CreatedAt
```

Current QEMU operations:

- create: `qemu-img create -f qcow2`
- resize: `qemu-img resize`
- clone: `qemu-img convert`
- compact: `qemu-img convert -c` with backup retained

## Diagnostics Module Design

`HostDiagnosticsService` runs host-level checks and returns a structured `DiagnosticReport`.

Checks:

- backend health.
- QEMU executable.
- qemu-img.
- UEFI firmware.
- disk space.
- runtime folders.
- RAM availability.
- virtualization support through `systeminfo.exe`.
- WHPX optional feature through DISM.
- Hyper-V optional feature through DISM.
- basic networking mode status.

`VmProfileValidator` validates selected VM profiles and launch plans.

Checks:

- invalid name.
- invalid CPU/RAM.
- missing ISO.
- missing disk path.
- disk capacity.
- duplicate disk IDs.
- backend launch warnings/errors.
- monitor port conflicts.

## Exact Next Coding Tasks

1. Split the WPF code-behind into MVVM view models and command objects.
2. Add unit tests for `VmProfileValidator`, `HostDiagnosticsService`, and QEMU launch-plan generation.
3. Add a real embedded console strategy: SDL window embedding, SPICE/VNC client, or QEMU display capture backend.
4. Add QMP JSON monitor support to replace HMP text monitor commands.
5. Add guest boot heartbeat detection through QEMU guest agent when installed.
6. Add Linux-friendly defaults and virtio driver warnings per OS type.
7. Add import/export of VM bundles.
8. Add safe delete workflow for disk files, separate from detach.
9. Add snapshot integrity verification before restore.
10. Add update manifest model for backend, app, and guest tools.

