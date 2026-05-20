# Phase 4: Advanced Workstation Layer

Phase 4 moves Aegis VM beyond a basic QEMU launcher and into a workstation-style control platform. QEMU remains the first real backend, but the architecture stays backend-agnostic through `IVirtualizationBackend` and `IBackendAdapter`.

## Updated Architecture

```text
Desktop UI
  -> AegisPlatformController
    -> Profile store
    -> Network store
    -> Template catalog
    -> Automation service
    -> Monitoring service
    -> Recovery service
    -> Diagnostics service
    -> Backend benchmark service
    -> IVirtualizationBackend
      -> AdapterVirtualizationBackend
        -> IBackendAdapter
          -> QemuBackendAdapter
          -> future WHP backend
          -> future Hyper-V backend
          -> future AegisVMCore backend
```

New host services:

- `TemplateCatalogService`
- `VirtualNetworkStore`
- `AutomationService`
- `MonitoringService`
- `RecoveryService`
- `BackendBenchmarkService`

## Implementation Checklist

Implemented:

- backend preference per VM.
- acceleration mode and fallback policy.
- WHPX/Hyper-V compatibility checks in backend health.
- backend benchmark scoring.
- CPU affinity mask intent with QEMU process affinity support.
- disk cache mode selection.
- I/O thread and RAM ballooning intent fields.
- GPU/rendering mode selection.
- network adapter model selection.
- storage controller selection.
- boot priority editor.
- virtual network editor.
- port forwarding model and QEMU NAT hostfwd wiring via metadata.
- firewall notes model.
- Windows 11, Windows 10, Ubuntu, Kali/Linux testing, and lightweight Linux templates.
- custom template creation from a VM.
- clone VM from template.
- auto-start support.
- pre-start and post-stop commands.
- scheduled snapshot metadata and app-start maintenance.
- auto-clean old snapshots by retention count.
- profile export/import packages.
- monitoring samples, uptime, crash count, last start.
- backend process monitoring through existing QEMU runtime.
- config backups.
- restore previous config.
- failed-start validation before launch.
- stale runtime cleanup and stop-based stuck process cleanup.
- dependency repair assistant text.

Still intentionally limited:

- bridged and host-only networking are modeled but still fall back to QEMU NAT until Windows host network integration is implemented.
- RAM ballooning is a configuration intent only; guest drivers are needed for real support.
- GPU passthrough is configuration intent only.
- embedded display is still not implemented.
- backend benchmark is a local readiness/launch-plan score, not a full VM performance benchmark yet.

## Backend Adapter Updates

`QemuBackendAdapter` now consumes:

- `BackendPreference.Acceleration`
- `BackendPreference.AllowTcgFallback`
- `VmTuningProfile.DiskCacheMode`
- `VmTuningProfile.StorageController`
- `VmTuningProfile.NetworkAdapter`
- `VmTuningProfile.GpuMode`
- `VmTuningProfile.BootPriority`
- `VmTuningProfile.CpuAffinityMask`

QEMU launch generation now includes:

- `q35,accel=whpx:tcg`, `whpx`, or `tcg` depending on backend preference.
- disk cache mode.
- NIC model selection.
- GPU mode arguments where QEMU supports them.
- boot priority order.
- optional fullscreen/headless console behavior.
- CPU affinity applied after process start when a mask is configured.

## Config Schema Updates

Added:

- `backend.provider`
- `backend.fallbackPolicy`
- `backend.acceleration`
- `backend.allowTcgFallback`
- `tuning.cpuAffinityMask`
- `tuning.enableIoThreads`
- `tuning.enableRamBallooning`
- `tuning.diskCacheMode`
- `tuning.storageController`
- `tuning.networkAdapter`
- `tuning.gpuMode`
- `tuning.bootPriority`
- `automation.autoStart`
- `automation.preStartCommand`
- `automation.postStopCommand`
- `automation.scheduledSnapshotCadence`
- `automation.snapshotRetentionCount`
- `automation.autoCleanOldSnapshots`
- `monitoring.lastStartedAt`
- `monitoring.lastStoppedAt`
- `monitoring.totalUptime`
- `monitoring.crashCount`
- `monitoring.recentSamples`

Schema:

```text
docs/specs/vm-profile.schema.json
```

## UI Screen Plan

Added screens:

- Advanced: backend selection, acceleration, fallback, CPU affinity, disk cache, I/O, ballooning, storage, NIC, GPU, boot priority, benchmark.
- Networks: virtual network editor, NAT/bridged/host-only/isolated lab intent, subnet, port rules, firewall notes.
- Templates: template gallery, clone VM from template, save VM as template.
- Automation: auto-start, pre-start command, post-stop command, scheduled snapshots, retention, export/import.
- Monitoring: uptime, crash count, last start, metric sample table.
- Recovery: config backups, restore previous config, stuck process cleanup, dependency repair assistant.

Existing screens remain:

- Dashboard.
- New VM Wizard.
- Console.
- Snapshots.
- Disks.
- Configure.
- Timeline.
- Logs.
- Diagnostics.
- Settings.

## Exact Coding Order

Completed in this phase:

1. Extend core models.
2. Extend backend health and QEMU launch generation.
3. Add host services for templates, networks, monitoring, recovery, benchmark, and automation.
4. Wire controller methods.
5. Add WPF screens and command handlers.
6. Update schema and docs.
7. Build and smoke test.

Next coding order:

1. Move WPF code-behind into MVVM view models.
2. Add QMP monitor support.
3. Replace text-based QEMU monitor control with QMP JSON commands.
4. Add SPICE/VNC or SDL embedding for a real integrated console.
5. Add Windows network integration for host-only and bridged modes.
6. Add real backend plugin discovery.
7. Add tests around template creation, network store, backup/restore, and QEMU launch arguments.
8. Add persistent diagnostics history view.
9. Add package installer/update manifests.

## Testing Plan

Unit tests:

- profile schema migration defaults.
- launch-plan generation for each backend acceleration mode.
- boot priority parsing.
- disk cache argument generation.
- template-to-profile creation.
- virtual network serialization.
- config backup and restore.
- profile export/import.

Integration tests:

- QEMU missing dependency shows warning, app still opens.
- QEMU installed health check detects executable, qemu-img, and firmware.
- disk creation creates qcow2 file.
- start prevents duplicate launches.
- invalid ISO blocks start.
- monitor port conflict blocks start.
- snapshot create/restore/delete while stopped.
- restore blocked while running.

Manual tests:

- create Windows 11 VM from wizard.
- create Ubuntu VM from template.
- create disk, boot ISO with QEMU.
- pause/resume and send Ctrl+Alt+Del.
- export and import profile.
- create config backup and restore it.
- run backend benchmark and diagnostics.

