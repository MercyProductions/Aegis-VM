using AegisVM.Backends;
using AegisVM.Core;

namespace AegisVM.Host;

public sealed class AegisPlatformController
{
    private readonly VmProfileStore _profileStore;
    private readonly AegisLogStore _logStore;
    private readonly VmProfileValidator _validator;
    private readonly HostDiagnosticsService _diagnosticsService;
    private readonly TemplateCatalogService _templateCatalog;
    private readonly VirtualNetworkStore _networkStore;
    private readonly MonitoringService _monitoring;
    private readonly RecoveryService _recovery;
    private readonly BackendBenchmarkService _benchmark;
    private readonly AutomationService _automation;
    private readonly ReleaseReadinessService _releaseReadiness;
    private readonly ProductizationService _productization;
    private readonly BackendMigrationService _backendMigration;
    private readonly PlatformConsolidationService _platformConsolidation;

    public AegisPlatformController(AegisPaths paths, IVirtualizationBackend backend)
    {
        Paths = paths;
        Backend = backend;
        _profileStore = new VmProfileStore(paths);
        _logStore = new AegisLogStore(paths);
        _validator = new VmProfileValidator(paths);
        _diagnosticsService = new HostDiagnosticsService(paths);
        _templateCatalog = new TemplateCatalogService(paths);
        _networkStore = new VirtualNetworkStore(paths);
        _monitoring = new MonitoringService();
        _recovery = new RecoveryService(paths);
        _benchmark = new BackendBenchmarkService();
        _automation = new AutomationService(paths);
        _releaseReadiness = new ReleaseReadinessService(paths);
        _productization = new ProductizationService(paths);
        _backendMigration = new BackendMigrationService(paths);
        _platformConsolidation = new PlatformConsolidationService(paths);

        Backend.EventEmitted += (_, evt) => EventEmitted?.Invoke(this, evt);
        Backend.LogEmitted += (_, entry) =>
        {
            _logStore.Append(entry);
            LogEmitted?.Invoke(this, entry);
        };
    }

    public AegisPaths Paths { get; }
    public IVirtualizationBackend Backend { get; }
    public IBackendAdapter? BackendAdapter => Backend is AdapterVirtualizationBackend adapterBackend ? adapterBackend.Adapter : null;

    public event EventHandler<VmEvent>? EventEmitted;
    public event EventHandler<VmLogEntry>? LogEmitted;

    public async Task<IReadOnlyList<VmProfile>> InitializeAsync(CancellationToken cancellationToken = default)
    {
        Paths.EnsureCreated();
        await _profileStore.EnsureSeedProfileAsync(cancellationToken);
        var profiles = await _profileStore.LoadAllAsync(cancellationToken);

        foreach (var profile in profiles)
        {
            await Backend.CreateVMAsync(profile, cancellationToken);
            await RunAutomationMaintenanceAsync(profile, cancellationToken);
            if (profile.Automation.AutoStart)
            {
                _ = StartAsync(profile, cancellationToken);
            }
        }

        return profiles;
    }

    public IReadOnlyList<VmLogEntry> LoadRecentLogs(int count = 400) => _logStore.ReadRecent(count);

    public Task<BackendHealth> ValidateBackendAsync(CancellationToken cancellationToken = default)
    {
        if (BackendAdapter is not null)
        {
            return BackendAdapter.ValidateEnvironment(cancellationToken);
        }

        return Task.FromResult(new BackendHealth
        {
            BackendId = Backend.Id,
            BackendName = Backend.DisplayName,
            State = BackendHealthState.Ready,
            StatusMessage = "Backend does not expose adapter-level health details."
        });
    }

    public async Task<BackendLaunchPlan?> BuildLaunchPlanAsync(VmProfile profile, CancellationToken cancellationToken = default)
    {
        if (BackendAdapter is null)
        {
            return null;
        }

        return await BackendAdapter.BuildLaunchPlan(profile, cancellationToken);
    }

    public async Task<IReadOnlyList<VmValidationIssue>> ValidateProfileAsync(VmProfile profile, CancellationToken cancellationToken = default)
    {
        var plan = await BuildLaunchPlanAsync(profile, cancellationToken);
        return _validator.Validate(profile, plan);
    }

    public async Task<DiagnosticReport> RunDiagnosticsAsync(CancellationToken cancellationToken = default)
    {
        var health = await ValidateBackendAsync(cancellationToken);
        return await _diagnosticsService.RunAsync(health, cancellationToken);
    }

    public IReadOnlyList<VmTemplateDefinition> LoadTemplates() => _templateCatalog.LoadTemplates();

    public Task SaveCustomTemplateAsync(VmTemplateDefinition template, CancellationToken cancellationToken = default)
    {
        return _templateCatalog.SaveCustomTemplateAsync(template, cancellationToken);
    }

    public VmProfile CreateProfileFromTemplate(VmTemplateDefinition template, string name, string? isoPath)
    {
        return _templateCatalog.CreateProfileFromTemplate(template, name, isoPath);
    }

    public Task<IReadOnlyList<VirtualNetworkDefinition>> LoadNetworksAsync(CancellationToken cancellationToken = default)
    {
        return _networkStore.LoadAsync(cancellationToken);
    }

    public Task SaveNetworksAsync(IReadOnlyList<VirtualNetworkDefinition> networks, CancellationToken cancellationToken = default)
    {
        return _networkStore.SaveAsync(networks, cancellationToken);
    }

    public async Task<BackendBenchmarkResult> RunBackendBenchmarkAsync(VmProfile? profile, CancellationToken cancellationToken = default)
    {
        var health = await ValidateBackendAsync(cancellationToken);
        return await _benchmark.RunAsync(BackendAdapter, health, profile, cancellationToken);
    }

    public Task<ConfigBackupInfo> BackupConfigAsync(VmProfile profile, string reason, CancellationToken cancellationToken = default)
    {
        return _recovery.BackupConfigAsync(profile, reason, cancellationToken);
    }

    public IReadOnlyList<ConfigBackupInfo> ListBackups(Guid vmId) => _recovery.ListBackups(vmId);

    public async Task<BackendResult> RestoreConfigBackupAsync(string path, CancellationToken cancellationToken = default)
    {
        var profile = await _recovery.RestoreBackupAsync(path, cancellationToken);
        if (profile is null)
        {
            return BackendResult.Fail("Backup could not be restored.");
        }

        await SaveProfileAsync(profile, cancellationToken);
        return BackendResult.Ok($"Restored config backup for {profile.Name}.");
    }

    public Task<string> ExportProfileAsync(VmProfile profile, CancellationToken cancellationToken = default)
    {
        return _automation.ExportProfileAsync(profile, cancellationToken);
    }

    public async Task<VmProfile?> ImportProfileAsync(string packagePath, CancellationToken cancellationToken = default)
    {
        var profile = await _automation.ImportProfileAsync(packagePath, cancellationToken);
        if (profile is not null)
        {
            await SaveProfileAsync(profile, cancellationToken);
        }

        return profile;
    }

    public IReadOnlyList<string> DescribeAutomation(VmProfile profile) => _automation.DescribeAutomation(profile);

    public ReleaseReadinessPlan CreateReleaseReadinessPlan() => _releaseReadiness.CreateDefaultPlan();

    public async Task<ReleaseReadinessReport> RunReleaseReadinessAsync(CancellationToken cancellationToken = default)
    {
        var health = await ValidateBackendAsync(cancellationToken);
        return await _releaseReadiness.RunReadinessCheckAsync(health, cancellationToken);
    }

    public ReleaseManifestValidation ValidateReleaseManifest(string manifestPath)
    {
        return _releaseReadiness.ValidateManifestFile(manifestPath);
    }

    public Task<SupportBundleResult> ExportSupportBundleAsync(string reason, CancellationToken cancellationToken = default)
    {
        return _releaseReadiness.CreateSupportBundleAsync(reason, cancellationToken);
    }

    public ProductizationPlan CreateProductizationPlan() => _productization.CreateDefaultPlan();

    public ProductizationValidationResult ValidateLicenseFile(string path)
    {
        return _productization.ValidateLicenseFile(path);
    }

    public ProductizationValidationResult ValidateFeatureFlagsFile(string path)
    {
        return _productization.ValidateFeatureFlagsFile(path);
    }

    public IReadOnlyList<FeatureFlagEvaluation> EvaluateFeatureFlags(ProductLicenseTier tier)
    {
        return _productization.EvaluateFeatureFlags(tier);
    }

    public SupportIssueDraft CreateSupportIssueDraft(SupportIssueCategory category, SupportSeverity severity)
    {
        return _productization.CreateSupportIssueDraft(category, severity);
    }

    public BackendMigrationPlan CreateBackendMigrationPlan() => _backendMigration.CreateDefaultPlan();

    public async Task<BackendMigrationReadinessReport> EvaluateBackendMigrationAsync(BackendOperatingMode mode, CancellationToken cancellationToken = default)
    {
        var health = await ValidateBackendAsync(cancellationToken);
        return _backendMigration.EvaluateMode(mode, health);
    }

    public BackendMigrationValidation ValidateBackendMigrationConfig(string path)
    {
        return _backendMigration.ValidateConfigFile(path);
    }

    public PlatformConsolidationPlan CreatePlatformConsolidationPlan() => _platformConsolidation.CreateDefaultPlan();

    public PlatformConsolidationReadinessReport EvaluatePlatformConsolidation()
    {
        return _platformConsolidation.EvaluateReadiness();
    }

    public PlatformConsolidationValidation ValidatePlatformConsolidationPolicy(string path)
    {
        return _platformConsolidation.ValidatePolicyFile(path);
    }

    public async Task<BackendResult<VirtualDiskDefinition>> CreateDiskAsync(VmProfile profile, CancellationToken cancellationToken = default)
    {
        if (BackendAdapter is null)
        {
            return BackendResult<VirtualDiskDefinition>.Fail("Current backend does not expose disk creation.");
        }

        var disk = profile.Disks.FirstOrDefault();
        if (disk is null)
        {
            return BackendResult<VirtualDiskDefinition>.Fail("VM has no disk metadata.");
        }

        var result = await BackendAdapter.CreateDisk(profile, disk, cancellationToken);
        if (result.Succeeded && result.Value is not null)
        {
            var index = profile.Disks.FindIndex(item => item.Id == result.Value.Id);
            if (index >= 0)
            {
                profile.Disks[index] = result.Value;
            }

            await _profileStore.SaveAsync(profile, cancellationToken);
        }

        return result;
    }

    public async Task<BackendResult<VirtualDiskDefinition>> ResizeDiskAsync(VmProfile profile, VirtualDiskDefinition disk, long newCapacityGb, CancellationToken cancellationToken = default)
    {
        if (BackendAdapter is null)
        {
            return BackendResult<VirtualDiskDefinition>.Fail("Current backend does not expose disk resize.");
        }

        var result = await BackendAdapter.ResizeDisk(profile, disk, newCapacityGb, cancellationToken);
        if (result.Succeeded)
        {
            await _profileStore.SaveAsync(profile, cancellationToken);
        }

        return result;
    }

    public async Task<BackendResult<VirtualDiskDefinition>> CloneDiskAsync(VmProfile profile, VirtualDiskDefinition disk, string targetPath, CancellationToken cancellationToken = default)
    {
        if (BackendAdapter is null)
        {
            return BackendResult<VirtualDiskDefinition>.Fail("Current backend does not expose disk cloning.");
        }

        var result = await BackendAdapter.CloneDisk(profile, disk, targetPath, cancellationToken);
        if (result.Succeeded && result.Value is not null)
        {
            profile.Disks.Add(result.Value);
            await _profileStore.SaveAsync(profile, cancellationToken);
        }

        return result;
    }

    public async Task<BackendResult<VirtualDiskDefinition>> CompactDiskAsync(VmProfile profile, VirtualDiskDefinition disk, CancellationToken cancellationToken = default)
    {
        if (BackendAdapter is null)
        {
            return BackendResult<VirtualDiskDefinition>.Fail("Current backend does not expose disk compaction.");
        }

        var result = await BackendAdapter.CompactDisk(profile, disk, cancellationToken);
        if (result.Succeeded)
        {
            await _profileStore.SaveAsync(profile, cancellationToken);
        }

        return result;
    }

    public async Task<BackendResult> DetachDiskAsync(VmProfile profile, VirtualDiskDefinition disk, CancellationToken cancellationToken = default)
    {
        disk.IsAttached = false;
        await _profileStore.SaveAsync(profile, cancellationToken);
        return BackendResult.Ok("Disk detached from launch profile. Disk file was not deleted.");
    }

    public async Task<BackendResult> AttachExistingDiskAsync(VmProfile profile, VirtualDiskDefinition disk, CancellationToken cancellationToken = default)
    {
        disk.IsAttached = true;
        await _profileStore.SaveAsync(profile, cancellationToken);
        return BackendAdapter is null
            ? BackendResult.Ok("Disk attached.")
            : await BackendAdapter.AttachDisk(profile.Id, disk, cancellationToken);
    }

    public Task<BackendCrashReport> DetectCrashAsync(VmProfile profile, CancellationToken cancellationToken = default)
    {
        if (BackendAdapter is not null)
        {
            return BackendAdapter.DetectCrash(profile.Id, cancellationToken);
        }

        return Task.FromResult(new BackendCrashReport { VmId = profile.Id });
    }

    public async Task SaveProfileAsync(VmProfile profile, CancellationToken cancellationToken = default)
    {
        await _recovery.BackupConfigAsync(profile, "Before profile save", cancellationToken);
        await _profileStore.SaveAsync(profile, cancellationToken);
        await Backend.CreateVMAsync(profile, cancellationToken);

        foreach (var disk in profile.Disks)
        {
            await Backend.AttachDiskAsync(profile.Id, disk, cancellationToken);
        }

        await Backend.AttachISOAsync(profile.Id, profile.IsoPath, cancellationToken);
    }

    public async Task DeleteProfileAsync(VmProfile profile, CancellationToken cancellationToken = default)
    {
        await Backend.DeleteVMAsync(profile.Id, cancellationToken);
        await _profileStore.DeleteAsync(profile.Id, cancellationToken);
    }

    public async Task<BackendResult> StartAsync(VmProfile profile, CancellationToken cancellationToken = default)
    {
        await _recovery.BackupConfigAsync(profile, "Before VM start", cancellationToken);
        var validation = await ValidateProfileAsync(profile, cancellationToken);
        var blocking = validation.Where(issue => issue.Severity == ValidationSeverity.Error).ToList();
        if (blocking.Count > 0)
        {
            profile.LastError = string.Join(" ", blocking.Select(issue => issue.Message));
            await _profileStore.SaveAsync(profile, cancellationToken);
            return BackendResult.Fail(profile.LastError);
        }

        var preStart = await RunOptionalCommandAsync(profile.Automation.PreStartCommand, "pre-start", cancellationToken);
        if (!preStart.Succeeded)
        {
            profile.LastError = preStart.Message;
            await _profileStore.SaveAsync(profile, cancellationToken);
            return preStart;
        }

        _monitoring.MarkStarted(profile);
        var result = await Backend.StartVMAsync(profile.Id, cancellationToken);
        await RefreshStateAsync(profile, cancellationToken);
        if (!result.Succeeded)
        {
            profile.LastError = result.Message;
            await _profileStore.SaveAsync(profile, cancellationToken);
        }

        return result;
    }

    public async Task<BackendResult> StopAsync(VmProfile profile, CancellationToken cancellationToken = default)
    {
        var result = await Backend.StopVMAsync(profile.Id, cancellationToken);
        _monitoring.MarkStopped(profile);
        var postStop = await RunOptionalCommandAsync(profile.Automation.PostStopCommand, "post-stop", cancellationToken);
        await RefreshStateAsync(profile, cancellationToken);
        return result.Succeeded ? postStop : result;
    }

    public async Task<BackendResult> PauseAsync(VmProfile profile, CancellationToken cancellationToken = default)
    {
        var result = await Backend.PauseVMAsync(profile.Id, cancellationToken);
        await RefreshStateAsync(profile, cancellationToken);
        return result;
    }

    public async Task<BackendResult> ResumeAsync(VmProfile profile, CancellationToken cancellationToken = default)
    {
        var result = await Backend.ResumeVMAsync(profile.Id, cancellationToken);
        await RefreshStateAsync(profile, cancellationToken);
        return result;
    }

    public async Task<BackendResult<VmSnapshotDefinition>> CreateSnapshotAsync(VmProfile profile, string name, string notes = "", CancellationToken cancellationToken = default)
    {
        BackendResult<VmSnapshotDefinition> result;
        if (BackendAdapter is not null)
        {
            result = await BackendAdapter.CreateSnapshot(profile, name, notes, cancellationToken);
        }
        else
        {
            result = await Backend.CreateSnapshotAsync(profile.Id, name, cancellationToken);
        }

        if (result.Succeeded && result.Value is not null && profile.Snapshots.All(snapshot => snapshot.Id != result.Value.Id))
        {
            profile.Snapshots.Add(result.Value);
            await _profileStore.SaveAsync(profile, cancellationToken);
        }

        return result;
    }

    public async Task<BackendResult> RestoreSnapshotAsync(VmProfile profile, VmSnapshotDefinition snapshot, CancellationToken cancellationToken = default)
    {
        if (profile.State is VmPowerState.Running or VmPowerState.Starting or VmPowerState.Stopping)
        {
            return BackendResult.Fail("Stop the VM before restoring a snapshot.");
        }

        var result = BackendAdapter is not null
            ? await BackendAdapter.RestoreSnapshot(profile, snapshot, cancellationToken)
            : await Backend.RestoreSnapshotAsync(profile.Id, snapshot.Id, cancellationToken);

        if (result.Succeeded)
        {
            await _profileStore.SaveAsync(profile, cancellationToken);
        }

        return result;
    }

    public async Task<BackendResult> RestoreLatestSnapshotAsync(VmProfile profile, CancellationToken cancellationToken = default)
    {
        var snapshot = profile.Snapshots.OrderByDescending(item => item.CreatedAt).FirstOrDefault();
        if (snapshot is null)
        {
            return BackendResult.Fail("No snapshot exists for this VM.");
        }

        return await RestoreSnapshotAsync(profile, snapshot, cancellationToken);
    }

    public async Task<BackendResult> DeleteSnapshotAsync(VmProfile profile, VmSnapshotDefinition snapshot, CancellationToken cancellationToken = default)
    {
        var result = BackendAdapter is not null
            ? await BackendAdapter.DeleteSnapshot(profile, snapshot, cancellationToken)
            : BackendResult.Ok("Snapshot metadata deleted.");

        if (result.Succeeded)
        {
            profile.Snapshots.Remove(snapshot);
            await _profileStore.SaveAsync(profile, cancellationToken);
        }

        return result;
    }

    public Task<BackendResult> SendCtrlAltDeleteAsync(VmProfile profile, CancellationToken cancellationToken = default)
    {
        return BackendAdapter is null
            ? Task.FromResult(BackendResult.Fail("Current backend does not expose console key injection."))
            : BackendAdapter.SendCtrlAltDelete(profile.Id, cancellationToken);
    }

    public Task<VmMetrics> GetMetricsAsync(VmProfile profile, CancellationToken cancellationToken = default)
    {
        return GetMetricsAndRecordAsync(profile, cancellationToken);
    }

    private async Task<VmMetrics> GetMetricsAndRecordAsync(VmProfile profile, CancellationToken cancellationToken)
    {
        var metrics = await Backend.GetMetricsAsync(profile.Id, cancellationToken);
        _monitoring.RecordSample(profile, metrics);
        if (metrics.State == VmPowerState.Crashed)
        {
            _monitoring.MarkCrashed(profile);
        }

        return metrics;
    }

    private async Task RefreshStateAsync(VmProfile profile, CancellationToken cancellationToken)
    {
        profile.State = await Backend.QueryStateAsync(profile.Id, cancellationToken);
        await _profileStore.SaveAsync(profile, cancellationToken);
    }

    private async Task RunAutomationMaintenanceAsync(VmProfile profile, CancellationToken cancellationToken)
    {
        if (profile.Automation.AutoCleanOldSnapshots && profile.Automation.SnapshotRetentionCount > 0)
        {
            var stale = profile.Snapshots
                .OrderByDescending(snapshot => snapshot.CreatedAt)
                .Skip(profile.Automation.SnapshotRetentionCount)
                .ToList();
            foreach (var snapshot in stale)
            {
                await DeleteSnapshotAsync(profile, snapshot, cancellationToken);
            }
        }

        if (profile.Automation.ScheduledSnapshotCadence == AutomationCadence.Disabled || profile.State != VmPowerState.Stopped)
        {
            return;
        }

        var key = "automation.lastScheduledSnapshot";
        var now = DateTimeOffset.UtcNow;
        var due = !profile.Metadata.TryGetValue(key, out var lastRaw)
            || !DateTimeOffset.TryParse(lastRaw, out var last)
            || now - last >= CadenceToInterval(profile.Automation.ScheduledSnapshotCadence);

        if (due)
        {
            var result = await CreateSnapshotAsync(profile, $"Scheduled {now:yyyy-MM-dd HH:mm:ss}", "Created by Phase 4 automation maintenance.", cancellationToken);
            if (result.Succeeded)
            {
                profile.Metadata[key] = now.ToString("O");
                await _profileStore.SaveAsync(profile, cancellationToken);
            }
        }
    }

    private static TimeSpan CadenceToInterval(AutomationCadence cadence) => cadence switch
    {
        AutomationCadence.Hourly => TimeSpan.FromHours(1),
        AutomationCadence.Daily => TimeSpan.FromDays(1),
        AutomationCadence.Weekly => TimeSpan.FromDays(7),
        _ => TimeSpan.MaxValue
    };

    private static async Task<BackendResult> RunOptionalCommandAsync(string command, string phase, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(command))
        {
            return BackendResult.Ok($"{phase} command not configured.");
        }

        try
        {
            var startInfo = new System.Diagnostics.ProcessStartInfo
            {
                FileName = "powershell.exe",
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };
            startInfo.ArgumentList.Add("-NoProfile");
            startInfo.ArgumentList.Add("-ExecutionPolicy");
            startInfo.ArgumentList.Add("Bypass");
            startInfo.ArgumentList.Add("-Command");
            startInfo.ArgumentList.Add(command);

            using var process = System.Diagnostics.Process.Start(startInfo);
            if (process is null)
            {
                return BackendResult.Fail($"Could not start {phase} command.");
            }

            await process.WaitForExitAsync(cancellationToken);
            if (process.ExitCode != 0)
            {
                var error = await process.StandardError.ReadToEndAsync(cancellationToken);
                return BackendResult.Fail($"{phase} command failed: {error}");
            }

            return BackendResult.Ok($"{phase} command completed.");
        }
        catch (Exception ex)
        {
            return BackendResult.Fail($"{phase} command failed: {ex.Message}");
        }
    }
}
