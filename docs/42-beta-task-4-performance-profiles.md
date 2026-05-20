# Beta Task 4 Performance Profiles and Resource Tuning

## Scope Decision

This is Stable Beta work. The implementation adds practical tuning without turning the app into a hardware lab:

- Built-in profiles set CPU, RAM, disk cache, acceleration, and fallback policy.
- A custom editor allows explicit CPU/RAM/cache/acceleration changes.
- Host resource diagnostics warn about overcommit before boot.
- QEMU launch planning maps cache and acceleration into concrete arguments.
- Native AegisVMCore acceleration remains blocked from production QEMU launches.

## Implemented Files

- `src/aegisvm-host/PerformanceTuningModels.cs`
- `src/aegisvm-host/PerformanceProfileService.cs`
- `src/aegisvm-host/MvpVmManager.cs`
- `src/aegisvm-hv/QemuBackendAdapter.cs`
- `src/aegisvm-ui/MainWindow.xaml`
- `src/aegisvm-ui/MainWindow.xaml.cs`
- `docs/specs/mvp-vm-profile.schema.json`
- `docs/specs/performance-profile.schema.json`
- `docs/specs/performance-diagnostics.schema.json`

## Built-In Profiles

| Profile | Purpose | Disk cache | Acceleration |
| --- | --- | --- | --- |
| Low Resource | Small labs and host-friendly testing | `writethrough` | `auto` |
| Balanced | Daily-use default | `writeback` | `auto` |
| Performance | Guest speed with host reserve | `writeback` | `whpx` |
| Developer / Test | Build/test workloads and repeatable disk behavior | `none` | `whpx` |

CPU and RAM recommendations are clamped to host headroom using:

- logical processor count.
- current available physical memory.
- reserve of roughly two logical processors for the host.
- recommended RAM cap of about 75% of currently available RAM.

## QEMU Argument Mapping

Acceleration:

```powershell
-machine q35,accel=whpx:tcg
-machine q35,accel=whpx
-machine q35,accel=tcg
```

Rules:

- `auto` prefers WHPX when available.
- `whpx` uses WHPX when available.
- fallback enabled allows `whpx:tcg` or `tcg`.
- fallback disabled turns missing WHPX into a launch-plan validation error.
- `tcg` is allowed but warns that it is slower.
- `native` is blocked because AegisVMCore is not a production QEMU acceleration path.

Disk cache:

```powershell
-drive ...,cache=writeback
-drive ...,cache=writethrough
-drive ...,cache=none
-drive ...,cache=unsafe
```

Rules:

- `writeback` is the balanced default.
- `writethrough` warns about lower performance but safer writes.
- `none` warns about host-disk-dependent behavior.
- `unsafe` warns about data-loss risk and should be used only for disposable VMs.

## UI Updates

- Performance profile selector in the profile editor.
- Profile summary explaining what the selected profile changes.
- Disk cache selector.
- Acceleration selector.
- TCG fallback toggle.
- Apply Profile button.
- Save Custom button.
- Check button for resource diagnostics.

## Warning Rules

- CPU count below 1 fails.
- CPU count above host logical processors fails.
- CPU count above recommended host reserve warns.
- RAM below 512 MB fails.
- RAM above available physical memory fails.
- RAM above recommended host headroom warns.
- `unsafe` disk cache warns strongly because of data-loss risk.
- `writethrough` warns about performance.
- `none` warns about host-disk-dependent behavior.
- `tcg` warns about speed.
- native acceleration fails diagnostics.
- disabled TCG fallback warns because WHPX failures become hard launch failures.

## Testing Checklist

- Build with `dotnet build AegisVM.slnx -m:1 -v:minimal`.
- Select a VM and verify all four profiles appear.
- Apply Low Resource and verify CPU/RAM/cache/acceleration update and persist.
- Apply Balanced and verify `writeback` + `auto`.
- Apply Performance and verify `writeback` + `whpx`.
- Apply Developer / Test and verify `none` + `whpx`.
- Edit CPU/RAM/cache/acceleration manually and click Save Custom.
- Click Check and confirm diagnostics explain CPU, RAM, cache, and acceleration state.
- Generate a QEMU preview and confirm `-machine q35,accel=...` matches the selected acceleration/fallback behavior.
- Generate a QEMU preview and confirm disk `cache=...` matches the selected disk cache mode.
- Try an excessive CPU/RAM value and confirm diagnostics warn or fail clearly.
- Try `Unsafe` cache and confirm diagnostics warn about data-loss risk.

## Known Limitations

- Host memory is sampled at the time diagnostics run; another process can consume RAM later.
- CPU recommendations are conservative heuristics, not scheduler guarantees.
- No live tuning is attempted. The VM must be stopped before performance settings change.
- RAM ballooning remains research only.
- CPU affinity exists in the backend but is not exposed in this simplified Beta UI.
- Disk cache behavior depends on QEMU, Windows storage, and disk type.

## Next Task

Beta Task 5 should focus on dashboard observability: compact resource summaries, boot duration, uptime, last crash, backend process state, and clearer “what changed recently” status without adding new VM execution features.
