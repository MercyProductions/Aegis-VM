using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using AegisVM.Core;
using AegisVM.Core.Serialization;

namespace AegisVM.Backends;

public sealed class QemuBackendAdapter : IBackendAdapter
{
    private const int DefaultBootTimeoutSeconds = 45;

    private readonly BackendWorkspace _workspace;
    private readonly Dictionary<Guid, QemuRuntime> _runtimes = [];
    private readonly List<VmLogEntry> _logs = [];
    private readonly object _gate = new();

    public QemuBackendAdapter(BackendWorkspace workspace)
    {
        _workspace = workspace;
    }

    public string Id => "qemu";
    public string DisplayName => "QEMU backend";

    public event EventHandler<VmEvent>? EventEmitted;
    public event EventHandler<VmLogEntry>? LogEmitted;

    public async Task<BackendHealth> ValidateEnvironment(CancellationToken cancellationToken = default)
    {
        _workspace.EnsureCreated();

        var qemuPath = DetectExecutable("AEGISVM_QEMU_PATH", "qemu-system-x86_64.exe", GetCommonQemuSystemPaths());
        var qemuImgPath = DetectExecutable("AEGISVM_QEMU_IMG_PATH", "qemu-img.exe", GetCommonQemuImgPaths());
        var firmwarePath = DetectFirmware(qemuPath);
        var version = File.Exists(qemuPath)
            ? await ReadExecutableVersionAsync(qemuPath!, cancellationToken)
            : string.Empty;
        var whpxEnabled = await IsWindowsFeatureEnabledAsync("HypervisorPlatform", cancellationToken);
        var hyperVEnabled = await IsWindowsFeatureEnabledAsync("Microsoft-Hyper-V-All", cancellationToken);
        var configuredQemuPath = Environment.GetEnvironmentVariable("AEGISVM_QEMU_PATH");
        var configuredQemuImgPath = Environment.GetEnvironmentVariable("AEGISVM_QEMU_IMG_PATH");

        var health = new BackendHealth
        {
            BackendId = Id,
            BackendName = DisplayName,
            BackendVersion = version,
            QemuPath = qemuPath,
            QemuImgPath = qemuImgPath,
            FirmwarePath = firmwarePath,
            WhpxAvailable = whpxEnabled,
            HyperVFeatureEnabled = hyperVEnabled
        };

        health.Capabilities.Add(new BackendCapability
        {
            Name = "qemu-system-x86_64",
            IsAvailable = File.Exists(qemuPath),
            Detail = qemuPath ?? "Not found"
        });
        health.Capabilities.Add(new BackendCapability
        {
            Name = "QEMU version",
            IsAvailable = !string.IsNullOrWhiteSpace(version),
            Detail = string.IsNullOrWhiteSpace(version) ? "Unknown" : version
        });
        health.Capabilities.Add(new BackendCapability
        {
            Name = "qemu-img",
            IsAvailable = File.Exists(qemuImgPath),
            Detail = qemuImgPath ?? "Not found"
        });
        health.Capabilities.Add(new BackendCapability
        {
            Name = "UEFI firmware",
            IsAvailable = File.Exists(firmwarePath),
            Detail = firmwarePath ?? "Not found"
        });
        health.Capabilities.Add(new BackendCapability
        {
            Name = "NAT networking",
            IsAvailable = File.Exists(qemuPath),
            Detail = "QEMU user-mode networking"
        });
        health.Capabilities.Add(new BackendCapability
        {
            Name = "WHPX acceleration",
            IsAvailable = whpxEnabled,
            Detail = whpxEnabled ? "Windows Hypervisor Platform is enabled." : "Windows Hypervisor Platform is not enabled."
        });

        if (!File.Exists(qemuPath))
        {
            health.State = BackendHealthState.MissingDependency;
            health.StatusMessage = "QEMU is not installed or qemu-system-x86_64.exe is not discoverable.";
            health.Warnings.Add("Install QEMU for Windows or set AEGISVM_QEMU_PATH to qemu-system-x86_64.exe.");
            if (!string.IsNullOrWhiteSpace(configuredQemuPath))
            {
                health.Warnings.Add($"AEGISVM_QEMU_PATH is set but invalid: {configuredQemuPath}");
            }

            return health;
        }

        if (!string.IsNullOrWhiteSpace(configuredQemuPath) && !File.Exists(configuredQemuPath))
        {
            health.Warnings.Add($"AEGISVM_QEMU_PATH is set but invalid; using detected QEMU path instead: {qemuPath}");
        }

        if (!File.Exists(qemuImgPath))
        {
            health.State = BackendHealthState.Warning;
            health.StatusMessage = "QEMU runtime is available, but qemu-img.exe is missing. Disk creation will be disabled.";
            health.Warnings.Add("Install qemu-img.exe or set AEGISVM_QEMU_IMG_PATH.");
            if (!string.IsNullOrWhiteSpace(configuredQemuImgPath))
            {
                health.Warnings.Add($"AEGISVM_QEMU_IMG_PATH is set but invalid: {configuredQemuImgPath}");
            }

            return health;
        }

        if (!string.IsNullOrWhiteSpace(configuredQemuImgPath) && !File.Exists(configuredQemuImgPath))
        {
            health.Warnings.Add($"AEGISVM_QEMU_IMG_PATH is set but invalid; using detected qemu-img path instead: {qemuImgPath}");
        }

        if (!File.Exists(firmwarePath))
        {
            health.State = BackendHealthState.Warning;
            health.StatusMessage = "QEMU is available, but UEFI firmware was not found. UEFI VMs may not boot.";
            health.Warnings.Add("Install an edk2/OVMF firmware image or place edk2-x86_64-code.fd in the QEMU share directory.");
            return health;
        }

        health.State = BackendHealthState.Ready;
        health.StatusMessage = "QEMU backend is ready.";
        health.PerformanceScore = (whpxEnabled ? 90 : 55) + (File.Exists(firmwarePath) ? 5 : 0);
        if (string.IsNullOrWhiteSpace(version))
        {
            health.Warnings.Add("QEMU version could not be read with --version.");
        }

        await Task.CompletedTask;
        return health;
    }

    public async Task<BackendLaunchPlan> BuildLaunchPlan(VmProfile profile, CancellationToken cancellationToken = default)
    {
        var health = await ValidateEnvironment(cancellationToken);
        _workspace.EnsureCreated(profile.Id);

        var runtimeDirectory = _workspace.GetVmRuntimeDirectory(profile.Id);
        var diskDirectory = _workspace.GetVmDiskDirectory(profile.Id);
        var configDirectory = _workspace.GetVmConfigDirectory(profile.Id);
        var logPath = Path.Combine(runtimeDirectory, "qemu.log");
        var monitorPort = GetMonitorPort(profile.Id);
        var qemuPath = health.QemuPath ?? string.Empty;

        var plan = new BackendLaunchPlan
        {
            VmId = profile.Id,
            BackendId = Id,
            ExecutablePath = qemuPath,
            WorkingDirectory = runtimeDirectory,
            RuntimeDirectory = runtimeDirectory,
            DiskDirectory = diskDirectory,
            ConfigDirectory = configDirectory,
            LogPath = logPath,
            FirmwarePath = health.FirmwarePath,
            MonitorPort = monitorPort
        };

        if (!File.Exists(qemuPath))
        {
            plan.ValidationErrors.Add("qemu-system-x86_64.exe was not found.");
        }

        if (profile.Hardware.CpuCount < 1)
        {
            plan.ValidationErrors.Add("CPU count must be at least 1.");
        }

        if (profile.Hardware.MemoryMb < 512)
        {
            plan.ValidationErrors.Add("Memory must be at least 512 MB.");
        }

        if (!string.IsNullOrWhiteSpace(profile.IsoPath) && !File.Exists(profile.IsoPath))
        {
            plan.ValidationErrors.Add($"ISO path does not exist: {profile.IsoPath}");
        }

        if (!IsTcpPortAvailable(monitorPort))
        {
            plan.ValidationErrors.Add($"QEMU monitor port {monitorPort} is already in use.");
        }

        if (HasActiveLock(profile.Id, out var lockedPid))
        {
            plan.ValidationErrors.Add($"A QEMU lock file says this VM is already running under process {lockedPid}. Use diagnostics before starting again.");
        }

        plan.Arguments.AddRange([
            "-name", SanitizeName(profile.Name),
            "-machine", $"q35,accel={BuildAcceleration(profile, health, plan)}",
            "-smp", profile.Hardware.CpuCount.ToString(),
            "-m", profile.Hardware.MemoryMb.ToString(),
            "-rtc", "base=localtime",
            "-monitor", $"tcp:127.0.0.1:{monitorPort},server,nowait",
            "-serial", $"file:{Path.Combine(runtimeDirectory, "serial.log")}"
        ]);

        switch (profile.ConsoleMode)
        {
            case ConsoleDisplayMode.ExternalFullscreen:
                plan.Arguments.Add("-full-screen");
                break;
            case ConsoleDisplayMode.HeadlessLogsOnly:
                plan.Arguments.AddRange(["-display", "none"]);
                break;
        }

        if (profile.Hardware.EnableUefi || profile.Hardware.FirmwareMode == FirmwareMode.Uefi)
        {
            if (File.Exists(health.FirmwarePath))
            {
                plan.Arguments.AddRange(["-bios", health.FirmwarePath!]);
            }
            else
            {
                plan.Warnings.Add("UEFI is enabled, but no OVMF/edk2 firmware image was detected.");
            }
        }

        AddDiskArguments(profile, plan);

        if (!string.IsNullOrWhiteSpace(profile.IsoPath))
        {
            plan.Arguments.AddRange(["-cdrom", profile.IsoPath]);
        }
        plan.Arguments.AddRange(["-boot", $"order={BuildBootOrder(profile)}"]);

        AddNetworkArguments(profile, plan);
        AddGpuArguments(profile, plan);
        AddPerformanceWarnings(profile, plan);

        ValidateSafeLaunchPlan(plan);

        return plan;
    }

    public async Task<BackendResult<BackendRuntimeInfo>> Start(VmProfile profile, CancellationToken cancellationToken = default)
    {
        lock (_gate)
        {
            if (_runtimes.TryGetValue(profile.Id, out var existing) && existing.Process is { HasExited: false })
            {
                return BackendResult<BackendRuntimeInfo>.Ok(existing.ToInfo(), "VM is already running.");
            }

            if (_runtimes.TryGetValue(profile.Id, out var stale) && stale.Process is { HasExited: true })
            {
                _runtimes.Remove(profile.Id);
                stale.Process.Dispose();
                Log(LogLevel.Warning, profile.Id, "qemu.recovery", "Recovered stale runtime state from a previous exited QEMU process.");
            }
        }

        CleanupStaleLockFile(profile.Id);

        var plan = await BuildLaunchPlan(profile, cancellationToken);
        await WriteLaunchPlanAsync(profile, plan, cancellationToken);

        if (!plan.IsValid)
        {
            var message = plan.ValidationErrors.Count == 0
                ? "Launch plan is invalid."
                : string.Join(" ", plan.ValidationErrors);
            Log(LogLevel.Error, profile.Id, "qemu.launch", message);
            Emit(profile.Id, "backend", "qemu.launch.invalid", message);
            return BackendResult<BackendRuntimeInfo>.Fail(message);
        }

        Directory.CreateDirectory(plan.WorkingDirectory);
        if (File.Exists(plan.LogPath))
        {
            File.Delete(plan.LogPath);
        }

        var startInfo = new ProcessStartInfo
        {
            FileName = plan.ExecutablePath,
            WorkingDirectory = plan.WorkingDirectory,
            UseShellExecute = false,
            RedirectStandardError = true,
            RedirectStandardOutput = true,
            CreateNoWindow = false
        };

        foreach (var argument in plan.Arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        var runtime = new QemuRuntime(profile, plan)
        {
            State = VmPowerState.Starting,
            BootProgress = "Launching QEMU process"
        };

        var process = new Process
        {
            StartInfo = startInfo,
            EnableRaisingEvents = true
        };
        process.OutputDataReceived += (_, args) => CaptureProcessLine(runtime, args.Data, LogLevel.Info);
        process.ErrorDataReceived += (_, args) => CaptureProcessLine(runtime, args.Data, IsErrorLine(args.Data) ? LogLevel.Error : LogLevel.Warning);
        process.Exited += (_, _) => HandleProcessExit(runtime);
        runtime.Process = process;

        lock (_gate)
        {
            _runtimes[profile.Id] = runtime;
        }

        try
        {
            if (!process.Start())
            {
                lock (_gate)
                {
                    _runtimes.Remove(profile.Id);
                }

                return BackendResult<BackendRuntimeInfo>.Fail("QEMU process did not start.");
            }

            WriteLockFile(runtime);
            ApplyCpuAffinity(profile, process);
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();

            await Task.Delay(300, cancellationToken);
            if (process.HasExited)
            {
                var message = runtime.CrashReport?.Message ?? $"QEMU exited during startup with code {process.ExitCode}.";
                runtime.State = VmPowerState.Crashed;
                runtime.BootProgress = "QEMU exited during startup";
                Log(LogLevel.Error, profile.Id, "qemu.process", message);
                Emit(profile.Id, "crash", "qemu.start.failed", message);
                return BackendResult<BackendRuntimeInfo>.Fail(message);
            }

            runtime.State = VmPowerState.Starting;
            runtime.BootProgress = "QEMU process started; observing early boot";
            Log(LogLevel.Info, profile.Id, "qemu.process", $"Started QEMU process {process.Id}.");
            Emit(profile.Id, "lifecycle", "vm.starting", $"QEMU process {process.Id} started.");
            return BackendResult<BackendRuntimeInfo>.Ok(runtime.ToInfo(), "QEMU VM started.");
        }
        catch (Exception ex)
        {
            runtime.State = VmPowerState.Crashed;
            runtime.BootProgress = "QEMU start failed";
            runtime.CrashReport = new BackendCrashReport
            {
                VmId = profile.Id,
                Kind = BackendCrashKind.StartFailed,
                Message = ex.Message
            };

            Log(LogLevel.Error, profile.Id, "qemu.process", $"QEMU start failed: {ex.Message}");
            lock (_gate)
            {
                _runtimes.Remove(profile.Id);
            }
            DeleteLockFile(profile.Id);

            return BackendResult<BackendRuntimeInfo>.Fail(ex.Message);
        }
    }

    public async Task<BackendResult> Stop(Guid vmId, CancellationToken cancellationToken = default)
    {
        return await Stop(vmId, TimeSpan.FromSeconds(20), cancellationToken);
    }

    public async Task<BackendResult> Stop(Guid vmId, TimeSpan shutdownTimeout, CancellationToken cancellationToken = default)
    {
        var runtime = GetRuntime(vmId);
        if (runtime?.Process is null || runtime.Process.HasExited)
        {
            return BackendResult.Ok("VM is already stopped.");
        }

        runtime.State = VmPowerState.Stopping;
        runtime.IntentionalStop = true;
        runtime.BootProgress = "Stopping QEMU";
        Emit(vmId, "lifecycle", "vm.stopping", "Stop requested.");

        await SendMonitorCommand(runtime, "system_powerdown", cancellationToken);
        if (!await WaitForExitAsync(runtime.Process, shutdownTimeout, cancellationToken))
        {
            await SendMonitorCommand(runtime, "quit", cancellationToken);
        }

        if (!await WaitForExitAsync(runtime.Process, TimeSpan.FromSeconds(3), cancellationToken))
        {
            runtime.Process.Kill(entireProcessTree: true);
            Log(LogLevel.Warning, vmId, "qemu.process", "QEMU did not exit cleanly; process was killed.");
        }

        runtime.State = VmPowerState.Stopped;
        runtime.BootProgress = "Stopped";
        DeleteLockFile(vmId);
        Emit(vmId, "lifecycle", "vm.stopped", "QEMU process stopped.");
        return BackendResult.Ok("VM stopped.");
    }

    public async Task<BackendResult> Restart(VmProfile profile, CancellationToken cancellationToken = default)
    {
        var runtime = GetRuntime(profile.Id);
        if (runtime?.Process is { HasExited: false })
        {
            await SendMonitorCommand(runtime, "system_reset", cancellationToken);
            Log(LogLevel.Info, profile.Id, "qemu.monitor", "Sent system_reset to QEMU.");
            return BackendResult.Ok("VM reset requested.");
        }

        var start = await Start(profile, cancellationToken);
        return start.Succeeded ? BackendResult.Ok(start.Message) : BackendResult.Fail(start.Message);
    }

    public async Task<BackendResult> Pause(Guid vmId, CancellationToken cancellationToken = default)
    {
        var runtime = GetRunningRuntime(vmId);
        if (runtime is null)
        {
            return BackendResult.Fail("VM is not running.");
        }

        await SendMonitorCommand(runtime, "stop", cancellationToken);
        runtime.State = VmPowerState.Paused;
        runtime.BootProgress = "Paused through QEMU monitor";
        Emit(vmId, "lifecycle", "vm.paused", "Pause requested through QEMU monitor.");
        return BackendResult.Ok("VM paused.");
    }

    public async Task<BackendResult> Resume(Guid vmId, CancellationToken cancellationToken = default)
    {
        var runtime = GetRuntime(vmId);
        if (runtime?.Process is null || runtime.Process.HasExited)
        {
            return BackendResult.Fail("VM is not running.");
        }

        await SendMonitorCommand(runtime, "cont", cancellationToken);
        runtime.State = VmPowerState.Running;
        runtime.BootProgress = "Running";
        Emit(vmId, "lifecycle", "vm.resumed", "Resume requested through QEMU monitor.");
        return BackendResult.Ok("VM resumed.");
    }

    public Task<BackendResult> AttachISO(Guid vmId, string? isoPath, CancellationToken cancellationToken = default)
    {
        if (!string.IsNullOrWhiteSpace(isoPath) && !File.Exists(isoPath))
        {
            return Task.FromResult(BackendResult.Fail($"ISO path does not exist: {isoPath}"));
        }

        Emit(vmId, "media", "iso.configured", string.IsNullOrWhiteSpace(isoPath) ? "ISO cleared." : $"ISO configured: {Path.GetFileName(isoPath)}.");
        return Task.FromResult(BackendResult.Ok("ISO metadata updated. Restart the VM to apply media changes."));
    }

    public Task<BackendResult> AttachDisk(Guid vmId, VirtualDiskDefinition disk, CancellationToken cancellationToken = default)
    {
        Emit(vmId, "storage", "disk.configured", $"Disk metadata configured: {disk.DisplayName}.");
        return Task.FromResult(BackendResult.Ok("Disk metadata updated. Restart the VM to apply disk changes."));
    }

    public async Task<BackendResult<VirtualDiskDefinition>> CreateDisk(VmProfile profile, VirtualDiskDefinition disk, CancellationToken cancellationToken = default)
    {
        var health = await ValidateEnvironment(cancellationToken);
        if (!File.Exists(health.QemuImgPath))
        {
            return BackendResult<VirtualDiskDefinition>.Fail("qemu-img.exe is required to create virtual disks.");
        }

        _workspace.EnsureCreated(profile.Id);
        if (string.IsNullOrWhiteSpace(disk.Path))
        {
            disk.Path = Path.Combine(_workspace.GetVmDiskDirectory(profile.Id), "system.qcow2");
        }

        Directory.CreateDirectory(Path.GetDirectoryName(disk.Path)!);
        if (File.Exists(disk.Path))
        {
            disk.SizeOnDiskBytes = new FileInfo(disk.Path).Length;
            return BackendResult<VirtualDiskDefinition>.Ok(disk, "Virtual disk already exists.");
        }

        var result = await RunQemuImgAsync(health.QemuImgPath!, ["create", "-f", ToQemuFormat(disk.Format), disk.Path, $"{disk.CapacityGb}G"], cancellationToken);
        if (!result.Succeeded)
        {
            Log(LogLevel.Error, profile.Id, "qemu-img", result.Message);
            return BackendResult<VirtualDiskDefinition>.Fail(result.Message);
        }

        disk.SizeOnDiskBytes = File.Exists(disk.Path) ? new FileInfo(disk.Path).Length : 0;
        Log(LogLevel.Info, profile.Id, "qemu-img", $"Created disk {disk.Path} ({disk.CapacityGb} GB).");
        Emit(profile.Id, "storage", "disk.created", $"{disk.DisplayName} created at {disk.Path}.");
        return BackendResult<VirtualDiskDefinition>.Ok(disk, "Virtual disk created.");
    }

    public async Task<BackendResult<VirtualDiskDefinition>> ResizeDisk(VmProfile profile, VirtualDiskDefinition disk, long newCapacityGb, CancellationToken cancellationToken = default)
    {
        if (IsVmRunning(profile.Id))
        {
            return BackendResult<VirtualDiskDefinition>.Fail("Stop the VM before resizing disks.");
        }

        if (newCapacityGb < disk.CapacityGb)
        {
            return BackendResult<VirtualDiskDefinition>.Fail("Shrinking disks is not supported by this safe resize operation.");
        }

        var health = await ValidateEnvironment(cancellationToken);
        if (!File.Exists(health.QemuImgPath))
        {
            return BackendResult<VirtualDiskDefinition>.Fail("qemu-img.exe is required to resize virtual disks.");
        }

        var result = await RunQemuImgAsync(health.QemuImgPath!, ["resize", disk.Path, $"{newCapacityGb}G"], cancellationToken);
        if (!result.Succeeded)
        {
            return BackendResult<VirtualDiskDefinition>.Fail(result.Message);
        }

        disk.CapacityGb = newCapacityGb;
        disk.SizeOnDiskBytes = File.Exists(disk.Path) ? new FileInfo(disk.Path).Length : 0;
        Log(LogLevel.Info, profile.Id, "qemu-img", $"Resized disk {disk.Path} to {newCapacityGb} GB.");
        return BackendResult<VirtualDiskDefinition>.Ok(disk, "Disk resized.");
    }

    public async Task<BackendResult<VirtualDiskDefinition>> CloneDisk(VmProfile profile, VirtualDiskDefinition disk, string targetPath, CancellationToken cancellationToken = default)
    {
        if (!File.Exists(disk.Path))
        {
            return BackendResult<VirtualDiskDefinition>.Fail("Source disk does not exist.");
        }

        var health = await ValidateEnvironment(cancellationToken);
        if (!File.Exists(health.QemuImgPath))
        {
            return BackendResult<VirtualDiskDefinition>.Fail("qemu-img.exe is required to clone virtual disks.");
        }

        Directory.CreateDirectory(Path.GetDirectoryName(targetPath)!);
        var result = await RunQemuImgAsync(health.QemuImgPath!, ["convert", "-O", ToQemuFormat(disk.Format), disk.Path, targetPath], cancellationToken);
        if (!result.Succeeded)
        {
            return BackendResult<VirtualDiskDefinition>.Fail(result.Message);
        }

        var clone = new VirtualDiskDefinition
        {
            DisplayName = $"{disk.DisplayName} Clone",
            Path = targetPath,
            CapacityGb = disk.CapacityGb,
            Format = disk.Format,
            Bus = disk.Bus,
            IsSparse = disk.IsSparse,
            IsAttached = false,
            SizeOnDiskBytes = File.Exists(targetPath) ? new FileInfo(targetPath).Length : 0,
            Notes = $"Cloned from {disk.Path}"
        };

        Log(LogLevel.Info, profile.Id, "qemu-img", $"Cloned disk {disk.Path} to {targetPath}.");
        return BackendResult<VirtualDiskDefinition>.Ok(clone, "Disk cloned.");
    }

    public async Task<BackendResult<VirtualDiskDefinition>> CompactDisk(VmProfile profile, VirtualDiskDefinition disk, CancellationToken cancellationToken = default)
    {
        if (IsVmRunning(profile.Id))
        {
            return BackendResult<VirtualDiskDefinition>.Fail("Stop the VM before compacting disks.");
        }

        if (!File.Exists(disk.Path))
        {
            return BackendResult<VirtualDiskDefinition>.Fail("Disk does not exist.");
        }

        var health = await ValidateEnvironment(cancellationToken);
        if (!File.Exists(health.QemuImgPath))
        {
            return BackendResult<VirtualDiskDefinition>.Fail("qemu-img.exe is required to compact virtual disks.");
        }

        var tempPath = Path.Combine(Path.GetDirectoryName(disk.Path)!, $"{Path.GetFileNameWithoutExtension(disk.Path)}.compact.tmp{Path.GetExtension(disk.Path)}");
        var backupPath = $"{disk.Path}.precompact.bak";
        var result = await RunQemuImgAsync(health.QemuImgPath!, ["convert", "-O", ToQemuFormat(disk.Format), "-c", disk.Path, tempPath], cancellationToken);
        if (!result.Succeeded)
        {
            return BackendResult<VirtualDiskDefinition>.Fail(result.Message);
        }

        if (File.Exists(backupPath))
        {
            File.Delete(backupPath);
        }

        File.Move(disk.Path, backupPath);
        File.Move(tempPath, disk.Path);
        disk.SizeOnDiskBytes = new FileInfo(disk.Path).Length;
        Log(LogLevel.Info, profile.Id, "qemu-img", $"Compacted disk {disk.Path}. Backup retained at {backupPath}.");
        return BackendResult<VirtualDiskDefinition>.Ok(disk, "Disk compacted. A precompact backup was retained next to the disk.");
    }

    public async Task<BackendResult<VmSnapshotDefinition>> CreateSnapshot(VmProfile profile, string name, string notes, CancellationToken cancellationToken = default)
    {
        if (IsVmRunning(profile.Id))
        {
            return BackendResult<VmSnapshotDefinition>.Fail("Stop the VM before creating a qcow2 snapshot. Live memory and unsaved guest state are not captured in Beta Task 2.");
        }

        var health = await ValidateEnvironment(cancellationToken);
        if (!File.Exists(health.QemuImgPath))
        {
            return BackendResult<VmSnapshotDefinition>.Fail("qemu-img.exe is required for qcow2 snapshots.");
        }

        var attachedDisks = profile.Disks.Where(item => item.IsAttached).ToList();
        if (attachedDisks.Count == 0)
        {
            return BackendResult<VmSnapshotDefinition>.Fail("No attached disks were available to snapshot.");
        }

        foreach (var disk in attachedDisks)
        {
            if (disk.Format != DiskFormat.Qcow2)
            {
                return BackendResult<VmSnapshotDefinition>.Fail($"Beta Task 2 supports real snapshots for qcow2 disks only. Disk '{disk.DisplayName}' is {disk.Format}.");
            }

            if (!File.Exists(disk.Path))
            {
                return BackendResult<VmSnapshotDefinition>.Fail($"Cannot snapshot missing disk: {disk.Path}");
            }

            var check = await CheckQcow2DiskAsync(health.QemuImgPath!, disk.Path, cancellationToken);
            if (!check.Succeeded)
            {
                return BackendResult<VmSnapshotDefinition>.Fail($"Disk integrity check failed before snapshot for '{disk.DisplayName}': {check.Message}");
            }
        }

        var internalName = $"aegis-{DateTimeOffset.UtcNow:yyyyMMddHHmmss}-{Guid.NewGuid():N}"[..38];
        var snapshot = new VmSnapshotDefinition
        {
            Name = string.IsNullOrWhiteSpace(name) ? $"Snapshot {DateTimeOffset.Now:yyyy-MM-dd HH-mm-ss}" : name,
            Notes = notes,
            Kind = "Qcow2Internal",
            SourceState = profile.State,
            Directory = Path.Combine(_workspace.GetVmRoot(profile.Id), "snapshots", DateTimeOffset.Now.ToString("yyyyMMdd-HHmmss")),
            BackendSnapshotId = internalName
        };

        Directory.CreateDirectory(snapshot.Directory);
        foreach (var disk in attachedDisks)
        {
            var create = await RunQemuImgAsync(health.QemuImgPath!, ["snapshot", "-c", internalName, disk.Path], cancellationToken);
            if (!create.Succeeded)
            {
                await TryDeleteInternalSnapshotsAsync(health.QemuImgPath!, snapshot.Disks, cancellationToken);
                return BackendResult<VmSnapshotDefinition>.Fail($"qemu-img could not create snapshot for '{disk.DisplayName}': {create.Message}");
            }

            var exists = await InternalSnapshotExistsAsync(health.QemuImgPath!, disk.Path, internalName, cancellationToken);
            if (!exists)
            {
                _ = await RunQemuImgAsync(health.QemuImgPath!, ["snapshot", "-d", internalName, disk.Path], cancellationToken);
                await TryDeleteInternalSnapshotsAsync(health.QemuImgPath!, snapshot.Disks, cancellationToken);
                return BackendResult<VmSnapshotDefinition>.Fail($"qemu-img did not list the created snapshot for '{disk.DisplayName}'.");
            }

            disk.SizeOnDiskBytes = new FileInfo(disk.Path).Length;
            snapshot.Disks.Add(new VmSnapshotDisk
            {
                DiskId = disk.Id,
                OriginalPath = disk.Path,
                SnapshotPath = disk.Path,
                SnapshotMode = "Qcow2Internal",
                BackendSnapshotId = internalName,
                CapacityGb = disk.CapacityGb,
                Format = disk.Format,
                SizeOnDiskBytes = disk.SizeOnDiskBytes,
                IntegrityStatus = "Verified"
            });
        }

        snapshot.StorageBytes = snapshot.Disks.Sum(disk => disk.SizeOnDiskBytes);
        snapshot.LastVerifiedAt = DateTimeOffset.UtcNow;
        snapshot.LastIntegrityStatus = "Verified";

        await File.WriteAllTextAsync(
            Path.Combine(snapshot.Directory, "snapshot.json"),
            JsonSerializer.Serialize(snapshot, AegisJson.Options),
            cancellationToken);

        Log(LogLevel.Info, profile.Id, "snapshot", $"Created qcow2 snapshot '{snapshot.Name}' ({internalName}).");
        Emit(profile.Id, "snapshot", "snapshot.created", $"Created qcow2 snapshot '{snapshot.Name}'.");
        return BackendResult<VmSnapshotDefinition>.Ok(snapshot, "qcow2 snapshot created. VM memory state is not captured.");
    }

    public async Task<BackendResult> RestoreSnapshot(VmProfile profile, VmSnapshotDefinition snapshot, CancellationToken cancellationToken = default)
    {
        if (IsVmRunning(profile.Id))
        {
            return BackendResult.Fail("Stop the VM before restoring a snapshot. Restoring while running can corrupt attached disks.");
        }

        if (snapshot.State != SnapshotState.Ready)
        {
            return BackendResult.Fail("Only ready snapshots can be restored.");
        }

        if (!IsQcow2InternalSnapshot(snapshot))
        {
            return RestoreDiskCopySnapshot(profile, snapshot);
        }

        var health = await ValidateEnvironment(cancellationToken);
        if (!File.Exists(health.QemuImgPath))
        {
            return BackendResult.Fail("qemu-img.exe is required to restore qcow2 snapshots.");
        }

        var safetySnapshots = new List<VmSnapshotDisk>();
        foreach (var diskSnapshot in snapshot.Disks)
        {
            var disk = profile.Disks.FirstOrDefault(item => item.Id == diskSnapshot.DiskId);
            if (disk is null)
            {
                return BackendResult.Fail($"Snapshot references a disk that is no longer attached: {diskSnapshot.DiskId}");
            }

            if (disk.Format != DiskFormat.Qcow2 || !File.Exists(disk.Path))
            {
                return BackendResult.Fail($"Disk '{disk.DisplayName}' must be an existing qcow2 disk before restore.");
            }

            if (!await InternalSnapshotExistsAsync(health.QemuImgPath!, disk.Path, diskSnapshot.BackendSnapshotId, cancellationToken))
            {
                return BackendResult.Fail($"Snapshot '{snapshot.Name}' is missing from disk '{disk.DisplayName}'.");
            }

            var check = await CheckQcow2DiskAsync(health.QemuImgPath!, disk.Path, cancellationToken);
            if (!check.Succeeded)
            {
                return BackendResult.Fail($"Disk integrity check failed before restore for '{disk.DisplayName}': {check.Message}");
            }
        }

        try
        {
            foreach (var diskSnapshot in snapshot.Disks)
            {
                var disk = profile.Disks.First(item => item.Id == diskSnapshot.DiskId);
                var safetyName = $"aegis-restore-safety-{DateTimeOffset.UtcNow:yyyyMMddHHmmss}-{Guid.NewGuid():N}"[..48];
                var safety = await RunQemuImgAsync(health.QemuImgPath!, ["snapshot", "-c", safetyName, disk.Path], cancellationToken);
                if (!safety.Succeeded)
                {
                    throw new InvalidOperationException($"Could not create pre-restore safety snapshot for '{disk.DisplayName}': {safety.Message}");
                }

                safetySnapshots.Add(new VmSnapshotDisk
                {
                    DiskId = disk.Id,
                    OriginalPath = disk.Path,
                    SnapshotPath = disk.Path,
                    SnapshotMode = "Qcow2InternalSafety",
                    BackendSnapshotId = safetyName,
                    CapacityGb = disk.CapacityGb,
                    Format = disk.Format
                });
            }

            foreach (var diskSnapshot in snapshot.Disks)
            {
                var disk = profile.Disks.First(item => item.Id == diskSnapshot.DiskId);
                var restore = await RunQemuImgAsync(health.QemuImgPath!, ["snapshot", "-a", diskSnapshot.BackendSnapshotId, disk.Path], cancellationToken);
                if (!restore.Succeeded)
                {
                    throw new InvalidOperationException($"Restore failed for '{disk.DisplayName}': {restore.Message}");
                }

                var check = await CheckQcow2DiskAsync(health.QemuImgPath!, disk.Path, cancellationToken);
                if (!check.Succeeded)
                {
                    throw new InvalidOperationException($"Post-restore integrity check failed for '{disk.DisplayName}': {check.Message}");
                }

                disk.SizeOnDiskBytes = new FileInfo(disk.Path).Length;
            }
        }
        catch (Exception ex) when (ex is InvalidOperationException or IOException or UnauthorizedAccessException)
        {
            await TryRestoreSafetySnapshotsAsync(health.QemuImgPath!, safetySnapshots, cancellationToken);
            snapshot.RestoreFailureRecoveryPath = $"Automatic rollback to pre-restore safety snapshots was attempted. Safety ids: {string.Join(", ", safetySnapshots.Select(item => item.BackendSnapshotId))}";
            Log(LogLevel.Error, profile.Id, "snapshot", $"Restore failed for '{snapshot.Name}': {ex.Message}. {snapshot.RestoreFailureRecoveryPath}");
            return BackendResult.Fail($"Snapshot restore failed: {ex.Message}. {snapshot.RestoreFailureRecoveryPath}");
        }

        await TryDeleteInternalSnapshotsAsync(health.QemuImgPath!, safetySnapshots, cancellationToken);
        snapshot.LastVerifiedAt = DateTimeOffset.UtcNow;
        snapshot.LastIntegrityStatus = "Verified after restore";

        Log(LogLevel.Warning, profile.Id, "snapshot", $"Restored snapshot '{snapshot.Name}'.");
        Emit(profile.Id, "snapshot", "snapshot.restored", $"Restored snapshot '{snapshot.Name}'.");
        return BackendResult.Ok("qcow2 snapshot restored. Guest memory and unsaved runtime state were not restored.");
    }

    public async Task<BackendResult> DeleteSnapshot(VmProfile profile, VmSnapshotDefinition snapshot, CancellationToken cancellationToken = default)
    {
        if (IsVmRunning(profile.Id))
        {
            return BackendResult.Fail("Stop the VM before deleting snapshots.");
        }

        if (IsQcow2InternalSnapshot(snapshot))
        {
            var health = await ValidateEnvironment(cancellationToken);
            if (!File.Exists(health.QemuImgPath))
            {
                return BackendResult.Fail("qemu-img.exe is required to delete qcow2 snapshots.");
            }

            foreach (var diskSnapshot in snapshot.Disks)
            {
                var delete = await RunQemuImgAsync(health.QemuImgPath!, ["snapshot", "-d", diskSnapshot.BackendSnapshotId, diskSnapshot.OriginalPath], cancellationToken);
                if (!delete.Succeeded && await InternalSnapshotExistsAsync(health.QemuImgPath!, diskSnapshot.OriginalPath, diskSnapshot.BackendSnapshotId, cancellationToken))
                {
                    return BackendResult.Fail($"Could not delete snapshot from disk '{diskSnapshot.OriginalPath}': {delete.Message}");
                }
            }
        }

        if (!string.IsNullOrWhiteSpace(snapshot.Directory) && Directory.Exists(snapshot.Directory))
        {
            Directory.Delete(snapshot.Directory, recursive: true);
        }

        snapshot.State = SnapshotState.Deleted;
        Log(LogLevel.Warning, profile.Id, "snapshot", $"Deleted snapshot '{snapshot.Name}'.");
        Emit(profile.Id, "snapshot", "snapshot.deleted", $"Deleted snapshot '{snapshot.Name}'.");
        return BackendResult.Ok("Snapshot deleted.");
    }

    public async Task<BackendResult<VmSnapshotDefinition>> ValidateSnapshotIntegrity(VmProfile profile, VmSnapshotDefinition snapshot, CancellationToken cancellationToken = default)
    {
        if (snapshot.State != SnapshotState.Ready)
        {
            return BackendResult<VmSnapshotDefinition>.Fail("Only ready snapshots can be checked.");
        }

        if (!IsQcow2InternalSnapshot(snapshot))
        {
            foreach (var diskSnapshot in snapshot.Disks)
            {
                if (!File.Exists(diskSnapshot.SnapshotPath))
                {
                    snapshot.LastIntegrityStatus = $"Missing snapshot disk: {diskSnapshot.SnapshotPath}";
                    snapshot.State = SnapshotState.Broken;
                    return BackendResult<VmSnapshotDefinition>.Fail(snapshot.LastIntegrityStatus);
                }
            }

            snapshot.LastVerifiedAt = DateTimeOffset.UtcNow;
            snapshot.LastIntegrityStatus = "Verified disk-copy files";
            return BackendResult<VmSnapshotDefinition>.Ok(snapshot, "Snapshot disk-copy files exist.");
        }

        var health = await ValidateEnvironment(cancellationToken);
        if (!File.Exists(health.QemuImgPath))
        {
            return BackendResult<VmSnapshotDefinition>.Fail("qemu-img.exe is required to check qcow2 snapshots.");
        }

        foreach (var diskSnapshot in snapshot.Disks)
        {
            if (!File.Exists(diskSnapshot.OriginalPath))
            {
                snapshot.LastIntegrityStatus = $"Missing disk: {diskSnapshot.OriginalPath}";
                snapshot.State = SnapshotState.Broken;
                return BackendResult<VmSnapshotDefinition>.Fail(snapshot.LastIntegrityStatus);
            }

            if (!await InternalSnapshotExistsAsync(health.QemuImgPath!, diskSnapshot.OriginalPath, diskSnapshot.BackendSnapshotId, cancellationToken))
            {
                snapshot.LastIntegrityStatus = $"Missing internal snapshot '{diskSnapshot.BackendSnapshotId}' in {diskSnapshot.OriginalPath}";
                snapshot.State = SnapshotState.Broken;
                return BackendResult<VmSnapshotDefinition>.Fail(snapshot.LastIntegrityStatus);
            }

            var check = await CheckQcow2DiskAsync(health.QemuImgPath!, diskSnapshot.OriginalPath, cancellationToken);
            if (!check.Succeeded)
            {
                snapshot.LastIntegrityStatus = check.Message;
                return BackendResult<VmSnapshotDefinition>.Fail(check.Message);
            }

            diskSnapshot.IntegrityStatus = "Verified";
            diskSnapshot.SizeOnDiskBytes = new FileInfo(diskSnapshot.OriginalPath).Length;
        }

        snapshot.StorageBytes = snapshot.Disks.Sum(disk => disk.SizeOnDiskBytes);
        snapshot.LastVerifiedAt = DateTimeOffset.UtcNow;
        snapshot.LastIntegrityStatus = "Verified";
        return BackendResult<VmSnapshotDefinition>.Ok(snapshot, "Snapshot integrity verified.");
    }

    public async Task<BackendResult> SendCtrlAltDelete(Guid vmId, CancellationToken cancellationToken = default)
    {
        var runtime = GetRunningRuntime(vmId);
        if (runtime is null)
        {
            return BackendResult.Fail("VM is not running.");
        }

        return await SendMonitorCommand(runtime, "sendkey ctrl-alt-delete", cancellationToken)
            ? BackendResult.Ok("Sent Ctrl+Alt+Del.")
            : BackendResult.Fail("Could not send Ctrl+Alt+Del because the QEMU monitor connection failed.");
    }

    public Task<VmMetrics> QueryMetrics(Guid vmId, CancellationToken cancellationToken = default)
    {
        var runtime = GetRuntime(vmId);
        if (runtime?.Process is null)
        {
            return Task.FromResult(new VmMetrics { VmId = vmId, State = VmPowerState.Stopped });
        }

        if (runtime.Process.HasExited)
        {
            return Task.FromResult(new VmMetrics { VmId = vmId, State = runtime.State });
        }

        var now = DateTimeOffset.UtcNow;
        if (runtime.State == VmPowerState.Starting && now - runtime.StartedAt > runtime.BootTimeout)
        {
            runtime.State = VmPowerState.Running;
            runtime.BootTimeoutDetected = true;
            runtime.BootProgress = "QEMU is still running after the boot observation timeout. Check the external display or serial log for guest boot progress.";
            if (!runtime.BootTimeoutReported)
            {
                runtime.BootTimeoutReported = true;
                Log(LogLevel.Warning, vmId, "qemu.boot", runtime.BootProgress);
                Emit(vmId, "diagnostics", "qemu.boot.timeout", runtime.BootProgress);
            }
        }

        var cpuTime = runtime.Process.TotalProcessorTime;
        var elapsed = Math.Max(0.001, (now - runtime.LastMetricSample).TotalSeconds);
        var cpuDelta = (cpuTime - runtime.LastCpuTime).TotalSeconds;
        var cpuPercent = Math.Clamp(cpuDelta / elapsed / Environment.ProcessorCount * 100, 0, 100);
        runtime.LastMetricSample = now;
        runtime.LastCpuTime = cpuTime;

        var workingSetMb = runtime.Process.WorkingSet64 / 1024 / 1024;
        var memoryPercent = runtime.Profile.Hardware.MemoryMb <= 0
            ? 0
            : Math.Clamp((double)workingSetMb / runtime.Profile.Hardware.MemoryMb * 100, 0, 100);

        var diskBytes = runtime.Profile.Disks
            .Where(disk => File.Exists(disk.Path))
            .Sum(disk => new FileInfo(disk.Path).Length);
        var diskDelta = Math.Max(0, diskBytes - runtime.LastDiskBytes);
        runtime.LastDiskBytes = diskBytes;

        return Task.FromResult(new VmMetrics
        {
            VmId = vmId,
            State = runtime.State,
            CpuUsagePercent = Math.Round(cpuPercent, 1),
            MemoryUsagePercent = Math.Round(memoryPercent, 1),
            MemoryUsedMb = workingSetMb,
            DiskReadMbps = 0,
            DiskWriteMbps = Math.Round(diskDelta / 1024d / 1024d / elapsed, 1),
            NetworkRxMbps = 0,
            NetworkTxMbps = 0
        });
    }

    public BackendRuntimeInfo? GetRuntimeInfo(Guid vmId)
    {
        return GetRuntime(vmId)?.ToInfo();
    }

    public Task<IReadOnlyList<VmLogEntry>> CaptureLogs(Guid? vmId = null, CancellationToken cancellationToken = default)
    {
        lock (_gate)
        {
            var logs = _logs
                .Where(log => vmId is null || log.VmId == vmId)
                .OrderByDescending(log => log.Timestamp)
                .Take(500)
                .ToList();
            return Task.FromResult<IReadOnlyList<VmLogEntry>>(logs);
        }
    }

    public Task<BackendCrashReport> DetectCrash(Guid vmId, CancellationToken cancellationToken = default)
    {
        var runtime = GetRuntime(vmId);
        if (runtime is null)
        {
            return Task.FromResult(new BackendCrashReport { VmId = vmId });
        }

        if (runtime.CrashReport is not null)
        {
            return Task.FromResult(runtime.CrashReport);
        }

        if (runtime.Process is { HasExited: true } && !runtime.IntentionalStop && runtime.State is VmPowerState.Running or VmPowerState.Starting)
        {
            runtime.State = VmPowerState.Crashed;
            runtime.CrashReport = new BackendCrashReport
            {
                VmId = vmId,
                Kind = BackendCrashKind.ProcessExited,
                ExitCode = runtime.Process.ExitCode,
                Message = $"QEMU exited unexpectedly with code {runtime.Process.ExitCode}.",
                LogTail = string.Join(Environment.NewLine, runtime.LogLines.TakeLast(30))
            };
        }

        return Task.FromResult(runtime.CrashReport ?? new BackendCrashReport { VmId = vmId });
    }

    public async Task<BackendDiagnosticsReport> Diagnose(VmProfile profile, CancellationToken cancellationToken = default)
    {
        _workspace.EnsureCreated(profile.Id);
        var runtime = GetRuntime(profile.Id);
        var runtimeInfo = runtime?.ToInfo();
        var lockPath = GetLockFilePath(profile.Id);
        var report = new BackendDiagnosticsReport
        {
            VmId = profile.Id,
            BackendId = Id,
            ObservedState = runtimeInfo?.State ?? profile.State,
            RuntimeDirectory = _workspace.GetVmRuntimeDirectory(profile.Id),
            LockFilePath = lockPath,
            ProcessId = runtimeInfo?.ProcessId,
            HasRunningProcess = runtimeInfo?.ProcessId is not null,
            BootTimeoutDetected = runtime?.BootTimeoutDetected == true
        };

        var health = await ValidateEnvironment(cancellationToken);
        if (health.State == BackendHealthState.MissingDependency)
        {
            AddDiagnostic(report, BackendDiagnosticSeverity.Error, "qemu.missing", health.StatusMessage, BackendRecoveryActionKind.ValidateBackend);
        }
        else if (health.State == BackendHealthState.Warning)
        {
            AddDiagnostic(report, BackendDiagnosticSeverity.Warning, "qemu.warning", health.StatusMessage, BackendRecoveryActionKind.ValidateBackend);
        }

        foreach (var warning in health.Warnings)
        {
            AddDiagnostic(report, BackendDiagnosticSeverity.Warning, "qemu.health.warning", warning, BackendRecoveryActionKind.ValidateBackend);
        }

        if (!string.IsNullOrWhiteSpace(profile.IsoPath) && !File.Exists(profile.IsoPath))
        {
            AddDiagnostic(report, BackendDiagnosticSeverity.Error, "vm.iso.missing", $"Configured ISO was not found: {profile.IsoPath}", BackendRecoveryActionKind.FixConfiguration);
        }

        foreach (var disk in profile.Disks.Where(item => item.IsAttached))
        {
            if (string.IsNullOrWhiteSpace(disk.Path))
            {
                AddDiagnostic(report, BackendDiagnosticSeverity.Error, "vm.disk.path.empty", $"Disk '{disk.DisplayName}' does not have a path.", BackendRecoveryActionKind.FixConfiguration);
                continue;
            }

            if (!File.Exists(disk.Path))
            {
                var severity = File.Exists(health.QemuImgPath) ? BackendDiagnosticSeverity.Warning : BackendDiagnosticSeverity.Error;
                var action = File.Exists(health.QemuImgPath) ? BackendRecoveryActionKind.Restart : BackendRecoveryActionKind.ValidateBackend;
                AddDiagnostic(report, severity, "vm.disk.missing", $"Disk file is missing and {(severity == BackendDiagnosticSeverity.Warning ? "will be created on start" : "cannot be created without qemu-img")}: {disk.Path}", action);
            }
        }

        if (File.Exists(lockPath))
        {
            if (TryReadLockFile(profile.Id, out var lockFile) && lockFile.ProcessId is { } pid)
            {
                if (IsProcessAlive(pid))
                {
                    report.ProcessId ??= pid;
                    report.HasRunningProcess = true;
                    AddDiagnostic(report, BackendDiagnosticSeverity.Warning, "qemu.lock.active", $"A QEMU lock file points to running process {pid}.", BackendRecoveryActionKind.ForceStop);
                }
                else
                {
                    report.HasStaleLock = true;
                    AddDiagnostic(report, BackendDiagnosticSeverity.Warning, "qemu.lock.stale", $"A stale QEMU lock file exists for process {pid}.", BackendRecoveryActionKind.CleanupStaleLock);
                }
            }
            else
            {
                report.HasStaleLock = true;
                AddDiagnostic(report, BackendDiagnosticSeverity.Warning, "qemu.lock.unreadable", "The QEMU lock file is unreadable or corrupt.", BackendRecoveryActionKind.CleanupStaleLock);
            }
        }

        var crash = await DetectCrash(profile.Id, cancellationToken);
        if (crash.HasCrashed)
        {
            report.ObservedState = VmPowerState.Crashed;
            AddDiagnostic(report, BackendDiagnosticSeverity.Error, "qemu.crashed", crash.Message, BackendRecoveryActionKind.ReviewLogs);
        }

        BackendLaunchPlan? plan = null;
        try
        {
            plan = await BuildLaunchPlan(profile, cancellationToken);
        }
        catch (Exception ex)
        {
            AddDiagnostic(report, BackendDiagnosticSeverity.Error, "qemu.plan.exception", $"Launch plan generation failed: {ex.Message}", BackendRecoveryActionKind.FixConfiguration);
        }

        if (plan is not null)
        {
            foreach (var error in plan.ValidationErrors)
            {
                var action = error.Contains("lock file", StringComparison.OrdinalIgnoreCase)
                    ? BackendRecoveryActionKind.ForceStop
                    : BackendRecoveryActionKind.FixConfiguration;
                AddDiagnostic(report, BackendDiagnosticSeverity.Error, "qemu.plan.invalid", error, action);
            }

            foreach (var warning in plan.Warnings)
            {
                AddDiagnostic(report, BackendDiagnosticSeverity.Warning, "qemu.plan.warning", warning, BackendRecoveryActionKind.ReviewLogs);
            }
        }

        if (runtime?.BootTimeoutDetected == true)
        {
            AddDiagnostic(report, BackendDiagnosticSeverity.Warning, "qemu.boot.timeout", runtime.BootProgress, BackendRecoveryActionKind.ReviewLogs);
        }

        if (report.Items.Count == 0)
        {
            AddDiagnostic(report, BackendDiagnosticSeverity.Info, "qemu.ok", "No QEMU lifecycle problems were detected.", BackendRecoveryActionKind.None);
        }

        return report;
    }

    public Task<BackendResult> ForceStop(Guid vmId, CancellationToken cancellationToken = default)
    {
        var runtime = GetRuntime(vmId);
        if (runtime?.Process is { HasExited: false } process)
        {
            runtime.IntentionalStop = true;
            runtime.State = VmPowerState.Stopping;
            try
            {
                process.Kill(entireProcessTree: true);
                runtime.State = VmPowerState.Stopped;
                runtime.BootProgress = "Force stopped";
                DeleteLockFile(vmId);
                Log(LogLevel.Warning, vmId, "qemu.recovery", $"Force stopped QEMU process {process.Id}.");
                Emit(vmId, "recovery", "qemu.force-stopped", $"Force stopped QEMU process {process.Id}.");
                return Task.FromResult(BackendResult.Ok("QEMU process was force stopped."));
            }
            catch (Exception ex)
            {
                return Task.FromResult(BackendResult.Fail($"Force stop failed: {ex.Message}"));
            }
        }

        if (TryReadLockFile(vmId, out var lockFile) && lockFile.ProcessId is { } pid && IsProcessAlive(pid))
        {
            try
            {
                var lockedProcess = Process.GetProcessById(pid);
                if (!IsLikelyQemuProcess(lockedProcess))
                {
                    return Task.FromResult(BackendResult.Fail($"Lock file process {pid} is not a QEMU process. Refusing to kill it."));
                }

                lockedProcess.Kill(entireProcessTree: true);
                DeleteLockFile(vmId);
                Log(LogLevel.Warning, vmId, "qemu.recovery", $"Force stopped locked QEMU process {pid}.");
                Emit(vmId, "recovery", "qemu.locked-process-killed", $"Force stopped locked QEMU process {pid}.");
                return Task.FromResult(BackendResult.Ok("Locked QEMU process was force stopped."));
            }
            catch (Exception ex)
            {
                return Task.FromResult(BackendResult.Fail($"Could not force stop locked process {pid}: {ex.Message}"));
            }
        }

        CleanupStaleLockFile(vmId);
        return Task.FromResult(BackendResult.Ok("No running QEMU process was found. Stale lock files were cleaned if present."));
    }

    public Task<BackendResult> CleanupStaleLock(Guid vmId, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(CleanupStaleLockFile(vmId)
            ? BackendResult.Ok("Removed stale QEMU lock file.")
            : BackendResult.Ok("No stale QEMU lock file was found."));
    }

    private void AddDiskArguments(VmProfile profile, BackendLaunchPlan plan)
    {
        var disks = profile.Disks.Where(disk => disk.IsAttached).ToList();
        if (disks.Count == 0)
        {
            plan.Warnings.Add("No virtual disk is configured. VM will boot from ISO only if one is attached.");
            return;
        }

        if (profile.Tuning.DiskCacheMode == DiskCacheMode.Unsafe)
        {
            plan.Warnings.Add("Unsafe disk cache can lose guest data if the host or QEMU crashes. Use only for disposable test VMs.");
        }
        else if (profile.Tuning.DiskCacheMode == DiskCacheMode.Writethrough)
        {
            plan.Warnings.Add("Writethrough disk cache improves write safety but may reduce disk performance.");
        }
        else if (profile.Tuning.DiskCacheMode == DiskCacheMode.None)
        {
            plan.Warnings.Add("Cache=none bypasses the host page cache where supported. Validate performance on the target disk.");
        }

        for (var index = 0; index < disks.Count; index++)
        {
            var disk = disks[index];
            if (!File.Exists(disk.Path))
            {
                plan.Warnings.Add($"Virtual disk does not exist yet and will be created before start: {disk.Path}");
            }

            var format = ToQemuFormat(disk.Format);
            var cache = ToQemuCache(profile.Tuning.DiskCacheMode);
            var controller = profile.Tuning.StorageController;
            switch (disk.Bus)
            {
                case DiskBus.Nvme:
                    plan.Arguments.AddRange([
                        "-drive", $"if=none,id=vdisk{index},file={disk.Path},format={format},cache={cache},discard=unmap",
                        "-device", $"nvme,drive=vdisk{index},serial=Aegis{profile.Id.ToString("N")[..8]}{index}"
                    ]);
                    break;
                case DiskBus.Sata:
                    plan.Arguments.AddRange([
                        "-drive", $"file={disk.Path},format={format},if=ide,index={index},media=disk,cache={cache}"
                    ]);
                    break;
                case DiskBus.VirtioBlock:
                    plan.Arguments.AddRange([
                        "-drive", $"file={disk.Path},format={format},if=virtio,cache={cache},discard=unmap"
                    ]);
                    plan.Warnings.Add("Virtio block usually requires guest drivers for Windows installers.");
                    break;
            }

            if (controller is StorageController.VirtioScsi)
            {
                plan.Warnings.Add("Virtio SCSI is represented as virtio block in Phase 4 QEMU launch generation.");
            }
        }
    }

    private static void AddNetworkArguments(VmProfile profile, BackendLaunchPlan plan)
    {
        var model = ToQemuNicModel(profile.Network.AdapterModel);
        var portForwards = new List<string>();
        var usedHostPorts = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var rule in profile.Network.PortForwards.Where(rule => rule.Enabled))
        {
            var validation = ValidateQemuPortForward(rule);
            if (validation is not null)
            {
                plan.ValidationErrors.Add(validation);
                continue;
            }

            var key = $"{NormalizeProtocol(rule.Protocol)}:{rule.HostAddress}:{rule.HostPort}";
            if (!usedHostPorts.Add(key))
            {
                plan.ValidationErrors.Add($"Duplicate port forwarding rule for {key}.");
                continue;
            }

            portForwards.Add(ToQemuHostForward(rule));
        }

        portForwards.AddRange(profile.Metadata
            .Where(item => item.Key.StartsWith("portForward.", StringComparison.OrdinalIgnoreCase))
            .Select(item => item.Value)
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Select(value => $"hostfwd={value}"));
        var hostForwards = portForwards.Count == 0 ? string.Empty : "," + string.Join(",", portForwards);

        switch (profile.NetworkMode)
        {
            case NetworkMode.Nat:
                plan.Arguments.AddRange(["-nic", $"user,model={model}{hostForwards}"]);
                if (!profile.Network.DhcpEnabled)
                {
                    plan.Warnings.Add("QEMU user-mode NAT always provides its own basic addressing behavior. Disabling DHCP is recorded in the profile but not enforced by QEMU user networking.");
                }

                if (!profile.Network.DnsEnabled)
                {
                    plan.Warnings.Add("DNS disabled is advisory in Beta Task 3; QEMU user-mode NAT may still provide DNS behavior.");
                }
                break;
            case NetworkMode.Disabled:
                plan.Arguments.AddRange(["-nic", "none"]);
                break;
            case NetworkMode.HostOnly:
                plan.ValidationErrors.Add("Host-only networking is modeled but not launchable yet. It requires future TAP/host adapter provisioning on Windows. Use NAT or Disabled.");
                break;
            case NetworkMode.Bridged:
                plan.ValidationErrors.Add("Bridged networking is modeled but not launchable yet. It requires future bridge/TAP adapter setup and explicit host adapter selection. Use NAT or Disabled.");
                break;
            case NetworkMode.Internal:
                plan.ValidationErrors.Add("Isolated lab networking is modeled but not launchable yet. It requires a future virtual switch/NAT service. Use NAT or Disabled.");
                break;
            default:
                plan.ValidationErrors.Add($"{profile.NetworkMode} is not supported by the QEMU backend in Beta Task 3.");
                break;
        }
    }

    private static string ToQemuHostForward(PortForwardRule rule)
    {
        var protocol = string.Equals(rule.Protocol, "udp", StringComparison.OrdinalIgnoreCase) ? "udp" : "tcp";
        var hostAddress = string.IsNullOrWhiteSpace(rule.HostAddress) ? "127.0.0.1" : rule.HostAddress;
        var guestAddress = string.IsNullOrWhiteSpace(rule.GuestAddress) ? "10.0.2.15" : rule.GuestAddress;
        return $"hostfwd={protocol}:{hostAddress}:{rule.HostPort}-{guestAddress}:{rule.GuestPort}";
    }

    private static string? ValidateQemuPortForward(PortForwardRule rule)
    {
        var protocol = string.IsNullOrWhiteSpace(rule.Protocol) ? string.Empty : rule.Protocol.Trim().ToLowerInvariant();
        if (protocol is not "tcp" and not "udp")
        {
            return $"Port forwarding rule '{rule.Name}' has unsupported protocol '{rule.Protocol}'.";
        }

        if (rule.HostPort < 1 || rule.HostPort > 65535 || rule.GuestPort < 1 || rule.GuestPort > 65535)
        {
            return $"Port forwarding rule '{rule.Name}' must use host and guest ports between 1 and 65535.";
        }

        if (!IPAddress.TryParse(rule.HostAddress, out var hostAddress) || hostAddress.AddressFamily != AddressFamily.InterNetwork)
        {
            return $"Port forwarding rule '{rule.Name}' must use an IPv4 host bind address: {rule.HostAddress}.";
        }

        if (!IPAddress.TryParse(rule.GuestAddress, out var guestAddress) || guestAddress.AddressFamily != AddressFamily.InterNetwork)
        {
            return $"Port forwarding rule '{rule.Name}' must use an IPv4 guest address: {rule.GuestAddress}.";
        }

        return null;
    }

    private static string NormalizeProtocol(string protocol)
    {
        return string.Equals(protocol, "udp", StringComparison.OrdinalIgnoreCase) ? "udp" : "tcp";
    }

    private static void AddGpuArguments(VmProfile profile, BackendLaunchPlan plan)
    {
        switch (profile.Tuning.GpuMode)
        {
            case GpuMode.Qxl:
                plan.Arguments.AddRange(["-vga", "qxl"]);
                break;
            case GpuMode.VirtioGpu:
                plan.Arguments.AddRange(["-device", "virtio-vga"]);
                break;
            case GpuMode.RamFb:
                plan.Arguments.AddRange(["-device", "ramfb"]);
                break;
            case GpuMode.PassthroughFuture:
                plan.Warnings.Add("GPU passthrough is a future capability and is not enabled for QEMU Phase 4.");
                break;
        }
    }

    private static void AddPerformanceWarnings(VmProfile profile, BackendLaunchPlan plan)
    {
        if (profile.Hardware.CpuCount > Environment.ProcessorCount)
        {
            plan.ValidationErrors.Add($"VM requests {profile.Hardware.CpuCount} vCPUs, but the host reports {Environment.ProcessorCount} logical processors.");
        }
        else if (profile.Hardware.CpuCount > Math.Max(1, Environment.ProcessorCount - 2))
        {
            plan.Warnings.Add("VM CPU allocation leaves little host CPU headroom. Consider Balanced if the desktop becomes sluggish.");
        }

        if (profile.Hardware.MemoryMb >= 16384)
        {
            plan.Warnings.Add("High RAM allocation can pressure the host if other apps are open. Use performance diagnostics before long sessions.");
        }
    }

    private async Task<bool> SendMonitorCommand(QemuRuntime runtime, string command, CancellationToken cancellationToken)
    {
        try
        {
            using var client = new TcpClient();
            await client.ConnectAsync("127.0.0.1", runtime.LaunchPlan.MonitorPort, cancellationToken);
            await using var stream = client.GetStream();
            var bytes = Encoding.ASCII.GetBytes(command + "\n");
            await stream.WriteAsync(bytes, cancellationToken);
            await stream.FlushAsync(cancellationToken);
            Log(LogLevel.Info, runtime.Profile.Id, "qemu.monitor", $"Sent monitor command: {command}.");
            return true;
        }
        catch (Exception ex)
        {
            Log(LogLevel.Warning, runtime.Profile.Id, "qemu.monitor", $"Monitor command '{command}' failed: {ex.Message}");
            return false;
        }
    }

    private async Task WriteLaunchPlanAsync(VmProfile profile, BackendLaunchPlan plan, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(plan.ConfigDirectory);
        await File.WriteAllTextAsync(
            Path.Combine(plan.ConfigDirectory, "launch-plan.json"),
            JsonSerializer.Serialize(plan, AegisJson.Options),
            cancellationToken);
        await File.WriteAllTextAsync(
            Path.Combine(plan.ConfigDirectory, "vm-profile.json"),
            JsonSerializer.Serialize(profile, AegisJson.Options),
            cancellationToken);
    }

    private void CaptureProcessLine(QemuRuntime runtime, string? line, LogLevel level)
    {
        if (string.IsNullOrWhiteSpace(line))
        {
            return;
        }

        runtime.LogLines.Add(line);
        File.AppendAllText(runtime.LaunchPlan.LogPath, line + Environment.NewLine);
        Log(level, runtime.Profile.Id, "qemu.process", line);

        if (IsErrorLine(line))
        {
            runtime.BootProgress = "QEMU reported an error";
        }
    }

    private void HandleProcessExit(QemuRuntime runtime)
    {
        var process = runtime.Process;
        var exitCode = process?.ExitCode;

        if (runtime.IntentionalStop)
        {
            runtime.State = VmPowerState.Stopped;
            runtime.BootProgress = "Stopped";
            DeleteLockFile(runtime.Profile.Id);
            Log(LogLevel.Info, runtime.Profile.Id, "qemu.process", $"QEMU exited with code {exitCode}.");
            return;
        }

        runtime.State = VmPowerState.Crashed;
        runtime.BootProgress = "QEMU exited unexpectedly";
        runtime.CrashReport = new BackendCrashReport
        {
            VmId = runtime.Profile.Id,
            Kind = BackendCrashKind.ProcessExited,
            ExitCode = exitCode,
            Message = $"QEMU exited unexpectedly with code {exitCode}.",
            LogTail = string.Join(Environment.NewLine, runtime.LogLines.TakeLast(30))
        };

        Log(LogLevel.Error, runtime.Profile.Id, "qemu.process", runtime.CrashReport.Message);
        Emit(runtime.Profile.Id, "crash", "qemu.process.exited", runtime.CrashReport.Message);
    }

    private QemuRuntime? GetRuntime(Guid vmId)
    {
        lock (_gate)
        {
            return _runtimes.GetValueOrDefault(vmId);
        }
    }

    private QemuRuntime? GetRunningRuntime(Guid vmId)
    {
        var runtime = GetRuntime(vmId);
        return runtime?.Process is { HasExited: false } ? runtime : null;
    }

    private bool IsVmRunning(Guid vmId) => GetRunningRuntime(vmId) is not null;

    private static bool IsQcow2InternalSnapshot(VmSnapshotDefinition snapshot)
    {
        return string.Equals(snapshot.Kind, "Qcow2Internal", StringComparison.OrdinalIgnoreCase);
    }

    private static BackendResult RestoreDiskCopySnapshot(VmProfile profile, VmSnapshotDefinition snapshot)
    {
        foreach (var diskSnapshot in snapshot.Disks)
        {
            if (!File.Exists(diskSnapshot.SnapshotPath))
            {
                return BackendResult.Fail($"Snapshot disk is missing: {diskSnapshot.SnapshotPath}");
            }
        }

        foreach (var diskSnapshot in snapshot.Disks)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(diskSnapshot.OriginalPath)!);
            var backupPath = $"{diskSnapshot.OriginalPath}.restore-backup-{DateTimeOffset.Now:yyyyMMddHHmmss}";
            if (File.Exists(diskSnapshot.OriginalPath))
            {
                File.Copy(diskSnapshot.OriginalPath, backupPath, overwrite: false);
            }

            File.Copy(diskSnapshot.SnapshotPath, diskSnapshot.OriginalPath, overwrite: true);
            var disk = profile.Disks.FirstOrDefault(item => item.Id == diskSnapshot.DiskId);
            if (disk is not null)
            {
                disk.SizeOnDiskBytes = new FileInfo(diskSnapshot.OriginalPath).Length;
            }
        }

        return BackendResult.Ok("Disk-copy snapshot restored. Restore backups were retained next to overwritten disks.");
    }

    private static async Task<BackendResult> CheckQcow2DiskAsync(string qemuImgPath, string diskPath, CancellationToken cancellationToken)
    {
        if (!File.Exists(diskPath))
        {
            return BackendResult.Fail($"Disk does not exist: {diskPath}");
        }

        return await RunQemuImgAsync(qemuImgPath, ["check", diskPath], cancellationToken);
    }

    private static async Task<bool> InternalSnapshotExistsAsync(string qemuImgPath, string diskPath, string snapshotId, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(snapshotId) || !File.Exists(diskPath))
        {
            return false;
        }

        var list = await RunQemuImgAsync(qemuImgPath, ["snapshot", "-l", diskPath], cancellationToken);
        return list.Succeeded && list.Message.Contains(snapshotId, StringComparison.OrdinalIgnoreCase);
    }

    private static async Task TryDeleteInternalSnapshotsAsync(string qemuImgPath, IEnumerable<VmSnapshotDisk> snapshots, CancellationToken cancellationToken)
    {
        foreach (var snapshot in snapshots)
        {
            if (string.IsNullOrWhiteSpace(snapshot.BackendSnapshotId) || !File.Exists(snapshot.OriginalPath))
            {
                continue;
            }

            _ = await RunQemuImgAsync(qemuImgPath, ["snapshot", "-d", snapshot.BackendSnapshotId, snapshot.OriginalPath], cancellationToken);
        }
    }

    private static async Task TryRestoreSafetySnapshotsAsync(string qemuImgPath, IEnumerable<VmSnapshotDisk> snapshots, CancellationToken cancellationToken)
    {
        foreach (var snapshot in snapshots)
        {
            if (string.IsNullOrWhiteSpace(snapshot.BackendSnapshotId) || !File.Exists(snapshot.OriginalPath))
            {
                continue;
            }

            _ = await RunQemuImgAsync(qemuImgPath, ["snapshot", "-a", snapshot.BackendSnapshotId, snapshot.OriginalPath], cancellationToken);
        }
    }

    private static async Task<BackendResult> RunQemuImgAsync(string executable, IReadOnlyList<string> arguments, CancellationToken cancellationToken)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = executable,
            UseShellExecute = false,
            RedirectStandardError = true,
            RedirectStandardOutput = true,
            CreateNoWindow = true
        };

        foreach (var argument in arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        using var process = Process.Start(startInfo);
        if (process is null)
        {
            return BackendResult.Fail("Failed to start qemu-img.exe.");
        }

        var stdout = await process.StandardOutput.ReadToEndAsync(cancellationToken);
        var stderr = await process.StandardError.ReadToEndAsync(cancellationToken);
        await process.WaitForExitAsync(cancellationToken);

        if (process.ExitCode != 0)
        {
            var message = string.IsNullOrWhiteSpace(stderr) ? stdout : stderr;
            return BackendResult.Fail($"qemu-img failed with exit code {process.ExitCode}: {message.Trim()}");
        }

        return BackendResult.Ok(string.IsNullOrWhiteSpace(stdout) ? "qemu-img completed." : stdout.Trim());
    }

    private static string ToQemuFormat(DiskFormat format)
    {
        return format switch
        {
            DiskFormat.Raw => "raw",
            DiskFormat.Vhdx => "vhdx",
            _ => "qcow2"
        };
    }

    private static string ToQemuCache(DiskCacheMode mode)
    {
        return mode switch
        {
            DiskCacheMode.Writethrough => "writethrough",
            DiskCacheMode.None => "none",
            DiskCacheMode.Unsafe => "unsafe",
            _ => "writeback"
        };
    }

    private static string ToQemuNicModel(NetworkAdapterModel model)
    {
        return model switch
        {
            NetworkAdapterModel.VirtioNet => "virtio-net-pci",
            NetworkAdapterModel.Rtl8139 => "rtl8139",
            NetworkAdapterModel.VmXnet3 => "vmxnet3",
            _ => "e1000"
        };
    }

    private static string BuildAcceleration(VmProfile profile, BackendHealth health, BackendLaunchPlan plan)
    {
        switch (profile.Backend.Acceleration)
        {
            case AccelerationMode.Tcg:
                plan.Warnings.Add("TCG acceleration is selected. It is compatible but significantly slower than WHPX.");
                return "tcg";
            case AccelerationMode.Whpx:
            case AccelerationMode.HyperV:
                if (health.WhpxAvailable)
                {
                    return profile.Backend.AllowTcgFallback ? "whpx:tcg" : "whpx";
                }

                if (profile.Backend.AllowTcgFallback)
                {
                    plan.Warnings.Add("WHPX was requested but is not available. Launch will fall back to TCG.");
                    return "tcg";
                }

                plan.ValidationErrors.Add("WHPX was requested, but Windows Hypervisor Platform is not available and TCG fallback is disabled.");
                return "whpx";
            case AccelerationMode.Native:
                plan.ValidationErrors.Add("Native AegisVMCore acceleration is experimental and cannot be used by the production QEMU backend.");
                return "whpx";
            default:
                if (health.WhpxAvailable)
                {
                    return profile.Backend.AllowTcgFallback ? "whpx:tcg" : "whpx";
                }

                if (profile.Backend.AllowTcgFallback)
                {
                    plan.Warnings.Add("WHPX is not available. Auto acceleration will use TCG, which is slower.");
                    return "tcg";
                }

                plan.ValidationErrors.Add("Auto acceleration could not find WHPX, and TCG fallback is disabled.");
                return "whpx";
        }
    }

    private static string BuildBootOrder(VmProfile profile)
    {
        var priority = profile.Tuning.BootPriority.Count == 0
            ? [BootDevice.CdRom, BootDevice.Disk, BootDevice.Network]
            : profile.Tuning.BootPriority;

        var chars = priority.Select(device => device switch
        {
            BootDevice.CdRom => "d",
            BootDevice.Network => "n",
            _ => "c"
        });

        return string.Concat(chars.Distinct());
    }

    private void ApplyCpuAffinity(VmProfile profile, Process process)
    {
        if (string.IsNullOrWhiteSpace(profile.Tuning.CpuAffinityMask))
        {
            return;
        }

        if (!OperatingSystem.IsWindows() && !OperatingSystem.IsLinux())
        {
            Log(LogLevel.Warning, profile.Id, "qemu.affinity", "CPU affinity is not supported on this host platform.");
            return;
        }

        try
        {
            var raw = profile.Tuning.CpuAffinityMask.StartsWith("0x", StringComparison.OrdinalIgnoreCase)
                ? Convert.ToInt64(profile.Tuning.CpuAffinityMask, 16)
                : Convert.ToInt64(profile.Tuning.CpuAffinityMask);
            process.ProcessorAffinity = new IntPtr(raw);
            Log(LogLevel.Info, profile.Id, "qemu.affinity", $"Applied CPU affinity mask {profile.Tuning.CpuAffinityMask}.");
        }
        catch (Exception ex)
        {
            Log(LogLevel.Warning, profile.Id, "qemu.affinity", $"Could not apply CPU affinity: {ex.Message}");
        }
    }

    private static bool IsTcpPortAvailable(int port)
    {
        try
        {
            var listener = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, port);
            listener.Start();
            listener.Stop();
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static async Task<bool> IsWindowsFeatureEnabledAsync(string featureName, CancellationToken cancellationToken)
    {
        try
        {
            var startInfo = new ProcessStartInfo
            {
                FileName = "dism.exe",
                Arguments = $"/Online /Get-FeatureInfo /FeatureName:{featureName}",
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };
            using var process = Process.Start(startInfo);
            if (process is null)
            {
                return false;
            }

            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(TimeSpan.FromSeconds(6));
            var output = await process.StandardOutput.ReadToEndAsync(timeout.Token);
            await process.WaitForExitAsync(timeout.Token);
            return output.Contains("State : Enabled", StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return false;
        }
    }

    private void Emit(Guid? vmId, string category, string name, string detail)
    {
        EventEmitted?.Invoke(this, new VmEvent
        {
            VmId = vmId,
            Category = category,
            Name = name,
            Detail = detail
        });
    }

    private void Log(LogLevel level, Guid? vmId, string source, string message)
    {
        var entry = new VmLogEntry
        {
            Level = level,
            VmId = vmId,
            Source = source,
            Message = message
        };

        lock (_gate)
        {
            _logs.Add(entry);
        }

        LogEmitted?.Invoke(this, entry);
    }

    private static void AddDiagnostic(
        BackendDiagnosticsReport report,
        BackendDiagnosticSeverity severity,
        string code,
        string message,
        BackendRecoveryActionKind action)
    {
        report.Items.Add(new BackendDiagnosticItem
        {
            Severity = severity,
            Code = code,
            Message = message,
            RecoveryAction = action
        });
    }

    private static string? DetectExecutable(string envVar, string executableName, IEnumerable<string> commonPaths)
    {
        var envPath = Environment.GetEnvironmentVariable(envVar);
        if (!string.IsNullOrWhiteSpace(envPath) && File.Exists(envPath))
        {
            return envPath;
        }

        foreach (var path in commonPaths)
        {
            if (File.Exists(path))
            {
                return path;
            }
        }

        var pathValue = Environment.GetEnvironmentVariable("PATH") ?? string.Empty;
        foreach (var dir in pathValue.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
        {
            var candidate = Path.Combine(dir.Trim(), executableName);
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        return null;
    }

    private static string? DetectFirmware(string? qemuPath)
    {
        var candidates = new List<string>();
        if (!string.IsNullOrWhiteSpace(qemuPath))
        {
            var qemuDir = Path.GetDirectoryName(qemuPath);
            if (!string.IsNullOrWhiteSpace(qemuDir))
            {
                candidates.Add(Path.Combine(qemuDir, "share", "edk2-x86_64-code.fd"));
                candidates.Add(Path.Combine(qemuDir, "share", "edk2-x86_64-secure-code.fd"));
                candidates.Add(Path.Combine(qemuDir, "share", "OVMF_CODE.fd"));
                candidates.Add(Path.Combine(Directory.GetParent(qemuDir)?.FullName ?? qemuDir, "share", "qemu", "edk2-x86_64-code.fd"));
            }
        }

        candidates.AddRange([
            @"C:\Program Files\qemu\share\edk2-x86_64-code.fd",
            @"C:\Program Files\qemu\share\edk2-x86_64-secure-code.fd",
            @"C:\Program Files\qemu\share\OVMF_CODE.fd",
            @"C:\Program Files\QEMU\share\edk2-x86_64-code.fd",
            @"C:\Program Files\QEMU\share\OVMF_CODE.fd"
        ]);

        return candidates.FirstOrDefault(File.Exists);
    }

    private static IEnumerable<string> GetCommonQemuSystemPaths()
    {
        yield return @"C:\Program Files\qemu\qemu-system-x86_64.exe";
        yield return @"C:\Program Files\QEMU\qemu-system-x86_64.exe";
        yield return @"C:\ProgramData\chocolatey\bin\qemu-system-x86_64.exe";
        yield return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), @"scoop\apps\qemu\current\qemu-system-x86_64.exe");
    }

    private static IEnumerable<string> GetCommonQemuImgPaths()
    {
        yield return @"C:\Program Files\qemu\qemu-img.exe";
        yield return @"C:\Program Files\QEMU\qemu-img.exe";
        yield return @"C:\ProgramData\chocolatey\bin\qemu-img.exe";
        yield return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), @"scoop\apps\qemu\current\qemu-img.exe");
    }

    private static int GetMonitorPort(Guid vmId)
    {
        var bytes = vmId.ToByteArray();
        var value = BitConverter.ToUInt16(bytes, 0);
        return 40000 + value % 15000;
    }

    private static TimeSpan GetBootTimeout(VmProfile profile)
    {
        if (profile.Metadata.TryGetValue("qemu.bootTimeoutSeconds", out var raw)
            && int.TryParse(raw, out var seconds)
            && seconds >= 10
            && seconds <= 600)
        {
            return TimeSpan.FromSeconds(seconds);
        }

        return TimeSpan.FromSeconds(DefaultBootTimeoutSeconds);
    }

    private static string SanitizeName(string name)
    {
        var cleaned = new string(name.Select(ch => char.IsLetterOrDigit(ch) || ch is '-' or '_' ? ch : '-').ToArray());
        return string.IsNullOrWhiteSpace(cleaned) ? "aegis-vm" : cleaned;
    }

    private static bool IsErrorLine(string? line)
    {
        if (string.IsNullOrWhiteSpace(line))
        {
            return false;
        }

        return line.Contains("error", StringComparison.OrdinalIgnoreCase)
            || line.Contains("failed", StringComparison.OrdinalIgnoreCase)
            || line.Contains("could not", StringComparison.OrdinalIgnoreCase)
            || line.Contains("invalid", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsUnsafeArgumentMessage(string value)
    {
        return value.Contains('\0') || value.Contains('\r') || value.Contains('\n');
    }

    private string GetLockFilePath(Guid vmId) => Path.Combine(_workspace.GetVmRuntimeDirectory(vmId), "qemu.lock.json");

    private void WriteLockFile(QemuRuntime runtime)
    {
        if (runtime.Process is null)
        {
            return;
        }

        try
        {
            Directory.CreateDirectory(runtime.LaunchPlan.RuntimeDirectory);
            var lockFile = new QemuLockFile
            {
                VmId = runtime.Profile.Id,
                ProcessId = runtime.Process.Id,
                ExecutablePath = runtime.LaunchPlan.ExecutablePath,
                MonitorPort = runtime.LaunchPlan.MonitorPort,
                CreatedAt = DateTimeOffset.UtcNow
            };

            File.WriteAllText(GetLockFilePath(runtime.Profile.Id), JsonSerializer.Serialize(lockFile, AegisJson.Options));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Log(LogLevel.Warning, runtime.Profile.Id, "qemu.recovery", $"Could not write QEMU lock file: {ex.Message}");
        }
    }

    private bool TryReadLockFile(Guid vmId, out QemuLockFile lockFile)
    {
        lockFile = new QemuLockFile();
        var path = GetLockFilePath(vmId);
        if (!File.Exists(path))
        {
            return false;
        }

        try
        {
            var decoded = JsonSerializer.Deserialize<QemuLockFile>(File.ReadAllText(path), AegisJson.Options);
            if (decoded is null || decoded.VmId != vmId)
            {
                return false;
            }

            lockFile = decoded;
            return true;
        }
        catch (JsonException)
        {
            return false;
        }
        catch (IOException)
        {
            return false;
        }
    }

    private bool CleanupStaleLockFile(Guid vmId)
    {
        var path = GetLockFilePath(vmId);
        if (!File.Exists(path))
        {
            return false;
        }

        if (TryReadLockFile(vmId, out var lockFile) && lockFile.ProcessId is { } pid && IsProcessAlive(pid))
        {
            return false;
        }

        try
        {
            File.Delete(path);
            Log(LogLevel.Info, vmId, "qemu.recovery", "Removed stale QEMU lock file.");
            return true;
        }
        catch (IOException ex)
        {
            Log(LogLevel.Warning, vmId, "qemu.recovery", $"Could not remove stale lock file: {ex.Message}");
            return false;
        }
        catch (UnauthorizedAccessException ex)
        {
            Log(LogLevel.Warning, vmId, "qemu.recovery", $"Could not remove stale lock file: {ex.Message}");
            return false;
        }
    }

    private void DeleteLockFile(Guid vmId)
    {
        var path = GetLockFilePath(vmId);
        if (!File.Exists(path))
        {
            return;
        }

        try
        {
            File.Delete(path);
        }
        catch (IOException ex)
        {
            Log(LogLevel.Warning, vmId, "qemu.recovery", $"Could not delete QEMU lock file: {ex.Message}");
        }
        catch (UnauthorizedAccessException ex)
        {
            Log(LogLevel.Warning, vmId, "qemu.recovery", $"Could not delete QEMU lock file: {ex.Message}");
        }
    }

    private bool HasActiveLock(Guid vmId, out int? processId)
    {
        processId = null;
        if (!TryReadLockFile(vmId, out var lockFile) || lockFile.ProcessId is not { } pid)
        {
            return false;
        }

        processId = pid;
        return IsProcessAlive(pid);
    }

    private static bool IsProcessAlive(int processId)
    {
        try
        {
            var process = Process.GetProcessById(processId);
            return !process.HasExited;
        }
        catch
        {
            return false;
        }
    }

    private static bool IsLikelyQemuProcess(Process process)
    {
        try
        {
            return process.ProcessName.Contains("qemu", StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return false;
        }
    }

    private static async Task<bool> WaitForExitAsync(Process process, TimeSpan timeout, CancellationToken cancellationToken)
    {
        var exitTask = process.WaitForExitAsync(cancellationToken);
        var timeoutTask = Task.Delay(timeout, cancellationToken);
        var completed = await Task.WhenAny(exitTask, timeoutTask);
        if (completed != exitTask)
        {
            return process.HasExited;
        }

        await exitTask;
        return true;
    }

    private static void ValidateSafeLaunchPlan(BackendLaunchPlan plan)
    {
        if (!string.IsNullOrWhiteSpace(plan.ExecutablePath))
        {
            var fileName = Path.GetFileName(plan.ExecutablePath);
            if (!string.Equals(fileName, "qemu-system-x86_64.exe", StringComparison.OrdinalIgnoreCase))
            {
                plan.ValidationErrors.Add("QEMU executable must be qemu-system-x86_64.exe.");
            }
        }

        foreach (var argument in plan.Arguments)
        {
            if (IsUnsafeArgumentMessage(argument))
            {
                plan.ValidationErrors.Add($"Unsafe launch argument contains a control character: {argument}");
            }
        }

        if (!Path.IsPathRooted(plan.RuntimeDirectory))
        {
            plan.ValidationErrors.Add("Runtime directory must be an absolute path.");
        }

        if (!Path.IsPathRooted(plan.ConfigDirectory))
        {
            plan.ValidationErrors.Add("Config directory must be an absolute path.");
        }
    }

    private static async Task<string> ReadExecutableVersionAsync(string executablePath, CancellationToken cancellationToken)
    {
        try
        {
            var startInfo = new ProcessStartInfo
            {
                FileName = executablePath,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };
            startInfo.ArgumentList.Add("--version");

            using var process = Process.Start(startInfo);
            if (process is null)
            {
                return string.Empty;
            }

            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(TimeSpan.FromSeconds(5));
            var stdout = await process.StandardOutput.ReadToEndAsync(timeout.Token);
            var stderr = await process.StandardError.ReadToEndAsync(timeout.Token);
            await process.WaitForExitAsync(timeout.Token);

            return (stdout + Environment.NewLine + stderr)
                .Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .FirstOrDefault() ?? string.Empty;
        }
        catch
        {
            return string.Empty;
        }
    }

    private sealed class QemuRuntime
    {
        public QemuRuntime(VmProfile profile, BackendLaunchPlan launchPlan)
        {
            Profile = profile;
            LaunchPlan = launchPlan;
            BootTimeout = GetBootTimeout(profile);
            LastMetricSample = DateTimeOffset.UtcNow;
        }

        public VmProfile Profile { get; }
        public BackendLaunchPlan LaunchPlan { get; }
        public Process? Process { get; set; }
        public VmPowerState State { get; set; } = VmPowerState.Stopped;
        public string BootProgress { get; set; } = "Stopped";
        public bool IntentionalStop { get; set; }
        public BackendCrashReport? CrashReport { get; set; }
        public List<string> LogLines { get; } = [];
        public DateTimeOffset StartedAt { get; } = DateTimeOffset.UtcNow;
        public TimeSpan BootTimeout { get; }
        public bool BootTimeoutDetected { get; set; }
        public bool BootTimeoutReported { get; set; }
        public TimeSpan LastCpuTime { get; set; }
        public DateTimeOffset LastMetricSample { get; set; }
        public long LastDiskBytes { get; set; }

        public BackendRuntimeInfo ToInfo() => new()
        {
            VmId = Profile.Id,
            ProcessId = Process?.HasExited == false ? Process.Id : null,
            State = State,
            BootProgress = BootProgress,
            RuntimeDirectory = LaunchPlan.RuntimeDirectory,
            LogPath = LaunchPlan.LogPath,
            LaunchPlan = LaunchPlan
        };
    }

    private sealed class QemuLockFile
    {
        public Guid VmId { get; set; }
        public int? ProcessId { get; set; }
        public string ExecutablePath { get; set; } = string.Empty;
        public int MonitorPort { get; set; }
        public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    }
}
