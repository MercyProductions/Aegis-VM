# Phase 2: QEMU Backend Adapter

Phase 2 connects the Phase 1 VM manager to a real virtualization backend without building a custom hypervisor yet. QEMU is the first adapter because it can boot real VMs as an external process while Aegis keeps ownership of profiles, lifecycle, launch planning, logs, telemetry, runtime folders, disk metadata, and backend abstraction.

## Backend Architecture

The desktop app still talks through the app-facing `IVirtualizationBackend` bridge. The real backend-specific contract is now `IBackendAdapter`.

```text
WPF Desktop
  -> AegisPlatformController
    -> IVirtualizationBackend
      -> AdapterVirtualizationBackend
        -> IBackendAdapter
          -> QemuBackendAdapter
```

This keeps QEMU replaceable. A future WHP, Hyper-V, remote host, or custom AegisVMCore backend can implement the same adapter contract.

## IBackendAdapter

Location:

```text
src/aegisvm-hv/IBackendAdapter.cs
```

Methods:

```csharp
ValidateEnvironment()
BuildLaunchPlan()
Start()
Stop()
Restart()
Pause()
Resume()
AttachISO()
AttachDisk()
CreateDisk()
QueryMetrics()
CaptureLogs()
DetectCrash()
```

## QEMU Detection

The adapter detects:

- `qemu-system-x86_64.exe`
- `qemu-img.exe`
- edk2/OVMF UEFI firmware

Detection order:

1. Environment variables:
   - `AEGISVM_QEMU_PATH`
   - `AEGISVM_QEMU_IMG_PATH`
2. Common install paths:
   - `C:\Program Files\qemu`
   - `C:\Program Files\QEMU`
   - Chocolatey and Scoop locations
3. `PATH`

If QEMU is missing, the app still opens and shows a backend health warning.

## Runtime Layout

Aegis creates per-VM folders under:

```text
%LOCALAPPDATA%\AegisVM
```

Layout:

```text
AegisVM/
  profiles/
    {vm-id}.aegisvm.json
  vms/
    {vm-id}/
      config/
        vm-profile.json
        launch-plan.json
      disks/
        system.qcow2
  runtime/
    {vm-id}/
      qemu.log
      serial.log
  logs/
    aegisvm-yyyyMMdd.jsonl
```

## Launch Plan

The launch plan is generated before every start and displayed in the UI.

Current launch features:

- CPU allocation through `-smp`
- RAM allocation through `-m`
- Q35 machine model
- WHPX acceleration with TCG fallback through `q35,accel=whpx:tcg`
- UEFI boot using detected edk2/OVMF firmware
- ISO boot through `-cdrom` and boot order
- disk boot using `qcow2`
- basic NAT networking through QEMU user networking
- QEMU HMP monitor on a per-VM local TCP port
- serial output captured to `serial.log`
- stdout/stderr captured into structured Aegis logs

Example shape:

```text
qemu-system-x86_64.exe
  -name Windows-11-Lab
  -machine q35,accel=whpx:tcg
  -smp 4
  -m 8192
  -rtc base=localtime
  -monitor tcp:127.0.0.1:PORT,server,nowait
  -serial file:runtime/serial.log
  -bios edk2-x86_64-code.fd
  -drive if=none,id=vdisk0,file=system.qcow2,format=qcow2,cache=writeback,discard=unmap
  -device nvme,drive=vdisk0,serial=Aegis...
  -cdrom installer.iso
  -boot order=d
  -nic user,model=e1000
```

## Disk Creation

The QEMU adapter creates disks with:

```text
qemu-img create -f qcow2 disk-path capacityG
```

The UI has a `Create Disk` action and start also attempts to create missing disks before launching the VM.

## VM Control

Implemented:

- Start: launches QEMU process.
- Stop: asks QEMU to power down, then quit, then kills as a last resort.
- Restart: sends `system_reset` if running, otherwise starts.
- Pause: sends QEMU monitor `stop`.
- Resume: sends QEMU monitor `cont`.
- Attach ISO/Disk: updates backend metadata; restart required for launch arguments to change.
- Query metrics: process CPU, working set RAM, rough disk growth activity.
- Capture logs: in-memory backend logs plus persisted structured logs.
- Detect crash: detects unexpected QEMU process exit and reports log tail.

## UI Changes

The UI now shows:

- selected backend
- backend status
- QEMU executable path
- qemu-img path
- UEFI firmware path
- VM boot/progress text
- error messages
- live backend logs
- CPU/RAM usage
- disk activity
- network mode
- launch arguments preview

## Safety

Launch plans are generated as structured argument lists using `ProcessStartInfo.ArgumentList`, not shell strings. The command preview is display-only.

The adapter validates:

- QEMU executable exists.
- qemu-img exists for disk creation.
- ISO path exists.
- CPU count and RAM are reasonable.
- firmware presence when UEFI is enabled.

## Current Limitations

- QEMU console is launched as a normal QEMU window, not embedded into the WPF console yet.
- Bridged, host-only, and internal networking fall back to QEMU user-mode NAT in Phase 2.
- Snapshots remain mocked/disabled for QEMU until a snapshot strategy is designed.
- Pause/resume uses the QEMU HMP monitor over a localhost TCP port.
- Disk metrics are approximate because QEMU does not expose detailed per-disk stats through this adapter yet.
- If QEMU is not installed, the platform builds and runs but cannot launch real VMs.

## Install QEMU

Install QEMU for Windows, then either put it on `PATH` or set:

```powershell
$env:AEGISVM_QEMU_PATH="C:\Program Files\qemu\qemu-system-x86_64.exe"
$env:AEGISVM_QEMU_IMG_PATH="C:\Program Files\qemu\qemu-img.exe"
```

Then run:

```powershell
dotnet run --project "src\aegisvm-ui\AegisVM.Desktop.csproj"
```

