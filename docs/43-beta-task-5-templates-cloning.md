# Beta Task 5 VM Templates and Cloning

## Scope Decision

This is Stable Beta work. The implementation makes common VM creation repeatable without adding risky live cloning:

- Built-in templates are available for Windows 11, Windows 10, Ubuntu, Kali/Linux testing, and lightweight Linux.
- Custom templates are JSON files stored in the local template catalog.
- Templates describe VM shape only. They do not include disk contents, snapshots, ISO files, secrets, or runtime state.
- VM cloning requires a stopped source VM.
- Disk cloning is optional and uses `qemu-img convert` through the existing QEMU backend adapter.

## Implemented Files

- `src/aegisvm-host/TemplateCatalogService.cs`
- `src/aegisvm-host/MvpVmManager.cs`
- `src/aegisvm-ui/MainWindow.xaml`
- `src/aegisvm-ui/MainWindow.xaml.cs`
- `docs/specs/vm-template.schema.json`

## Template Schema

Templates include:

- `id`
- `name`
- `osType`
- `preset`
- `cpuCount`
- `memoryMb`
- `diskGb`
- `firmwareMode`
- `storageController`
- `networkAdapter`
- `gpuMode`
- `notes`

Custom templates are saved under:

```text
<app-data>/templates/*.template.json
```

## Built-In Templates

- Windows 11: balanced Windows test VM, UEFI, NVMe, E1000 networking.
- Windows 10: compatibility test VM, UEFI, NVMe, E1000 networking.
- Ubuntu: balanced Linux VM with virtio networking.
- Kali / Linux Testing: developer/test Linux lab shape with virtio networking.
- Lightweight Linux: low-resource Linux VM.

## Clone Flow

1. User selects a source VM.
2. User enters a clone name.
3. User chooses whether to clone disk files.
4. AegisVM checks source runtime state through both the selected backend and QEMU runtime state.
5. If the source is running, starting, paused, or stopping, clone is blocked.
6. A new VM id and VM folder are created.
7. Profile hardware, tuning, backend preference, ISO path, console mode, and network mode are copied.
8. Snapshots, runtime state, automation state, monitoring history, and port forwarding rules are not copied.
9. If disk cloning is enabled, each disk is copied to the new VM disk folder with `qemu-img convert`.
10. If disk cloning is disabled, disk metadata is copied with new target paths but no backing data.
11. The new profile and disk manifests are saved.

## Disk Clone Safety Rules

- Source VM must be stopped.
- Missing source disk files block disk cloning.
- Disk copies are written only inside the new VM disk folder.
- Port forwarding rules are intentionally cleared to avoid host port conflicts.
- Snapshot metadata is intentionally not copied.
- Partial clone folders are cleaned up when disk clone setup fails.
- Disk Manager clone now creates a detached cloned disk using `qemu-img convert`.

## UI Updates

- Template catalog grid in the left editor panel.
- Template recommendation summary.
- Create From Template button.
- Save Selected VM As Template button.
- Import Template button.
- Export Template button.
- Clone Selected VM button.
- Clone disk files checkbox.

## Testing Checklist

- Build with `dotnet build AegisVM.slnx -m:1 -v:minimal`.
- Confirm built-in templates appear in the Templates & Clone panel.
- Create a VM from each built-in template and confirm CPU/RAM/disk/firmware/network adapter match recommendations.
- Save an existing VM as a custom template and confirm it appears after reload.
- Export a template to `.template.json`.
- Import that `.template.json` and confirm it appears in the catalog.
- Clone a stopped VM with disk cloning disabled and confirm new disk paths are created without sharing source disk paths.
- Clone a stopped VM with disk cloning enabled and confirm copied disk files appear in the new VM disk folder.
- Attempt to clone a running VM and confirm the action is blocked.
- Confirm cloned VMs have no copied snapshots and no copied port forwarding rules.
- Use Disk Manager Clone on a stopped VM disk and confirm a detached cloned disk appears.

## Known Limitations

- Template editing is intentionally limited to saving a selected VM as a new custom template.
- Built-in templates are not deleted or modified by import.
- Disk cloning requires `qemu-img.exe`.
- Cloning does not create linked clones or differential disk chains yet.
- Cloning does not regenerate guest identity, machine SID, SSH host keys, or cloud-init state inside the guest.
- Template import/export is local JSON only; no remote template catalog exists.

## Next Task

Beta Task 6 should focus on dashboard observability: uptime, boot duration, crash history, backend process state, compact resource summaries, and clearer status explanations for non-expert users.
