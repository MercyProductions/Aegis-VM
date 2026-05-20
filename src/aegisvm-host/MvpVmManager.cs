using System.IO.Compression;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Text.Json;
using AegisVM.Backends;
using AegisVM.Core;
using AegisVM.Core.Serialization;

namespace AegisVM.Host;

public sealed class MvpVmManager
{
    private readonly VmProfileStore _profileStore;
    private readonly AegisLogStore _logStore;
    private readonly IVirtualizationBackend _backend;
    private readonly QemuBackendAdapter _qemuAdapter;
    private readonly RecoveryService _recoveryService;
    private readonly ReleaseReadinessService _releaseReadinessService;
    private readonly VirtualNetworkStore _networkStore;
    private readonly PerformanceProfileService _performanceProfileService;
    private readonly TemplateCatalogService _templateCatalogService;
    private readonly MonitoringHistoryStore _monitoringStore;
    private readonly Dictionary<Guid, VmMetrics> _lastMetrics = [];
    private readonly AutomationService _automationService;
    private readonly ConfigMigrationService _configMigrationService;
    private readonly HashSet<Guid> _autoStartAttempted = [];

    public MvpVmManager(AegisPaths paths, IVirtualizationBackend backend)
    {
        Paths = paths;
        _backend = backend;
        _profileStore = new VmProfileStore(paths);
        _logStore = new AegisLogStore(paths);
        _qemuAdapter = new QemuBackendAdapter(new BackendWorkspace(paths.RootDirectory));
        _recoveryService = new RecoveryService(paths);
        _releaseReadinessService = new ReleaseReadinessService(paths);
        _networkStore = new VirtualNetworkStore(paths);
        _performanceProfileService = new PerformanceProfileService();
        _templateCatalogService = new TemplateCatalogService(paths);
        _monitoringStore = new MonitoringHistoryStore(paths);
        _automationService = new AutomationService(paths);
        _configMigrationService = new ConfigMigrationService(paths);

        _backend.EventEmitted += (_, evt) => ForwardBackendEvent(evt);
        _backend.LogEmitted += (_, entry) =>
        {
            _logStore.Append(entry);
            LogEmitted?.Invoke(this, entry);
        };
        _qemuAdapter.EventEmitted += (_, evt) => ForwardBackendEvent(evt);
        _qemuAdapter.LogEmitted += (_, entry) =>
        {
            _logStore.Append(entry);
            LogEmitted?.Invoke(this, entry);
        };
    }

    public AegisPaths Paths { get; }
    public string BackendName => _backend.DisplayName;
    public string AppVersion => Assembly.GetEntryAssembly()?.GetName().Version?.ToString()
        ?? Assembly.GetExecutingAssembly().GetName().Version?.ToString()
        ?? "0.17.0";

    public event EventHandler<VmEvent>? EventEmitted;
    public event EventHandler<VmLogEntry>? LogEmitted;

    public async Task<MvpAppSettings> LoadSettingsAsync(CancellationToken cancellationToken = default)
    {
        Paths.EnsureCreated();
        EnsureReleaseCandidateFolders();

        if (!File.Exists(Paths.SettingsPath))
        {
            var defaultSettings = new MvpAppSettings();
            NormalizeSettings(defaultSettings);
            StampInstallContext(defaultSettings);
            ApplySettingsEnvironment(defaultSettings);
            return defaultSettings;
        }

        try
        {
            await using var stream = File.OpenRead(Paths.SettingsPath);
            var settings = await JsonSerializer.DeserializeAsync<MvpAppSettings>(stream, AegisJson.Options, cancellationToken)
                ?? new MvpAppSettings();
            var migration = await _configMigrationService.MigrateSettingsAsync(settings, cancellationToken);
            NormalizeSettings(settings);
            StampInstallContext(settings);
            ApplySettingsEnvironment(settings);
            if (migration.Changed)
            {
                await WriteSettingsFileAsync(settings, cancellationToken);
                EmitManagerLog(
                    LogLevel.Info,
                    null,
                    $"Migrated settings schema from {migration.FromSchemaVersion} to {migration.ToSchemaVersion}.");
            }

            return settings;
        }
        catch (JsonException ex)
        {
            PreserveCorruptSettingsFile(ex.Message);
            var fallback = new MvpAppSettings();
            NormalizeSettings(fallback);
            StampInstallContext(fallback);
            ApplySettingsEnvironment(fallback);
            EmitManagerLog(LogLevel.Error, null, $"Settings file is invalid. A safe default configuration was loaded. {ex.Message}");
            return fallback;
        }
        catch (IOException ex)
        {
            EmitManagerLog(LogLevel.Error, null, $"Settings file could not be read. A safe default configuration was loaded. {ex.Message}");
            var fallback = new MvpAppSettings();
            NormalizeSettings(fallback);
            StampInstallContext(fallback);
            ApplySettingsEnvironment(fallback);
            return fallback;
        }
    }

    public async Task SaveSettingsAsync(MvpAppSettings settings, CancellationToken cancellationToken = default)
    {
        Paths.EnsureCreated();
        EnsureReleaseCandidateFolders();
        NormalizeSettings(settings);
        StampInstallContext(settings);
        ApplySettingsEnvironment(settings);

        await WriteSettingsFileAsync(settings, cancellationToken);
        EmitManagerLog(LogLevel.Info, null, "Saved MVP application settings.");
    }

    private async Task WriteSettingsFileAsync(MvpAppSettings settings, CancellationToken cancellationToken)
    {
        var tempPath = $"{Paths.SettingsPath}.tmp";
        await using var stream = File.Create(tempPath);
        await JsonSerializer.SerializeAsync(stream, settings, AegisJson.Options, cancellationToken);
        await stream.FlushAsync(cancellationToken);
        stream.Close();
        File.Move(tempPath, Paths.SettingsPath, overwrite: true);
    }

    public async Task<BackendHealth> ValidateQemuBackendAsync(MvpAppSettings settings, CancellationToken cancellationToken = default)
    {
        NormalizeSettings(settings);
        ApplySettingsEnvironment(settings);
        var health = await ValidateQemuBackendAsync(cancellationToken);
        settings.LastBackendCheckUtc = DateTimeOffset.UtcNow;
        settings.LastRepairCheckUtc = DateTimeOffset.UtcNow;
        return health;
    }

    public Task<ReleaseReadinessReport> RunReleaseReadinessAsync(BackendHealth? backendHealth = null, CancellationToken cancellationToken = default)
    {
        EnsureReleaseCandidateFolders();
        return _releaseReadinessService.RunReadinessCheckAsync(backendHealth, cancellationToken);
    }

    public async Task<string> ExportLogsAsync(Guid? vmId = null, CancellationToken cancellationToken = default)
    {
        Paths.EnsureCreated();
        var scope = vmId.HasValue ? $"vm-{vmId.Value:N}" : "all";
        var zipPath = Path.Combine(Paths.ExportDirectory, $"aegisvm-logs-{scope}-{DateTimeOffset.UtcNow:yyyyMMdd-HHmmss}.zip");
        var included = new List<string>();

        if (File.Exists(zipPath))
        {
            File.Delete(zipPath);
        }

        using (var archive = ZipFile.Open(zipPath, ZipArchiveMode.Create))
        {
            AddDirectoryToArchive(archive, Paths.LogDirectory, "logs", included, ["*.jsonl", "*.log", "*.txt"]);
            if (vmId.HasValue)
            {
                AddDirectoryToArchive(archive, Paths.GetVmLogDirectory(vmId.Value), $"vms/{vmId.Value:N}/logs", included, ["*.jsonl", "*.log", "*.txt"]);
                AddDirectoryToArchive(archive, Paths.GetVmRuntimeDirectory(vmId.Value), $"runtime/{vmId.Value:N}", included, ["*.log", "*.json", "*.txt"]);
            }

            var manifest = new
            {
                createdUtc = DateTimeOffset.UtcNow,
                appVersion = AppVersion,
                scope,
                note = "Log export excludes VM disk images, ISO files, and memory dumps.",
                includedFiles = included.OrderBy(path => path).ToArray()
            };
            var entry = archive.CreateEntry("log-export-manifest.json", CompressionLevel.Optimal);
            await using var manifestStream = entry.Open();
            await JsonSerializer.SerializeAsync(manifestStream, manifest, AegisJson.Options, cancellationToken);
        }

        EmitManagerLog(LogLevel.Info, vmId, $"Exported logs to '{zipPath}'.");
        return zipPath;
    }

    public async Task<string> ExportMetricsReportAsync(Guid? vmId = null, CancellationToken cancellationToken = default)
    {
        Paths.EnsureCreated();
        var scope = vmId.HasValue ? $"vm-{vmId.Value:N}" : "all";
        var reportPath = Path.Combine(Paths.ExportDirectory, $"aegisvm-metrics-{scope}-{DateTimeOffset.UtcNow:yyyyMMdd-HHmmss}.json");
        var profiles = await _profileStore.LoadAllAsync(cancellationToken);
        var scopedProfiles = vmId.HasValue
            ? profiles.Where(profile => profile.Id == vmId.Value).ToList()
            : profiles.ToList();
        var samples = _monitoringStore.ReadRecentMetrics(vmId, 5000)
            .OrderBy(sample => sample.Timestamp)
            .ToList();
        var report = new VmMetricsReport
        {
            AppVersion = AppVersion,
            Scope = scope,
            Samples = samples,
            DiagnosticsHistory = _monitoringStore.ReadDiagnosticsHistory(vmId, 500)
                .OrderBy(entry => entry.Timestamp)
                .ToList(),
            CrashHistory = _monitoringStore.ReadCrashHistory(vmId, 500)
                .OrderBy(entry => entry.Timestamp)
                .ToList(),
            Events = _monitoringStore.ReadRecentEvents(vmId, 1000)
                .OrderBy(evt => evt.Timestamp)
                .ToList()
        };

        foreach (var profile in scopedProfiles)
        {
            var profileSamples = samples.Where(sample => sample.VmId == profile.Id).ToList();
            report.Summaries.Add(BuildMetricsSummary(profile, profileSamples));
        }

        await File.WriteAllTextAsync(
            reportPath,
            JsonSerializer.Serialize(report, AegisJson.Options),
            cancellationToken);

        EmitManagerLog(LogLevel.Info, vmId, $"Exported metrics report to '{reportPath}'.");
        EmitManagerEvent(vmId, "diagnostics", "metrics.report.exported", $"Exported metrics report '{Path.GetFileName(reportPath)}'.");
        return reportPath;
    }

    public async Task<SupportBundleResult> ExportSupportBundleAsync(string reason, CancellationToken cancellationToken = default)
    {
        EnsureReleaseCandidateFolders();
        var result = await _releaseReadinessService.CreateSupportBundleAsync(reason, cancellationToken);
        EmitManagerLog(
            result.Success ? LogLevel.Info : LogLevel.Error,
            null,
            result.Success
                ? $"Created local support bundle '{result.Path}'."
                : $"Support bundle export failed: {result.Message}");
        return result;
    }

    public async Task<IReadOnlyList<VirtualNetworkDefinition>> LoadNetworkProfilesAsync(CancellationToken cancellationToken = default)
    {
        Paths.EnsureCreated();
        return await _networkStore.LoadAsync(cancellationToken);
    }

    public IReadOnlyList<PerformanceProfileDefinition> GetPerformanceProfiles(VmProfile? profile = null)
    {
        return _performanceProfileService.GetProfiles(profile?.OsType ?? OsType.Other);
    }

    public IReadOnlyList<VmTemplateDefinition> LoadTemplates()
    {
        return _templateCatalogService.LoadTemplates();
    }

    public async Task<BackendResult<VmTemplateDefinition>> ImportTemplateAsync(string sourcePath, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(sourcePath) || !File.Exists(sourcePath))
        {
            return BackendResult<VmTemplateDefinition>.Fail("Template file does not exist.");
        }

        try
        {
            var template = await _templateCatalogService.ImportTemplateAsync(sourcePath, cancellationToken);
            EmitManagerLog(LogLevel.Info, null, $"Imported template '{template.Name}'.");
            return BackendResult<VmTemplateDefinition>.Ok(template, $"Imported template '{template.Name}'.");
        }
        catch (Exception ex) when (ex is JsonException or IOException or InvalidOperationException or UnauthorizedAccessException)
        {
            return BackendResult<VmTemplateDefinition>.Fail($"Template import failed: {ex.Message}");
        }
    }

    public async Task<BackendResult> ExportTemplateAsync(VmTemplateDefinition template, string targetPath, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(targetPath))
        {
            return BackendResult.Fail("Choose a target file for template export.");
        }

        try
        {
            await _templateCatalogService.ExportTemplateAsync(template, targetPath, cancellationToken);
            EmitManagerLog(LogLevel.Info, null, $"Exported template '{template.Name}' to '{targetPath}'.");
            return BackendResult.Ok($"Template exported to {targetPath}");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
        {
            return BackendResult.Fail($"Template export failed: {ex.Message}");
        }
    }

    public async Task<BackendResult<VmTemplateDefinition>> SaveVmAsTemplateAsync(
        VmProfile profile,
        string templateName,
        string notes,
        CancellationToken cancellationToken = default)
    {
        var template = new VmTemplateDefinition
        {
            Id = $"custom-{SanitizeFileName(string.IsNullOrWhiteSpace(templateName) ? profile.Name : templateName).ToLowerInvariant().Replace(' ', '-')}",
            Name = string.IsNullOrWhiteSpace(templateName) ? $"{profile.Name} Template" : templateName.Trim(),
            OsType = profile.OsType,
            Preset = profile.Preset,
            CpuCount = profile.Hardware.CpuCount,
            MemoryMb = profile.Hardware.MemoryMb,
            DiskGb = Math.Max(1, profile.Disks.FirstOrDefault(disk => disk.IsAttached)?.CapacityGb ?? 64),
            FirmwareMode = profile.Hardware.FirmwareMode,
            StorageController = profile.Tuning.StorageController,
            NetworkAdapter = profile.Network.AdapterModel,
            GpuMode = profile.Tuning.GpuMode,
            Notes = string.IsNullOrWhiteSpace(notes)
                ? $"Created from VM '{profile.Name}'. Disk contents and ISO paths are not included."
                : notes.Trim()
        };

        await _templateCatalogService.SaveCustomTemplateAsync(template, cancellationToken);
        EmitManagerLog(LogLevel.Info, profile.Id, $"Saved VM '{profile.Name}' as template '{template.Name}'.");
        EmitManagerEvent(profile.Id, "template", "template.saved", $"Saved template '{template.Name}'.");
        return BackendResult<VmTemplateDefinition>.Ok(template, $"Saved template '{template.Name}'.");
    }

    public PerformanceTuningReport RunPerformanceDiagnostics(VmProfile profile)
    {
        EnsurePerformanceDefaults(profile);
        var report = _performanceProfileService.Analyze(profile);
        EmitManagerLog(
            report.OverallStatus == DiagnosticStatus.Fail ? LogLevel.Error : LogLevel.Info,
            profile.Id,
            $"Performance diagnostics completed: {report.OverallStatus}.");
        return report;
    }

    public async Task<ConfigBackupInfo> BackupConfigAsync(VmProfile profile, string reason, CancellationToken cancellationToken = default)
    {
        var backup = await _recoveryService.BackupConfigAsync(profile, reason, cancellationToken);
        EmitManagerLog(LogLevel.Info, profile.Id, $"Created config backup '{backup.Path}'.");
        return backup;
    }

    public IReadOnlyList<ConfigBackupInfo> ListConfigBackups(Guid vmId)
    {
        return _recoveryService.ListBackups(vmId);
    }

    public async Task<BackendResult<VmProfile>> RestoreConfigBackupAsync(string backupPath, CancellationToken cancellationToken = default)
    {
        var restored = await _recoveryService.RestoreBackupAsync(backupPath, cancellationToken);
        if (restored is null)
        {
            return BackendResult<VmProfile>.Fail("Config backup could not be read.");
        }

        var qemuState = await _qemuAdapter.QueryMetrics(restored.Id, cancellationToken);
        var mockState = await _backend.QueryStateAsync(restored.Id, cancellationToken);
        if (IsActiveState(qemuState.State) || IsActiveState(mockState))
        {
            return BackendResult<VmProfile>.Fail("Stop the VM before restoring its configuration backup.");
        }

        try
        {
            ValidateEditableFields(restored.Name, restored.Hardware.CpuCount, restored.Hardware.MemoryMb);
            restored.State = VmPowerState.Stopped;
            restored.BootProgress = "Restored from config backup";
            restored.LastError = string.Empty;
            restored.UpdatedAt = DateTimeOffset.UtcNow;
            Paths.EnsureVmDirectories(restored.Id);
            await _profileStore.SaveAsync(restored, cancellationToken);
            await WriteAllDiskManifestsAsync(restored, cancellationToken);
            await _backend.CreateVMAsync(restored, cancellationToken);
        }
        catch (Exception ex) when (ex is ArgumentException or IOException or JsonException or UnauthorizedAccessException)
        {
            return BackendResult<VmProfile>.Fail($"Config backup restore failed: {ex.Message}");
        }

        EmitManagerLog(LogLevel.Warning, restored.Id, $"Restored VM config backup from '{backupPath}'. Disk files were not modified.");
        EmitManagerEvent(restored.Id, "recovery", "config.backup.restored", "Restored VM configuration backup.");
        return BackendResult<VmProfile>.Ok(restored, "Config backup restored. Disk files were not modified.");
    }

    public async Task<IReadOnlyList<VmProfile>> LoadProfilesAsync(CancellationToken cancellationToken = default)
    {
        Paths.EnsureCreated();
        EnsureReleaseCandidateFolders();
        var profiles = await _profileStore.LoadAllAsync(cancellationToken);
        foreach (var warning in _profileStore.LoadWarnings)
        {
            EmitManagerLog(LogLevel.Warning, null, warning);
        }

        foreach (var profile in profiles)
        {
            profile.Automation ??= new VmAutomationSettings();
            NormalizeAutomation(profile.Automation);
            EnsureNetworkDefaults(profile);
            EnsurePerformanceDefaults(profile);
            await WriteAllDiskManifestsAsync(profile, cancellationToken);
            await _backend.CreateVMAsync(profile, cancellationToken);
            if (GetBackendSelection(profile) == "qemu")
            {
                await RefreshProfileStateAsync(profile, cancellationToken);
            }
        }

        return profiles;
    }

    public IReadOnlyList<VmLogEntry> LoadRecentLogs(int count = 200)
    {
        return _logStore.ReadRecent(count);
    }

    public IReadOnlyList<VmLogEntry> LoadRecentLogsForVm(Guid vmId, int count = 200)
    {
        return _logStore.ReadRecentForVm(vmId, count);
    }

    public IReadOnlyList<VmEvent> LoadRecentEvents(int count = 200)
    {
        return _monitoringStore.ReadRecentEvents(null, count);
    }

    public IReadOnlyList<VmMetricsHistoryRecord> LoadRecentMetrics(Guid vmId, int count = 120)
    {
        return _monitoringStore.ReadRecentMetrics(vmId, count);
    }

    public IReadOnlyList<VmDiagnosticsHistoryEntry> LoadDiagnosticsHistory(Guid vmId, int count = 12)
    {
        return _monitoringStore.ReadDiagnosticsHistory(vmId, count);
    }

    public IReadOnlyList<VmCrashHistoryEntry> LoadCrashHistory(Guid vmId, int count = 12)
    {
        return _monitoringStore.ReadCrashHistory(vmId, count);
    }

    public VmMetrics? GetLastMetrics(Guid vmId)
    {
        return _lastMetrics.TryGetValue(vmId, out var metrics) ? metrics : null;
    }

    public BackendRuntimeInfo? GetRuntimeInfo(VmProfile profile)
    {
        return GetBackendSelection(profile) == "qemu" ? _qemuAdapter.GetRuntimeInfo(profile.Id) : null;
    }

    public TimeSpan GetObservedUptime(VmProfile profile)
    {
        return profile.Monitoring.TotalUptime + GetCurrentSessionUptime(profile, DateTimeOffset.UtcNow);
    }

    public IReadOnlyList<string> DescribeAutomation(VmProfile profile)
    {
        profile.Automation ??= new VmAutomationSettings();
        NormalizeAutomation(profile.Automation);
        return _automationService.DescribeAutomation(profile);
    }

    public async Task<BackendResult> SaveAutomationSettingsAsync(
        VmProfile profile,
        bool autoStart,
        string preStartCommand,
        string postStopCommand,
        AutomationCadence scheduledSnapshotCadence,
        int snapshotRetentionCount,
        bool autoCleanOldSnapshots,
        int startupDelaySeconds,
        int shutdownTimeoutSeconds,
        int commandTimeoutSeconds,
        CancellationToken cancellationToken = default)
    {
        var automation = new VmAutomationSettings
        {
            AutoStart = autoStart,
            PreStartCommand = preStartCommand.Trim(),
            PostStopCommand = postStopCommand.Trim(),
            ScheduledSnapshotCadence = scheduledSnapshotCadence,
            SnapshotRetentionCount = snapshotRetentionCount,
            AutoCleanOldSnapshots = autoCleanOldSnapshots,
            StartupDelaySeconds = startupDelaySeconds,
            ShutdownTimeoutSeconds = shutdownTimeoutSeconds,
            CommandTimeoutSeconds = commandTimeoutSeconds,
            LastMaintenanceRunAt = profile.Automation?.LastMaintenanceRunAt
        };
        var errors = AutomationService.ValidateAutomation(automation);
        if (errors.Count > 0)
        {
            return BackendResult.Fail(string.Join(" ", errors));
        }

        NormalizeAutomation(automation);
        profile.Automation = automation;
        profile.UpdatedAt = DateTimeOffset.UtcNow;
        await _profileStore.SaveAsync(profile, cancellationToken);
        EmitManagerLog(LogLevel.Info, profile.Id, "Saved VM automation settings.");
        EmitManagerEvent(profile.Id, "automation", "automation.settings.saved", "Saved automation and maintenance settings.");
        return BackendResult.Ok("Automation settings saved.");
    }

    public async Task<IReadOnlyList<AutomationMaintenanceResult>> RunAutomationMaintenanceAsync(
        IEnumerable<VmProfile> profiles,
        bool allowAutoStart = false,
        CancellationToken cancellationToken = default)
    {
        var results = new List<AutomationMaintenanceResult>();
        foreach (var profile in profiles)
        {
            profile.Automation ??= new VmAutomationSettings();
            NormalizeAutomation(profile.Automation);
            var now = DateTimeOffset.UtcNow;
            profile.Automation.LastMaintenanceRunAt = now;

            if (profile.Automation.AutoCleanOldSnapshots)
            {
                results.AddRange(await CleanupOldSnapshotsAsync(profile, cancellationToken));
            }

            var scheduledSnapshot = await CreateScheduledSnapshotIfDueAsync(profile, now, cancellationToken);
            if (scheduledSnapshot is not null)
            {
                results.Add(scheduledSnapshot);
            }

            if (allowAutoStart && profile.Automation.AutoStart && !_autoStartAttempted.Contains(profile.Id))
            {
                _autoStartAttempted.Add(profile.Id);
                var autoStart = await RunAutoStartAsync(profile, cancellationToken);
                results.Add(autoStart);
            }

            await _profileStore.SaveAsync(profile, cancellationToken);
        }

        return results;
    }

    public async Task<VmProfile> CreateProfileAsync(
        string name,
        string guestOs,
        int cpuCount,
        int memoryMb,
        NetworkMode networkMode,
        CancellationToken cancellationToken = default)
    {
        return await CreateProfileAsync(
            new MvpVmCreationRequest
            {
                Name = name,
                OsType = InferOsType(guestOs),
                CpuCount = cpuCount,
                MemoryMb = memoryMb,
                DiskSizeGb = 64,
                NetworkMode = networkMode,
                BackendId = "mock",
                TemplateId = "custom"
            },
            cancellationToken);
    }

    public async Task<VmProfile> CreateProfileAsync(MvpVmCreationRequest request, CancellationToken cancellationToken = default)
    {
        var errors = ValidateCreationRequest(request);
        if (errors.Count > 0)
        {
            throw new InvalidOperationException(string.Join(" ", errors));
        }

        var id = Guid.NewGuid();
        Paths.EnsureVmDirectories(id);
        var diskPath = Path.Combine(Paths.GetVmDiskDirectory(id), "system.qcow2");

        var profile = new VmProfile
        {
            Id = id,
            Name = request.Name.Trim(),
            GuestOs = FormatOsName(request.OsType),
            OsType = request.OsType,
            TemplateId = string.IsNullOrWhiteSpace(request.TemplateId) ? "custom" : request.TemplateId.Trim(),
            Preset = request.Preset,
            IsoPath = string.IsNullOrWhiteSpace(request.IsoPath) ? null : request.IsoPath.Trim(),
            NetworkMode = request.NetworkMode,
            State = VmPowerState.Stopped,
            BootProgress = "Stopped",
            LastError = string.Empty,
            Hardware = new VmHardwareProfile
            {
                CpuCount = request.CpuCount,
                MemoryMb = request.MemoryMb,
                FirmwareMode = request.FirmwareMode,
                EnableUefi = request.FirmwareMode == FirmwareMode.Uefi,
                EnableSecureBoot = false
            },
            Network = new VmNetworkSettings
            {
                AdapterModel = NetworkAdapterModel.E1000,
                DhcpEnabled = true,
                DnsEnabled = request.NetworkMode == NetworkMode.Nat,
                GuestIpHint = "10.0.2.15",
                HostBindAddress = "127.0.0.1"
            },
            Disks =
            [
                new VirtualDiskDefinition
                {
                    DisplayName = "System Disk",
                    Path = diskPath,
                    CapacityGb = request.DiskSizeGb,
                    Format = DiskFormat.Qcow2,
                    Bus = DiskBus.Nvme,
                    IsSparse = true,
                    IsAttached = true
                }
            ],
            Metadata =
            {
                ["mvp.backend"] = NormalizeBackendId(request.BackendId),
                ["beta.creation.template"] = string.IsNullOrWhiteSpace(request.TemplateId) ? "custom" : request.TemplateId.Trim()
            }
        };
        ApplyPerformanceProfileValues(profile, request.Preset, updateHardware: false);
        profile.Backend.Provider = NormalizeBackendId(request.BackendId) == "qemu" ? BackendProvider.Qemu : BackendProvider.Auto;

        Paths.EnsureVmDirectories(profile.Id);
        await _profileStore.SaveAsync(profile, cancellationToken);
        await WriteAllDiskManifestsAsync(profile, cancellationToken);
        await _backend.CreateVMAsync(profile, cancellationToken);
        EmitManagerLog(LogLevel.Info, profile.Id, $"Created VM profile '{profile.Name}'.");
        return profile;
    }

    public async Task<BackendResult<VmProfile>> CreateProfileFromTemplateAsync(
        VmTemplateDefinition template,
        string vmName,
        string? isoPath,
        string backendId,
        CancellationToken cancellationToken = default)
    {
        if (!IsSupportedMvpBackend(backendId))
        {
            return BackendResult<VmProfile>.Fail("Backend must be Mock or QEMU.");
        }

        try
        {
            ValidateIsoPath(isoPath);
        }
        catch (Exception ex) when (ex is ArgumentException or IOException or FileNotFoundException or UnauthorizedAccessException)
        {
            return BackendResult<VmProfile>.Fail(ex.Message);
        }

        var id = Guid.NewGuid();
        Paths.EnsureVmDirectories(id);
        var name = string.IsNullOrWhiteSpace(vmName) ? $"{template.Name} VM" : vmName.Trim();
        var diskPath = Path.Combine(Paths.GetVmDiskDirectory(id), $"{SanitizeFileName(name)}.qcow2");
        var normalizedBackend = NormalizeBackendId(backendId);
        var profile = new VmProfile
        {
            Id = id,
            Name = name,
            GuestOs = FormatOsName(template.OsType),
            OsType = template.OsType,
            TemplateId = template.Id,
            Preset = template.Preset,
            IsoPath = string.IsNullOrWhiteSpace(isoPath) ? null : isoPath.Trim(),
            State = VmPowerState.Stopped,
            BootProgress = "Stopped",
            Hardware = new VmHardwareProfile
            {
                CpuCount = Math.Clamp(template.CpuCount, 1, 64),
                MemoryMb = Math.Max(512, template.MemoryMb),
                FirmwareMode = template.FirmwareMode,
                EnableUefi = template.FirmwareMode == FirmwareMode.Uefi
            },
            Tuning = new VmTuningProfile
            {
                StorageController = template.StorageController,
                NetworkAdapter = template.NetworkAdapter,
                GpuMode = template.GpuMode
            },
            Network = new VmNetworkSettings
            {
                AdapterModel = template.NetworkAdapter,
                DhcpEnabled = true,
                DnsEnabled = true,
                GuestIpHint = "10.0.2.15",
                HostBindAddress = "127.0.0.1"
            },
            NetworkMode = NetworkMode.Nat,
            Disks =
            [
                new VirtualDiskDefinition
                {
                    DisplayName = "System Disk",
                    Path = diskPath,
                    CapacityGb = Math.Max(1, template.DiskGb),
                    Format = DiskFormat.Qcow2,
                    Bus = template.StorageController == StorageController.Sata ? DiskBus.Sata : DiskBus.Nvme,
                    IsSparse = true,
                    IsAttached = true
                }
            ],
            Metadata =
            {
                ["mvp.backend"] = normalizedBackend,
                ["beta.creation.template"] = template.Id
            }
        };
        profile.Backend.Provider = normalizedBackend == "qemu" ? BackendProvider.Qemu : BackendProvider.Auto;
        ApplyPerformanceProfileValues(profile, template.Preset, updateHardware: false);

        await _profileStore.SaveAsync(profile, cancellationToken);
        await WriteAllDiskManifestsAsync(profile, cancellationToken);
        await _backend.CreateVMAsync(profile, cancellationToken);
        EmitManagerLog(LogLevel.Info, profile.Id, $"Created VM '{profile.Name}' from template '{template.Name}'.");
        EmitManagerEvent(profile.Id, "template", "template.vm.created", $"Created from template '{template.Name}'.");
        return BackendResult<VmProfile>.Ok(profile, $"Created VM '{profile.Name}' from template '{template.Name}'.");
    }

    public async Task<BackendResult<VmProfile>> CloneVmAsync(
        VmProfile source,
        string cloneName,
        bool cloneDisks,
        CancellationToken cancellationToken = default)
    {
        var qemuState = await _qemuAdapter.QueryMetrics(source.Id, cancellationToken);
        var mockState = await _backend.QueryStateAsync(source.Id, cancellationToken);
        if (IsActiveState(source.State) || IsActiveState(qemuState.State) || IsActiveState(mockState))
        {
            return BackendResult<VmProfile>.Fail("Stop the source VM before cloning. Disk contents cannot be safely copied from a running VM.");
        }

        var id = Guid.NewGuid();
        var name = string.IsNullOrWhiteSpace(cloneName) ? $"{source.Name} Clone" : cloneName.Trim();
        Paths.EnsureVmDirectories(id);

        try
        {
            var clone = new VmProfile
            {
                Id = id,
                Name = name,
                GuestOs = source.GuestOs,
                OsType = source.OsType,
                Preset = source.Preset,
                ConsoleMode = source.ConsoleMode,
                Backend = CloneObject(source.Backend),
                Tuning = CloneObject(source.Tuning),
                Network = CloneObject(source.Network),
                Automation = new VmAutomationSettings(),
                Monitoring = new VmMonitoringState(),
                TemplateId = source.TemplateId,
                Hardware = CloneObject(source.Hardware),
                IsoPath = source.IsoPath,
                NetworkMode = source.NetworkMode,
                State = VmPowerState.Stopped,
                BootProgress = "Cloned from stopped source VM",
                LastError = string.Empty,
                Metadata = new Dictionary<string, string>(source.Metadata)
                {
                    ["mvp.clone.source"] = source.Id.ToString("N"),
                    ["mvp.clone.disks"] = cloneDisks ? "copied" : "metadata-only"
                }
            };
            clone.Snapshots.Clear();
            clone.Network.PortForwards.Clear();

            foreach (var sourceDisk in source.Disks)
            {
                var targetPath = Path.Combine(
                    Paths.GetVmDiskDirectory(id),
                    $"{SanitizeFileName(sourceDisk.DisplayName)}-{sourceDisk.Id.ToString("N")[..8]}.{GetDiskExtension(sourceDisk.Format)}");

                if (cloneDisks)
                {
                    if (!File.Exists(sourceDisk.Path))
                    {
                        TryDeletePartialClone(id);
                        return BackendResult<VmProfile>.Fail($"Cannot clone disk because source file is missing: {sourceDisk.Path}");
                    }

                    var diskClone = await _qemuAdapter.CloneDisk(source, sourceDisk, targetPath, cancellationToken);
                    if (!diskClone.Succeeded || diskClone.Value is null)
                    {
                        TryDeletePartialClone(id);
                        return BackendResult<VmProfile>.Fail(diskClone.Message);
                    }

                    diskClone.Value.DisplayName = sourceDisk.DisplayName;
                    diskClone.Value.IsAttached = sourceDisk.IsAttached;
                    clone.Disks.Add(diskClone.Value);
                }
                else
                {
                    clone.Disks.Add(new VirtualDiskDefinition
                    {
                        DisplayName = sourceDisk.DisplayName,
                        Path = targetPath,
                        CapacityGb = sourceDisk.CapacityGb,
                        Format = sourceDisk.Format,
                        Bus = sourceDisk.Bus,
                        IsSparse = sourceDisk.IsSparse,
                        IsAttached = sourceDisk.IsAttached,
                        Notes = $"Metadata-only clone from {sourceDisk.Path}. Backing file was not copied."
                    });
                }
            }

            await _profileStore.SaveAsync(clone, cancellationToken);
            await WriteAllDiskManifestsAsync(clone, cancellationToken);
            await _backend.CreateVMAsync(clone, cancellationToken);
            EmitManagerLog(LogLevel.Warning, clone.Id, cloneDisks
                ? $"Cloned VM '{source.Name}' with copied disks."
                : $"Cloned VM '{source.Name}' without copying disk contents.");
            EmitManagerEvent(clone.Id, "clone", "vm.cloned", $"Cloned from '{source.Name}'.");
            return BackendResult<VmProfile>.Ok(clone, cloneDisks
                ? $"Cloned '{source.Name}' with copied disks."
                : $"Cloned '{source.Name}' as metadata only. Create or attach disks before boot.");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or InvalidOperationException)
        {
            TryDeletePartialClone(id);
            return BackendResult<VmProfile>.Fail($"VM clone failed: {ex.Message}");
        }
    }

    public string GetBackendSelection(VmProfile profile)
    {
        if (profile.Metadata.TryGetValue("mvp.backend", out var backendId) && IsSupportedMvpBackend(backendId))
        {
            return backendId;
        }

        return profile.Backend.Provider == BackendProvider.Qemu ? "qemu" : "mock";
    }

    public async Task SaveBackendSelectionAsync(VmProfile profile, string backendId, CancellationToken cancellationToken = default)
    {
        if (!IsSupportedMvpBackend(backendId))
        {
            throw new ArgumentException("MVP supports only Mock and QEMU backend targets.", nameof(backendId));
        }

        var normalized = NormalizeBackendId(backendId);
        profile.Metadata["mvp.backend"] = normalized;
        profile.Backend.Provider = normalized == "qemu" ? BackendProvider.Qemu : BackendProvider.Auto;
        await _profileStore.SaveAsync(profile, cancellationToken);
        await _backend.CreateVMAsync(profile, cancellationToken);
        EmitManagerLog(
            normalized == "qemu" ? LogLevel.Warning : LogLevel.Info,
            profile.Id,
            normalized == "qemu"
                ? $"Selected QEMU for '{profile.Name}'. QEMU start/stop is enabled for MVP Task 5."
                : $"Selected Mock backend for '{profile.Name}'.");
    }

    public async Task<BackendHealth> ValidateQemuBackendAsync(CancellationToken cancellationToken = default)
    {
        var health = await _qemuAdapter.ValidateEnvironment(cancellationToken);
        var level = health.State is BackendHealthState.Ready or BackendHealthState.Warning
            ? LogLevel.Info
            : LogLevel.Warning;
        EmitManagerLog(level, null, $"QEMU health check: {health.StatusMessage}");
        return health;
    }

    public async Task<BackendLaunchPlan> BuildQemuLaunchPlanAsync(VmProfile profile, CancellationToken cancellationToken = default)
    {
        Paths.EnsureVmDirectories(profile.Id);
        var plan = await _qemuAdapter.BuildLaunchPlan(profile, cancellationToken);
        Directory.CreateDirectory(plan.ConfigDirectory);
        await File.WriteAllTextAsync(
            Path.Combine(plan.ConfigDirectory, "qemu-launch-plan.preview.json"),
            JsonSerializer.Serialize(plan, AegisJson.Options),
            cancellationToken);

        var level = plan.IsValid ? LogLevel.Info : LogLevel.Warning;
        EmitManagerLog(level, profile.Id, $"Generated QEMU launch preview for '{profile.Name}'.");
        return plan;
    }

    public async Task<BackendDiagnosticsReport> RunDiagnosticsAsync(VmProfile profile, CancellationToken cancellationToken = default)
    {
        if (GetBackendSelection(profile) != "qemu")
        {
            var report = new BackendDiagnosticsReport
            {
                VmId = profile.Id,
                BackendId = "mock",
                ObservedState = profile.State,
                RuntimeDirectory = Paths.GetVmRuntimeDirectory(profile.Id),
                LockFilePath = string.Empty
            };
            report.Items.Add(new BackendDiagnosticItem
            {
                Severity = BackendDiagnosticSeverity.Info,
                Code = "mock.ok",
                Message = "Selected VM uses the mock backend. No QEMU diagnostics apply.",
                RecoveryAction = BackendRecoveryActionKind.None
            });
            RecordDiagnostics(report);
            return report;
        }

        var diagnostics = await _qemuAdapter.Diagnose(profile, cancellationToken);
        EmitManagerLog(
            diagnostics.WorstSeverity == BackendDiagnosticSeverity.Error ? LogLevel.Error : LogLevel.Info,
            profile.Id,
            $"QEMU diagnostics completed with {diagnostics.WorstSeverity} severity.");
        RecordDiagnostics(diagnostics);
        await RefreshProfileStateAsync(profile, cancellationToken);
        return diagnostics;
    }

    public static IReadOnlyList<string> ValidateCreationRequest(MvpVmCreationRequest request)
    {
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(request.Name))
        {
            errors.Add("VM name is required.");
        }

        if (request.Name.Length > 120)
        {
            errors.Add("VM name must be 120 characters or fewer.");
        }

        if (request.CpuCount < 1 || request.CpuCount > 64)
        {
            errors.Add("CPU count must be between 1 and 64.");
        }

        if (request.MemoryMb < 512)
        {
            errors.Add("RAM must be at least 512 MB.");
        }

        if (request.DiskSizeGb < 1)
        {
            errors.Add("Disk size must be at least 1 GB.");
        }

        if (request.NetworkMode is not NetworkMode.Nat and not NetworkMode.Disabled)
        {
            errors.Add("Beta guided creation supports NAT or Disabled networking. Use advanced networking later.");
        }

        if (!IsSupportedMvpBackend(request.BackendId))
        {
            errors.Add("Backend must be Mock or QEMU.");
        }

        if (request.FirmwareMode is not FirmwareMode.Uefi and not FirmwareMode.Bios)
        {
            errors.Add("Firmware mode must be UEFI or BIOS.");
        }

        if (!string.IsNullOrWhiteSpace(request.IsoPath))
        {
            if (!request.IsoPath.EndsWith(".iso", StringComparison.OrdinalIgnoreCase))
            {
                errors.Add("ISO path must point to a .iso file.");
            }

            if (!File.Exists(request.IsoPath))
            {
                errors.Add("ISO path does not exist.");
            }
            else
            {
                try
                {
                    var info = new FileInfo(request.IsoPath);
                    if (info.Length < 8L * 1024 * 1024)
                    {
                        errors.Add("ISO file is unusually small and is unlikely to be bootable.");
                    }

                    using var stream = File.Open(request.IsoPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                    if (stream.Length == 0)
                    {
                        errors.Add("ISO file is empty.");
                    }
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    errors.Add($"ISO file could not be read: {ex.Message}");
                }
            }
        }

        return errors;
    }

    public static IReadOnlyList<string> GetCreationWarnings(MvpVmCreationRequest request)
    {
        var warnings = new List<string>();
        var template = GetCreationTemplates().FirstOrDefault(item => item.Id == request.TemplateId);

        if (string.IsNullOrWhiteSpace(request.IsoPath))
        {
            warnings.Add("No ISO is attached. The VM can be created, but first boot will need installer media or an existing bootable disk.");
        }
        else
        {
            var fileName = Path.GetFileName(request.IsoPath);
            if (request.OsType is OsType.Windows11 or OsType.Windows10 &&
                !fileName.Contains("win", StringComparison.OrdinalIgnoreCase) &&
                !fileName.Contains("windows", StringComparison.OrdinalIgnoreCase))
            {
                warnings.Add("The ISO name does not look like a Windows installer. Confirm you selected the right image.");
            }

            if (request.OsType is OsType.Ubuntu or OsType.Debian or OsType.Fedora or OsType.OtherLinux &&
                (fileName.Contains("win", StringComparison.OrdinalIgnoreCase) || fileName.Contains("windows", StringComparison.OrdinalIgnoreCase)))
            {
                warnings.Add("The ISO name looks like Windows, but the selected template is Linux.");
            }
        }

        if (template is not null)
        {
            if (request.CpuCount < template.RecommendedCpuCount)
            {
                warnings.Add($"{template.DisplayName} is smoother with at least {template.RecommendedCpuCount} CPU cores.");
            }

            if (request.MemoryMb < template.RecommendedMemoryMb)
            {
                warnings.Add($"{template.DisplayName} is smoother with at least {template.RecommendedMemoryMb} MB RAM.");
            }

            if (request.DiskSizeGb < template.RecommendedDiskSizeGb)
            {
                warnings.Add($"{template.DisplayName} usually needs a {template.RecommendedDiskSizeGb} GB or larger disk.");
            }
        }

        if (NormalizeBackendId(request.BackendId) == "qemu" && request.FirmwareMode == FirmwareMode.Uefi)
        {
            warnings.Add("UEFI boot requires OVMF/edk2 firmware. Run Setup > Backend Check if boot fails early.");
        }

        return warnings;
    }

    public static IReadOnlyList<string> GetCreationRecoverySuggestions(MvpVmCreationRequest request)
    {
        var suggestions = new List<string>
        {
            "If backend validation fails, open Setup, run Backend Check, and use detected QEMU paths when available.",
            "If the VM opens but does not boot, confirm the ISO is bootable and the boot order starts from CD-ROM.",
            "If the display does not open, switch console mode to Headless Logs Only and inspect serial/backend logs."
        };

        if (request.OsType is OsType.Windows11)
        {
            suggestions.Add("Windows 11 guests may require more RAM, UEFI firmware, and later TPM support for a normal install path.");
        }

        if (request.OsType is OsType.Ubuntu or OsType.Debian or OsType.Fedora or OsType.OtherLinux)
        {
            suggestions.Add("For Linux installers, NAT networking and an external display window are the simplest first boot path.");
        }

        return suggestions;
    }

    public static IReadOnlyList<VmCreationTemplate> GetCreationTemplates()
    {
        return
        [
            new VmCreationTemplate
            {
                Id = "windows-11",
                DisplayName = "Windows 11",
                OsType = OsType.Windows11,
                Preset = PerformancePreset.Balanced,
                RecommendedCpuCount = 4,
                RecommendedMemoryMb = 8192,
                RecommendedDiskSizeGb = 96,
                Description = "General Windows 11 testing VM. UEFI is recommended.",
                IsoHint = "Use a Windows 11 x64 installer ISO."
            },
            new VmCreationTemplate
            {
                Id = "windows-10",
                DisplayName = "Windows 10",
                OsType = OsType.Windows10,
                Preset = PerformancePreset.Balanced,
                RecommendedCpuCount = 2,
                RecommendedMemoryMb = 4096,
                RecommendedDiskSizeGb = 80,
                Description = "Compatibility-focused Windows 10 test VM.",
                IsoHint = "Use a Windows 10 x64 installer ISO."
            },
            new VmCreationTemplate
            {
                Id = "ubuntu",
                DisplayName = "Ubuntu Desktop",
                OsType = OsType.Ubuntu,
                Preset = PerformancePreset.Balanced,
                RecommendedCpuCount = 2,
                RecommendedMemoryMb = 4096,
                RecommendedDiskSizeGb = 40,
                Description = "Friendly Linux desktop VM for general testing.",
                IsoHint = "Use an Ubuntu desktop installer ISO."
            },
            new VmCreationTemplate
            {
                Id = "debian",
                DisplayName = "Debian",
                OsType = OsType.Debian,
                Preset = PerformancePreset.LowResource,
                RecommendedCpuCount = 2,
                RecommendedMemoryMb = 2048,
                RecommendedDiskSizeGb = 32,
                Description = "Small Linux VM with conservative resource usage.",
                IsoHint = "Use a Debian netinst or DVD ISO."
            },
            new VmCreationTemplate
            {
                Id = "kali-linux",
                DisplayName = "Kali / Linux Testing",
                OsType = OsType.OtherLinux,
                Preset = PerformancePreset.DeveloperMode,
                RecommendedCpuCount = 4,
                RecommendedMemoryMb = 8192,
                RecommendedDiskSizeGb = 80,
                Description = "Linux testing lab VM. Keep network exposure deliberate.",
                IsoHint = "Use a Kali or Linux testing installer ISO."
            },
            new VmCreationTemplate
            {
                Id = "lightweight-linux",
                DisplayName = "Lightweight Linux",
                OsType = OsType.OtherLinux,
                Preset = PerformancePreset.LowResource,
                RecommendedCpuCount = 1,
                RecommendedMemoryMb = 1024,
                RecommendedDiskSizeGb = 20,
                Description = "Low-resource Linux lab VM.",
                IsoHint = "Use a lightweight Linux ISO such as Alpine, Tiny Core, or similar."
            },
            new VmCreationTemplate
            {
                Id = "custom",
                DisplayName = "Custom",
                OsType = OsType.Other,
                Preset = PerformancePreset.Balanced,
                RecommendedCpuCount = 2,
                RecommendedMemoryMb = 4096,
                RecommendedDiskSizeGb = 64,
                Description = "Manual settings for unsupported or unusual guests.",
                IsoHint = "Choose a bootable installer ISO."
            }
        ];
    }

    public async Task SaveProfileAsync(
        VmProfile profile,
        string name,
        string guestOs,
        string? isoPath,
        int cpuCount,
        int memoryMb,
        NetworkMode networkMode,
        CancellationToken cancellationToken = default)
    {
        ValidateEditableFields(name, cpuCount, memoryMb);
        ValidateIsoPath(isoPath);

        profile.Name = name.Trim();
        profile.GuestOs = string.IsNullOrWhiteSpace(guestOs) ? "Other" : guestOs.Trim();
        profile.OsType = InferOsType(profile.GuestOs);
        profile.IsoPath = string.IsNullOrWhiteSpace(isoPath) ? null : isoPath.Trim();
        profile.Hardware.CpuCount = cpuCount;
        profile.Hardware.MemoryMb = memoryMb;
        profile.NetworkMode = networkMode;
        EnsureNetworkDefaults(profile);
        profile.Network.DnsEnabled = networkMode == NetworkMode.Nat && profile.Network.DnsEnabled;
        profile.Network.DhcpEnabled = networkMode != NetworkMode.Disabled && profile.Network.DhcpEnabled;
        await _profileStore.SaveAsync(profile, cancellationToken);
        await WriteAllDiskManifestsAsync(profile, cancellationToken);
        await _backend.CreateVMAsync(profile, cancellationToken);
        EmitManagerLog(LogLevel.Info, profile.Id, $"Saved VM profile '{profile.Name}'.");
    }

    public async Task<BackendResult> SaveNetworkSettingsAsync(
        VmProfile profile,
        NetworkMode mode,
        string networkProfileId,
        NetworkAdapterModel adapterModel,
        bool dhcpEnabled,
        bool dnsEnabled,
        CancellationToken cancellationToken = default)
    {
        EnsureNetworkDefaults(profile);
        var networks = await LoadNetworkProfilesAsync(cancellationToken);
        var selectedNetwork = networks.FirstOrDefault(network =>
            string.Equals(network.Id.ToString("N"), networkProfileId, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(network.Id.ToString(), networkProfileId, StringComparison.OrdinalIgnoreCase));
        if (selectedNetwork is null && !string.IsNullOrWhiteSpace(networkProfileId))
        {
            return BackendResult.Fail("Selected virtual network profile no longer exists.");
        }

        selectedNetwork ??= networks.FirstOrDefault(network => network.Kind == MapNetworkModeToVirtualKind(mode))
            ?? networks.FirstOrDefault(network => network.Kind == VirtualNetworkKind.Nat)
            ?? networks.FirstOrDefault();

        if (profile.State is VmPowerState.Running or VmPowerState.Starting or VmPowerState.Paused or VmPowerState.Stopping)
        {
            return BackendResult.Fail("Stop the VM before changing network mode or adapter settings.");
        }

        profile.NetworkMode = mode;
        profile.Network.NetworkProfileId = selectedNetwork?.Id.ToString("N") ?? string.Empty;
        profile.Network.AdapterModel = adapterModel;
        profile.Tuning.NetworkAdapter = adapterModel;
        profile.Network.DhcpEnabled = mode != NetworkMode.Disabled && dhcpEnabled;
        profile.Network.DnsEnabled = mode == NetworkMode.Nat && dnsEnabled;
        profile.Network.HostBindAddress = selectedNetwork?.HostBindAddress ?? "127.0.0.1";
        profile.Network.HostOnlyAdapterName = selectedNetwork?.HostOnlyAdapterName ?? string.Empty;
        profile.Network.BridgeAdapterName = selectedNetwork?.BridgeAdapterName ?? string.Empty;

        await _profileStore.SaveAsync(profile, cancellationToken);
        EmitManagerLog(LogLevel.Info, profile.Id, $"Saved network settings: {mode}, {adapterModel}.");
        EmitManagerEvent(profile.Id, "network", "network.settings.saved", $"Network mode saved as {mode}.");
        return BackendResult.Ok("Network settings saved. Restart the VM to apply changes.");
    }

    public async Task<BackendResult<PerformanceTuningReport>> ApplyPerformanceProfileAsync(
        VmProfile profile,
        PerformancePreset preset,
        CancellationToken cancellationToken = default)
    {
        if (profile.State is VmPowerState.Running or VmPowerState.Starting or VmPowerState.Paused or VmPowerState.Stopping)
        {
            return BackendResult<PerformanceTuningReport>.Fail("Stop the VM before applying a performance profile.");
        }

        ApplyPerformanceProfileValues(profile, preset);
        var report = _performanceProfileService.Analyze(profile);
        await _profileStore.SaveAsync(profile, cancellationToken);
        await WriteAllDiskManifestsAsync(profile, cancellationToken);
        EmitManagerLog(LogLevel.Info, profile.Id, $"Applied performance profile '{preset}'.");
        EmitManagerEvent(profile.Id, "performance", "performance.profile.applied", $"Applied {preset} performance profile.");
        return BackendResult<PerformanceTuningReport>.Ok(report, $"Applied {preset} profile. Review diagnostics before boot.");
    }

    public async Task<BackendResult<PerformanceTuningReport>> SavePerformanceSettingsAsync(
        VmProfile profile,
        int cpuCount,
        int memoryMb,
        DiskCacheMode diskCacheMode,
        AccelerationMode accelerationMode,
        bool allowTcgFallback,
        CancellationToken cancellationToken = default)
    {
        if (profile.State is VmPowerState.Running or VmPowerState.Starting or VmPowerState.Paused or VmPowerState.Stopping)
        {
            return BackendResult<PerformanceTuningReport>.Fail("Stop the VM before changing CPU, RAM, disk cache, or acceleration settings.");
        }

        ValidateEditableFields(profile.Name, cpuCount, memoryMb);
        if (accelerationMode == AccelerationMode.Native)
        {
            return BackendResult<PerformanceTuningReport>.Fail("Native AegisVMCore acceleration is experimental and is not available for production QEMU launches.");
        }

        var previousCpu = profile.Hardware.CpuCount;
        var previousMemory = profile.Hardware.MemoryMb;
        var previousCache = profile.Tuning.DiskCacheMode;
        var previousAcceleration = profile.Backend.Acceleration;
        var previousFallback = profile.Backend.AllowTcgFallback;
        profile.Hardware.CpuCount = cpuCount;
        profile.Hardware.MemoryMb = memoryMb;
        profile.Tuning.DiskCacheMode = diskCacheMode;
        profile.Backend.Acceleration = accelerationMode;
        profile.Backend.AllowTcgFallback = allowTcgFallback;
        profile.Metadata["performance.custom"] = "true";

        var report = _performanceProfileService.Analyze(profile);
        if (report.OverallStatus == DiagnosticStatus.Fail)
        {
            profile.Hardware.CpuCount = previousCpu;
            profile.Hardware.MemoryMb = previousMemory;
            profile.Tuning.DiskCacheMode = previousCache;
            profile.Backend.Acceleration = previousAcceleration;
            profile.Backend.AllowTcgFallback = previousFallback;
            return BackendResult<PerformanceTuningReport>.Fail("Custom performance settings were not saved because diagnostics found a blocking CPU, RAM, or acceleration issue. Click Check for details.");
        }

        await _profileStore.SaveAsync(profile, cancellationToken);
        await WriteAllDiskManifestsAsync(profile, cancellationToken);
        EmitManagerLog(LogLevel.Info, profile.Id, "Saved custom performance settings.");
        EmitManagerEvent(profile.Id, "performance", "performance.custom.saved", "Saved custom performance settings.");
        return BackendResult<PerformanceTuningReport>.Ok(report, "Custom performance settings saved. Review diagnostics before boot.");
    }

    public async Task<BackendResult<PortForwardRule>> AddPortForwardRuleAsync(
        VmProfile profile,
        string name,
        string protocol,
        int hostPort,
        int guestPort,
        CancellationToken cancellationToken = default)
    {
        EnsureNetworkDefaults(profile);
        var rule = new PortForwardRule
        {
            Name = string.IsNullOrWhiteSpace(name) ? $"Forward {hostPort}" : name.Trim(),
            Protocol = NormalizeProtocol(protocol),
            HostAddress = string.IsNullOrWhiteSpace(profile.Network.HostBindAddress) ? "127.0.0.1" : profile.Network.HostBindAddress,
            HostPort = hostPort,
            GuestAddress = string.IsNullOrWhiteSpace(profile.Network.GuestIpHint) ? "10.0.2.15" : profile.Network.GuestIpHint,
            GuestPort = guestPort,
            Enabled = true
        };

        var validation = ValidatePortForwardRule(profile, rule);
        if (validation is not null)
        {
            return BackendResult<PortForwardRule>.Fail(validation);
        }

        profile.Network.PortForwards.RemoveAll(existing => existing.Id == rule.Id);
        profile.Network.PortForwards.Add(rule);
        await _profileStore.SaveAsync(profile, cancellationToken);
        EmitManagerLog(LogLevel.Info, profile.Id, $"Added port forward {rule.Protocol}:{rule.HostAddress}:{rule.HostPort}->{rule.GuestAddress}:{rule.GuestPort}.");
        return BackendResult<PortForwardRule>.Ok(rule, "Port forwarding rule added. Restart the VM to apply if it is already running.");
    }

    public async Task<BackendResult> RemovePortForwardRuleAsync(VmProfile profile, PortForwardRule rule, CancellationToken cancellationToken = default)
    {
        EnsureNetworkDefaults(profile);
        var removed = profile.Network.PortForwards.RemoveAll(existing => existing.Id == rule.Id) > 0;
        if (!removed)
        {
            return BackendResult.Fail("Port forwarding rule no longer exists.");
        }

        await _profileStore.SaveAsync(profile, cancellationToken);
        EmitManagerLog(LogLevel.Warning, profile.Id, $"Removed port forward '{rule.Name}'.");
        return BackendResult.Ok("Port forwarding rule removed. Restart the VM to apply if it is already running.");
    }

    public async Task<NetworkDiagnosticsReport> RunNetworkDiagnosticsAsync(VmProfile profile, CancellationToken cancellationToken = default)
    {
        EnsureNetworkDefaults(profile);
        var networks = await LoadNetworkProfilesAsync(cancellationToken);
        var selectedNetwork = networks.FirstOrDefault(network => network.Id.ToString("N") == profile.Network.NetworkProfileId)
            ?? networks.FirstOrDefault(network => network.Kind == VirtualNetworkKind.Nat)
            ?? networks.FirstOrDefault();
        var report = new NetworkDiagnosticsReport
        {
            VmId = profile.Id,
            VmName = profile.Name,
            Mode = profile.NetworkMode,
            NetworkProfileName = selectedNetwork?.Name ?? "None",
            AdapterModel = profile.Network.AdapterModel,
            DhcpEnabled = profile.Network.DhcpEnabled,
            DnsEnabled = profile.Network.DnsEnabled
        };

        AddNetworkSummaryDiagnostics(profile, selectedNetwork, report);
        foreach (var rule in profile.Network.PortForwards.Where(rule => rule.Enabled))
        {
            AddPortRuleDiagnostics(profile, rule, report);
        }

        EmitManagerLog(
            report.OverallStatus == DiagnosticStatus.Fail ? LogLevel.Error : LogLevel.Info,
            profile.Id,
            $"Network diagnostics completed: {report.OverallStatus}.");
        return report;
    }

    public async Task<BackendResult> TestNetworkConnectionAsync(VmProfile profile, CancellationToken cancellationToken = default)
    {
        var report = await RunNetworkDiagnosticsAsync(profile, cancellationToken);
        var summary = FormatNetworkAccessSummary(profile, report);
        return report.OverallStatus == DiagnosticStatus.Fail
            ? BackendResult.Fail(summary)
            : BackendResult.Ok(summary);
    }

    public string FormatNetworkAccessSummary(VmProfile profile, NetworkDiagnosticsReport report)
    {
        EnsureNetworkDefaults(profile);
        return profile.NetworkMode switch
        {
            NetworkMode.Nat => $"NAT: guest gets outbound access through QEMU user-mode networking. DHCP={(profile.Network.DhcpEnabled ? "on" : "off")}, DNS={(profile.Network.DnsEnabled ? "on" : "off")}. Inbound access requires port forwarding. Diagnostics: {report.OverallStatus}.",
            NetworkMode.Disabled => $"Networking disabled: guest has no virtual NIC. Diagnostics: {report.OverallStatus}.",
            NetworkMode.HostOnly => $"Host-only: profile exists, but QEMU launch is gated until TAP/host adapter provisioning is implemented. Diagnostics: {report.OverallStatus}.",
            NetworkMode.Bridged => $"Bridged: profile exists, but QEMU launch is gated until a host bridge/TAP adapter is configured safely. Diagnostics: {report.OverallStatus}.",
            _ => $"Network mode {profile.NetworkMode}: not supported for QEMU launch in Beta Task 3. Diagnostics: {report.OverallStatus}."
        };
    }

    public IReadOnlyList<VmSnapshotDefinition> ListSnapshots(VmProfile profile)
    {
        return profile.Snapshots
            .Where(snapshot => snapshot.State != SnapshotState.Deleted)
            .OrderByDescending(snapshot => snapshot.CreatedAt)
            .ToList();
    }

    public string GetSnapshotSafetySummary(VmProfile? profile, VmSnapshotDefinition? snapshot = null)
    {
        if (profile is null)
        {
            return "Select a VM to manage snapshots.";
        }

        if (profile.State is VmPowerState.Running or VmPowerState.Starting or VmPowerState.Paused or VmPowerState.Stopping)
        {
            return "Stop the VM before creating, restoring, or deleting disk snapshots. Beta snapshots are offline-only and do not capture unsaved memory state.";
        }

        if (snapshot is not null && IsQcow2InternalSnapshot(snapshot))
        {
            return $"qcow2 snapshot is ready for stopped-VM restore. Integrity: {snapshot.LastIntegrityStatus}. Storage: {snapshot.StorageDisplay}.";
        }

        if (GetBackendSelection(profile) == "qemu")
        {
            return "QEMU snapshots require all attached disks to be existing qcow2 files. Restore is destructive to disk contents after the snapshot point.";
        }

        return "Mock snapshots remain metadata-only. Use QEMU with qcow2 disks for real disk rollback.";
    }

    public async Task<BackendResult<VmSnapshotDefinition>> CreateSnapshotAsync(
        VmProfile profile,
        string name,
        string notes,
        string tags,
        CancellationToken cancellationToken = default)
    {
        var validation = ValidateSnapshotName(name);
        if (validation is not null)
        {
            return BackendResult<VmSnapshotDefinition>.Fail(validation);
        }

        BackendResult<VmSnapshotDefinition> result;
        if (GetBackendSelection(profile) == "qemu")
        {
            if (profile.State != VmPowerState.Stopped)
            {
                return BackendResult<VmSnapshotDefinition>.Fail("Stop the VM before creating a disk snapshot. Unsaved guest memory state is not captured.");
            }

            result = await _qemuAdapter.CreateSnapshot(profile, NormalizeSnapshotName(name), NormalizeSnapshotNotes(notes), cancellationToken);
        }
        else
        {
            result = await CreateSnapshotMetadataAsync(profile, name, notes, cancellationToken);
        }

        if (result.Succeeded && result.Value is not null)
        {
            var snapshot = result.Value;
            snapshot.Tags = NormalizeSnapshotTags(tags);
            if (string.IsNullOrWhiteSpace(snapshot.Directory) || !IsOwnedSnapshotDirectory(profile.Id, snapshot.Directory))
            {
                snapshot.Directory = Paths.GetVmSnapshotDirectory(profile.Id, snapshot.Id);
            }

            Directory.CreateDirectory(snapshot.Directory);
            await WriteSnapshotManifestAsync(snapshot, cancellationToken);
            profile.Snapshots.RemoveAll(item => item.Id == snapshot.Id);
            profile.Snapshots.Add(snapshot);
            await _profileStore.SaveAsync(profile, cancellationToken);
            await WriteAllDiskManifestsAsync(profile, cancellationToken);
        }

        return result;
    }

    public async Task<BackendResult<VmSnapshotDefinition>> CreateSnapshotMetadataAsync(
        VmProfile profile,
        string name,
        string notes,
        CancellationToken cancellationToken = default)
    {
        var validation = ValidateSnapshotName(name);
        if (validation is not null)
        {
            return BackendResult<VmSnapshotDefinition>.Fail(validation);
        }

        Paths.EnsureVmDirectories(profile.Id);
        var snapshot = new VmSnapshotDefinition
        {
            Name = NormalizeSnapshotName(name),
            Notes = NormalizeSnapshotNotes(notes),
            Tags = [],
            Kind = "MetadataOnly",
            State = SnapshotState.Ready,
            SourceState = profile.State,
            Directory = string.Empty
        };
        snapshot.Directory = Paths.GetVmSnapshotDirectory(profile.Id, snapshot.Id);

        Directory.CreateDirectory(snapshot.Directory);
        await WriteSnapshotManifestAsync(snapshot, cancellationToken);

        profile.Snapshots.RemoveAll(item => item.Id == snapshot.Id);
        profile.Snapshots.Add(snapshot);
        await _profileStore.SaveAsync(profile, cancellationToken);

        var level = profile.State == VmPowerState.Stopped ? LogLevel.Info : LogLevel.Warning;
        EmitManagerLog(level, profile.Id, $"Created metadata-only snapshot '{snapshot.Name}'.");
        EmitManagerEvent(profile.Id, "snapshot", "snapshot.metadata.created", $"Created metadata-only snapshot '{snapshot.Name}'.");
        return BackendResult<VmSnapshotDefinition>.Ok(snapshot, "Snapshot metadata created. Disk rollback is not implemented in MVP Task 7.");
    }

    public async Task<BackendResult> UpdateSnapshotMetadataAsync(
        VmProfile profile,
        VmSnapshotDefinition snapshot,
        string name,
        string notes,
        string tags,
        CancellationToken cancellationToken = default)
    {
        if (!TryFindSnapshot(profile, snapshot.Id, out var existing))
        {
            return BackendResult.Fail("Snapshot metadata no longer exists for this VM.");
        }

        var validation = ValidateSnapshotName(name);
        if (validation is not null)
        {
            return BackendResult.Fail(validation);
        }

        existing.Name = NormalizeSnapshotName(name);
        existing.Notes = NormalizeSnapshotNotes(notes);
        existing.Tags = NormalizeSnapshotTags(tags);
        if (string.IsNullOrWhiteSpace(existing.Directory) || !IsOwnedSnapshotDirectory(profile.Id, existing.Directory))
        {
            existing.Directory = Paths.GetVmSnapshotDirectory(profile.Id, existing.Id);
        }

        Directory.CreateDirectory(existing.Directory);
        await WriteSnapshotManifestAsync(existing, cancellationToken);
        await _profileStore.SaveAsync(profile, cancellationToken);

        EmitManagerLog(LogLevel.Info, profile.Id, $"Updated snapshot metadata '{existing.Name}'.");
        EmitManagerEvent(profile.Id, "snapshot", "snapshot.metadata.updated", $"Updated snapshot metadata '{existing.Name}'.");
        return BackendResult.Ok("Snapshot metadata updated.");
    }

    public async Task<BackendResult> DeleteSnapshotAsync(
        VmProfile profile,
        VmSnapshotDefinition snapshot,
        CancellationToken cancellationToken = default)
    {
        if (!TryFindSnapshot(profile, snapshot.Id, out var existing))
        {
            return BackendResult.Fail("Snapshot metadata no longer exists for this VM.");
        }

        if (profile.State != VmPowerState.Stopped)
        {
            return BackendResult.Fail("Stop the VM before deleting snapshots.");
        }

        if (GetBackendSelection(profile) == "qemu" && !IsMetadataOnlySnapshot(existing))
        {
            var backendDelete = await _qemuAdapter.DeleteSnapshot(profile, existing, cancellationToken);
            if (!backendDelete.Succeeded)
            {
                return backendDelete;
            }
        }

        var snapshotName = existing.Name;
        profile.Snapshots.Remove(existing);
        await _profileStore.SaveAsync(profile, cancellationToken);

        var cleanupWarning = TryDeleteSnapshotDirectory(profile.Id, existing.Directory);
        if (!string.IsNullOrWhiteSpace(cleanupWarning))
        {
            EmitManagerLog(LogLevel.Warning, profile.Id, cleanupWarning);
        }

        EmitManagerLog(LogLevel.Warning, profile.Id, $"Deleted snapshot metadata '{snapshotName}'.");
        EmitManagerEvent(profile.Id, "snapshot", "snapshot.metadata.deleted", $"Deleted snapshot metadata '{snapshotName}'.");
        return BackendResult.Ok(string.IsNullOrWhiteSpace(cleanupWarning)
            ? "Snapshot metadata deleted."
            : $"Snapshot metadata deleted. {cleanupWarning}");
    }

    public async Task<BackendResult> DeleteSnapshotMetadataAsync(
        VmProfile profile,
        VmSnapshotDefinition snapshot,
        CancellationToken cancellationToken = default)
    {
        return await DeleteSnapshotAsync(profile, snapshot, cancellationToken);
    }

    public async Task<BackendResult> RestoreSnapshotAsync(
        VmProfile profile,
        VmSnapshotDefinition snapshot,
        CancellationToken cancellationToken = default)
    {
        if (!TryFindSnapshot(profile, snapshot.Id, out var existing))
        {
            return BackendResult.Fail("Snapshot metadata no longer exists for this VM.");
        }

        if (existing.State != SnapshotState.Ready)
        {
            return BackendResult.Fail("Only ready snapshots can be restored.");
        }

        if (profile.State != VmPowerState.Stopped)
        {
            return BackendResult.Fail("Stop the VM before restoring snapshots. Unsaved running guest state will not be captured or preserved.");
        }

        if (GetBackendSelection(profile) == "qemu" && !IsMetadataOnlySnapshot(existing))
        {
            var integrity = await ValidateSnapshotIntegrityAsync(profile, existing, cancellationToken);
            if (integrity.Status == DiagnosticStatus.Fail)
            {
                return BackendResult.Fail(integrity.Summary);
            }

            var restore = await _qemuAdapter.RestoreSnapshot(profile, existing, cancellationToken);
            await _profileStore.SaveAsync(profile, cancellationToken);
            await WriteAllDiskManifestsAsync(profile, cancellationToken);
            await WriteSnapshotManifestAsync(existing, cancellationToken);
            return restore;
        }

        profile.Metadata["mvp.restore.placeholder.snapshotId"] = existing.Id.ToString("N");
        profile.Metadata["mvp.restore.placeholder.requestedAt"] = DateTimeOffset.UtcNow.ToString("O");
        await _profileStore.SaveAsync(profile, cancellationToken);

        EmitManagerLog(LogLevel.Warning, profile.Id, $"Restore placeholder recorded for snapshot '{existing.Name}'. No disk rollback was performed.");
        EmitManagerEvent(profile.Id, "snapshot", "snapshot.restore.placeholder", $"Restore placeholder recorded for '{existing.Name}'.");
        return BackendResult.Ok("Restore placeholder recorded. Use QEMU with qcow2 disks for real disk rollback.");
    }

    public async Task<BackendResult> RestoreSnapshotPlaceholderAsync(
        VmProfile profile,
        VmSnapshotDefinition snapshot,
        CancellationToken cancellationToken = default)
    {
        return await RestoreSnapshotAsync(profile, snapshot, cancellationToken);
    }

    public async Task<SnapshotIntegrityReport> ValidateSnapshotIntegrityAsync(
        VmProfile profile,
        VmSnapshotDefinition snapshot,
        CancellationToken cancellationToken = default)
    {
        var report = new SnapshotIntegrityReport
        {
            VmId = profile.Id,
            SnapshotId = snapshot.Id,
            SnapshotName = snapshot.Name
        };

        if (!TryFindSnapshot(profile, snapshot.Id, out var existing))
        {
            report.Status = DiagnosticStatus.Fail;
            report.Messages.Add("Snapshot metadata no longer exists for this VM.");
            return report;
        }

        if (GetBackendSelection(profile) == "qemu" && !IsMetadataOnlySnapshot(existing))
        {
            var result = await _qemuAdapter.ValidateSnapshotIntegrity(profile, existing, cancellationToken);
            report.Status = result.Succeeded ? DiagnosticStatus.Pass : DiagnosticStatus.Fail;
            report.Messages.Add(result.Message);
            if (result.Value is not null)
            {
                await WriteSnapshotManifestAsync(result.Value, cancellationToken);
                await _profileStore.SaveAsync(profile, cancellationToken);
            }

            return report;
        }

        report.Status = DiagnosticStatus.Warning;
        report.Messages.Add("Metadata-only snapshots have no disk data to verify.");
        existing.LastVerifiedAt = DateTimeOffset.UtcNow;
        existing.LastIntegrityStatus = "Metadata only";
        await WriteSnapshotManifestAsync(existing, cancellationToken);
        await _profileStore.SaveAsync(profile, cancellationToken);
        return report;
    }

    public string GetSnapshotExportImportPlan(VmProfile profile, VmSnapshotDefinition? snapshot = null)
    {
        var text = new List<string>
        {
            "Snapshot export/import plan:",
            "- Beta Task 2 does not export disk snapshot data yet.",
            "- qcow2 internal snapshots live inside the disk image and must be exported together with the disk.",
            "- A safe future export must stop the VM, verify snapshot integrity, copy profile metadata, copy all referenced qcow2 disks, and verify checksums before import.",
            "- A safe future import must refuse to overwrite attached disks unless the VM is stopped and the user confirms."
        };

        if (snapshot is not null)
        {
            text.Add($"Selected snapshot: {snapshot.Name}");
            text.Add($"Kind: {snapshot.Kind}");
            text.Add($"Tags: {snapshot.TagsDisplay}");
            text.Add($"Storage: {snapshot.StorageDisplay}");
        }

        text.Add($"VM: {profile.Name}");
        return string.Join(Environment.NewLine, text);
    }

    public IReadOnlyList<VirtualDiskDefinition> ListDisks(VmProfile profile)
    {
        RefreshDiskMetadata(profile);
        return profile.Disks
            .OrderByDescending(disk => disk.IsAttached)
            .ThenBy(disk => disk.DisplayName)
            .ToList();
    }

    public string GetDiskSafetySummary(VmProfile? profile, VirtualDiskDefinition? disk = null)
    {
        if (profile is null)
        {
            return "Select a VM to manage virtual disks.";
        }

        if (disk is null)
        {
            return "MVP disk manager supports qcow2 and raw disks in the VM disk folder. Stop the VM before attach, detach, or delete.";
        }

        var exists = File.Exists(disk.Path) ? "exists" : "missing";
        var attached = disk.IsAttached ? "attached" : "detached";
        return $"{disk.DisplayName}: {attached}, {disk.Format}, {disk.CapacityGb} GB, backing file {exists}.";
    }

    public async Task<BackendResult<VirtualDiskDefinition>> CreateDiskAsync(
        VmProfile profile,
        string name,
        long capacityGb,
        DiskFormat format,
        bool attach,
        CancellationToken cancellationToken = default)
    {
        var validation = ValidateDiskRequest(profile, name, capacityGb, format, attach);
        if (validation is not null)
        {
            return BackendResult<VirtualDiskDefinition>.Fail(validation);
        }

        Paths.EnsureVmDirectories(profile.Id);
        var disk = new VirtualDiskDefinition
        {
            DisplayName = NormalizeDiskName(name),
            CapacityGb = capacityGb,
            Format = format,
            Bus = DiskBus.Nvme,
            IsSparse = format == DiskFormat.Qcow2,
            IsAttached = attach,
            Path = CreateUniqueDiskPath(profile.Id, name, format)
        };

        var create = await _qemuAdapter.CreateDisk(profile, disk, cancellationToken);
        if (!create.Succeeded || create.Value is null)
        {
            EmitManagerLog(LogLevel.Error, profile.Id, $"Disk creation failed: {create.Message}");
            return create;
        }

        profile.Disks.RemoveAll(item => item.Id == disk.Id);
        profile.Disks.Add(create.Value);
        await WriteDiskManifestAsync(profile.Id, create.Value, cancellationToken);
        await _profileStore.SaveAsync(profile, cancellationToken);

        EmitManagerLog(LogLevel.Info, profile.Id, $"Created virtual disk '{create.Value.DisplayName}' at '{create.Value.Path}'.");
        EmitManagerEvent(profile.Id, "storage", "disk.created", $"Created {create.Value.Format} disk '{create.Value.DisplayName}'.");
        return BackendResult<VirtualDiskDefinition>.Ok(create.Value, "Virtual disk created and metadata saved.");
    }

    public async Task<BackendResult> AttachDiskAsync(
        VmProfile profile,
        VirtualDiskDefinition disk,
        CancellationToken cancellationToken = default)
    {
        if (!TryFindDisk(profile, disk.Id, out var existing))
        {
            return BackendResult.Fail("Disk metadata no longer exists for this VM.");
        }

        if (!CanChangeDiskAttachment(profile))
        {
            return BackendResult.Fail("Stop the VM before attaching disks.");
        }

        var validation = ValidateDiskForAttach(existing);
        if (validation is not null)
        {
            return BackendResult.Fail(validation);
        }

        existing.IsAttached = true;
        await _qemuAdapter.AttachDisk(profile.Id, existing, cancellationToken);
        await WriteDiskManifestAsync(profile.Id, existing, cancellationToken);
        await _profileStore.SaveAsync(profile, cancellationToken);

        EmitManagerLog(LogLevel.Info, profile.Id, $"Attached disk '{existing.DisplayName}'.");
        EmitManagerEvent(profile.Id, "storage", "disk.attached", $"Attached disk '{existing.DisplayName}'.");
        return BackendResult.Ok("Disk attached. Restart the VM to apply disk changes if it was already running.");
    }

    public async Task<BackendResult> DetachDiskAsync(
        VmProfile profile,
        VirtualDiskDefinition disk,
        CancellationToken cancellationToken = default)
    {
        if (!TryFindDisk(profile, disk.Id, out var existing))
        {
            return BackendResult.Fail("Disk metadata no longer exists for this VM.");
        }

        if (!CanChangeDiskAttachment(profile))
        {
            return BackendResult.Fail("Stop the VM before detaching disks.");
        }

        existing.IsAttached = false;
        await WriteDiskManifestAsync(profile.Id, existing, cancellationToken);
        await _profileStore.SaveAsync(profile, cancellationToken);

        EmitManagerLog(LogLevel.Warning, profile.Id, $"Detached disk '{existing.DisplayName}'.");
        EmitManagerEvent(profile.Id, "storage", "disk.detached", $"Detached disk '{existing.DisplayName}'.");
        return BackendResult.Ok("Disk detached from VM metadata. The backing file was preserved.");
    }

    public async Task<BackendResult> DeleteDiskAsync(
        VmProfile profile,
        VirtualDiskDefinition disk,
        bool deleteBackingFile,
        bool allowAttachedDelete,
        CancellationToken cancellationToken = default)
    {
        if (!TryFindDisk(profile, disk.Id, out var existing))
        {
            return BackendResult.Fail("Disk metadata no longer exists for this VM.");
        }

        if (!CanChangeDiskAttachment(profile))
        {
            return BackendResult.Fail("Stop the VM before deleting disk metadata.");
        }

        if (existing.IsAttached && !allowAttachedDelete)
        {
            return BackendResult.Fail("Disk is attached. Confirm detach/delete before removing it.");
        }

        var diskName = existing.DisplayName;
        var backingPath = existing.Path;

        profile.Disks.Remove(existing);
        await _profileStore.SaveAsync(profile, cancellationToken);
        TryDeleteDiskManifest(profile.Id, existing.Id);

        var backingDeleteMessage = deleteBackingFile
            ? TryDeleteBackingDisk(profile.Id, backingPath)
            : "Backing file preserved.";

        EmitManagerLog(LogLevel.Warning, profile.Id, $"Deleted disk metadata '{diskName}'. {backingDeleteMessage}");
        EmitManagerEvent(profile.Id, "storage", "disk.deleted", $"Deleted disk metadata '{diskName}'.");
        return BackendResult.Ok($"Disk metadata deleted. {backingDeleteMessage}");
    }

    public async Task<BackendResult> CloneDiskPlaceholderAsync(VmProfile profile, VirtualDiskDefinition disk, CancellationToken cancellationToken = default)
    {
        if (!TryFindDisk(profile, disk.Id, out var existing))
        {
            return BackendResult.Fail("Disk metadata no longer exists for this VM.");
        }

        if (!CanChangeDiskAttachment(profile))
        {
            return BackendResult.Fail("Stop the VM before cloning disks.");
        }

        var targetPath = Path.Combine(
            Paths.GetVmDiskDirectory(profile.Id),
            $"{SanitizeFileName(existing.DisplayName)}-clone-{DateTimeOffset.UtcNow:yyyyMMddHHmmss}.{GetDiskExtension(existing.Format)}");
        var result = await _qemuAdapter.CloneDisk(profile, existing, targetPath, cancellationToken);
        if (!result.Succeeded || result.Value is null)
        {
            return BackendResult.Fail(result.Message);
        }

        profile.Disks.Add(result.Value);
        await _profileStore.SaveAsync(profile, cancellationToken);
        await WriteDiskManifestAsync(profile.Id, result.Value, cancellationToken);
        EmitManagerLog(LogLevel.Info, profile.Id, $"Cloned disk '{existing.DisplayName}' to '{targetPath}'.");
        EmitManagerEvent(profile.Id, "storage", "disk.cloned", $"Cloned disk '{existing.DisplayName}'.");
        return BackendResult.Ok("Disk cloned and added as detached disk metadata.");
    }

    public Task<BackendResult> ResizeDiskPlaceholderAsync(VmProfile profile, VirtualDiskDefinition disk, CancellationToken cancellationToken = default)
    {
        var message = "Disk resize is intentionally a placeholder in MVP Task 8. Future implementation should use qemu-img resize with grow-only validation while the VM is stopped.";
        EmitManagerLog(LogLevel.Warning, profile.Id, $"{message} Target: {disk.Path}");
        EmitManagerEvent(profile.Id, "storage", "disk.resize.placeholder", $"Resize placeholder for '{disk.DisplayName}'.");
        return Task.FromResult(BackendResult.Ok(message));
    }

    public async Task<BackendResult> SaveConsoleModeAsync(VmProfile profile, ConsoleDisplayMode mode, CancellationToken cancellationToken = default)
    {
        if (!IsSupportedMvpConsoleMode(mode))
        {
            return BackendResult.Fail("MVP console supports only external window, external fullscreen, and headless log mode.");
        }

        profile.ConsoleMode = mode;
        await _profileStore.SaveAsync(profile, cancellationToken);
        EmitManagerLog(
            profile.State == VmPowerState.Stopped ? LogLevel.Info : LogLevel.Warning,
            profile.Id,
            profile.State == VmPowerState.Stopped
                ? $"Saved console mode '{mode}'."
                : $"Saved console mode '{mode}'. Restart the VM to apply display launch mode changes.");
        EmitManagerEvent(profile.Id, "console", "console.mode.saved", $"Console mode saved as {mode}.");
        return BackendResult.Ok(profile.State == VmPowerState.Stopped
            ? "Console mode saved."
            : "Console mode saved. Restart the VM to apply display launch mode changes.");
    }

    public async Task<BackendResult> ToggleFullscreenConsoleAsync(VmProfile profile, CancellationToken cancellationToken = default)
    {
        var nextMode = profile.ConsoleMode == ConsoleDisplayMode.ExternalFullscreen
            ? ConsoleDisplayMode.ExternalWindow
            : ConsoleDisplayMode.ExternalFullscreen;
        return await SaveConsoleModeAsync(profile, nextMode, cancellationToken);
    }

    public async Task<BackendResult> OpenConsoleAsync(VmProfile profile, CancellationToken cancellationToken = default)
    {
        if (GetBackendSelection(profile) != "qemu")
        {
            return BackendResult.Fail("The mock backend has no VM display. Select QEMU and start the VM to open an external display.");
        }

        if (profile.ConsoleMode == ConsoleDisplayMode.HeadlessLogsOnly)
        {
            return BackendResult.Fail("This VM is configured for headless log mode. Switch to external display mode and restart the VM.");
        }

        if (profile.State is VmPowerState.Stopped or VmPowerState.Crashed)
        {
            var start = await StartAsync(profile, cancellationToken);
            return start.Succeeded
                ? BackendResult.Ok("QEMU started. The external display window is owned by QEMU.")
                : start;
        }

        var status = await GetConsoleStatusAsync(profile, cancellationToken);
        return status.HasDisplayError
            ? BackendResult.Fail(status.DisplayError)
            : BackendResult.Ok("QEMU external display should already be open. If it is not visible, review fallback serial/log output.");
    }

    public async Task<BackendResult> SendCtrlAltDeleteAsync(VmProfile profile, CancellationToken cancellationToken = default)
    {
        if (GetBackendSelection(profile) != "qemu")
        {
            return BackendResult.Fail("Ctrl+Alt+Del injection is available only for QEMU-backed VMs in the MVP.");
        }

        var result = await _qemuAdapter.SendCtrlAltDelete(profile.Id, cancellationToken);
        EmitManagerLog(result.Succeeded ? LogLevel.Info : LogLevel.Error, profile.Id, result.Message);
        if (result.Succeeded)
        {
            EmitManagerEvent(profile.Id, "console", "console.ctrl_alt_del", "Sent Ctrl+Alt+Del through the QEMU monitor.");
        }

        return result;
    }

    public async Task<MvpConsoleStatus> GetConsoleStatusAsync(VmProfile profile, CancellationToken cancellationToken = default)
    {
        await RefreshProfileStateAsync(profile, cancellationToken);
        var backendId = GetBackendSelection(profile);
        var status = new MvpConsoleStatus
        {
            VmId = profile.Id,
            BackendId = backendId,
            Mode = profile.ConsoleMode,
            State = profile.State,
            IsHeadless = profile.ConsoleMode == ConsoleDisplayMode.HeadlessLogsOnly,
            IsFullscreenRequested = profile.ConsoleMode == ConsoleDisplayMode.ExternalFullscreen,
            RuntimeDirectory = Paths.GetVmRuntimeDirectory(profile.Id),
            SerialLogPath = Path.Combine(Paths.GetVmRuntimeDirectory(profile.Id), "serial.log")
        };

        status.SerialLogTail = ReadTextTail(status.SerialLogPath, 80);

        if (backendId != "qemu")
        {
            status.Status = "Mock backend has no graphical display.";
            status.Detail = "Use the QEMU backend for an external VM console. Mock VM state changes remain available for manager testing.";
            status.QemuLogTail = string.Join(Environment.NewLine, LoadRecentLogsForVm(profile.Id, 40).Select(FormatLogLine));
            return status;
        }

        var runtime = _qemuAdapter.GetRuntimeInfo(profile.Id);
        status.ProcessId = runtime?.ProcessId;
        status.MonitorPort = runtime?.LaunchPlan?.MonitorPort;
        status.RuntimeDirectory = runtime?.RuntimeDirectory ?? status.RuntimeDirectory;
        status.QemuLogPath = runtime?.LogPath ?? Path.Combine(status.RuntimeDirectory, "qemu.log");
        status.SerialLogPath = Path.Combine(status.RuntimeDirectory, "serial.log");
        status.QemuLogTail = ReadTextTail(status.QemuLogPath, 80);
        status.SerialLogTail = ReadTextTail(status.SerialLogPath, 80);
        status.IsExternalDisplayExpected = runtime?.ProcessId is not null && !status.IsHeadless;

        var displayError = FindDisplayError(status.QemuLogTail);
        if (!string.IsNullOrWhiteSpace(displayError))
        {
            status.HasDisplayError = true;
            status.DisplayError = displayError;
            status.Status = "Display startup error detected.";
            status.Detail = "QEMU reported a display-related error. Use fallback serial/log output and try headless mode or external window mode.";
            return status;
        }

        if (runtime?.ProcessId is not null)
        {
            status.Status = status.IsHeadless
                ? "Headless QEMU console is running."
                : "External QEMU display is expected to be open.";
            status.Detail = status.IsHeadless
                ? "Graphical output is disabled for this launch. Use serial and backend logs for fallback visibility."
                : $"QEMU process {runtime.ProcessId} owns the VM display window. Keyboard and mouse capture are handled by the QEMU window.";
            return status;
        }

        status.Status = profile.State == VmPowerState.Crashed
            ? "VM is crashed. No active display is available."
            : "VM is not running. No active display is available.";
        status.Detail = string.IsNullOrWhiteSpace(profile.LastError)
            ? "Start the VM in external display mode to open a QEMU display window."
            : profile.LastError;
        return status;
    }

    public async Task<BackendResult> StartAsync(VmProfile profile, CancellationToken cancellationToken = default)
    {
        profile.Automation ??= new VmAutomationSettings();
        NormalizeAutomation(profile.Automation);
        var automationValidation = AutomationService.ValidateAutomation(profile.Automation);
        if (automationValidation.Count > 0)
        {
            return BackendResult.Fail(string.Join(" ", automationValidation));
        }

        var preStart = await RunAutomationCommandAsync(profile, profile.Automation.PreStartCommand, "pre-start", cancellationToken);
        if (!preStart.Succeeded)
        {
            profile.State = VmPowerState.Crashed;
            profile.BootProgress = "Pre-start automation failed";
            profile.LastError = preStart.Message;
            await _profileStore.SaveAsync(profile, cancellationToken);
            return preStart;
        }

        if (GetBackendSelection(profile) == "qemu")
        {
            var diskResult = await EnsureQemuDisksAsync(profile, cancellationToken);
            if (!diskResult.Succeeded)
            {
                profile.State = VmPowerState.Crashed;
                profile.BootProgress = "QEMU disk preparation failed";
                profile.LastError = diskResult.Message;
                await _profileStore.SaveAsync(profile, cancellationToken);
                return BackendResult.Fail(diskResult.Message);
            }

            var start = await _qemuAdapter.Start(profile, cancellationToken);
            if (start.Succeeded && start.Value is not null)
            {
                ApplyRuntimeInfo(profile, start.Value);
                await _profileStore.SaveAsync(profile, cancellationToken);
                return BackendResult.Ok(start.Message);
            }

            profile.State = VmPowerState.Crashed;
            profile.BootProgress = "QEMU start failed";
            profile.LastError = start.Message;
            await _profileStore.SaveAsync(profile, cancellationToken);
            return BackendResult.Fail(start.Message);
        }

        var result = await _backend.StartVMAsync(profile.Id, cancellationToken);
        await RefreshProfileStateAsync(profile, cancellationToken);
        return result;
    }

    public async Task<BackendResult> StopAsync(VmProfile profile, CancellationToken cancellationToken = default)
    {
        profile.Automation ??= new VmAutomationSettings();
        NormalizeAutomation(profile.Automation);
        BackendResult result;
        if (GetBackendSelection(profile) == "qemu")
        {
            var qemuResult = await _qemuAdapter.Stop(profile.Id, TimeSpan.FromSeconds(profile.Automation.ShutdownTimeoutSeconds), cancellationToken);
            await RefreshProfileStateAsync(profile, cancellationToken);
            result = qemuResult;
        }
        else
        {
            result = await _backend.StopVMAsync(profile.Id, cancellationToken);
            await RefreshProfileStateAsync(profile, cancellationToken);
        }

        if (!result.Succeeded)
        {
            return result;
        }

        var postStop = await RunAutomationCommandAsync(profile, profile.Automation.PostStopCommand, "post-stop", cancellationToken);
        return postStop.Succeeded ? result : postStop;
    }

    public async Task<BackendResult> ForceStopAsync(VmProfile profile, CancellationToken cancellationToken = default)
    {
        if (GetBackendSelection(profile) != "qemu")
        {
            var result = await _backend.StopVMAsync(profile.Id, cancellationToken);
            await RefreshProfileStateAsync(profile, cancellationToken);
            return result;
        }

        var forceStop = await _qemuAdapter.ForceStop(profile.Id, cancellationToken);
        await RefreshProfileStateAsync(profile, cancellationToken);
        return forceStop;
    }

    public async Task<BackendResult> CleanupStaleRuntimeAsync(VmProfile profile, CancellationToken cancellationToken = default)
    {
        if (GetBackendSelection(profile) != "qemu")
        {
            return BackendResult.Ok("No QEMU runtime cleanup is needed for the mock backend.");
        }

        var cleanup = await _qemuAdapter.CleanupStaleLock(profile.Id, cancellationToken);
        await RefreshProfileStateAsync(profile, cancellationToken);
        return cleanup;
    }

    public async Task<BackendResult> RestartAsync(VmProfile profile, CancellationToken cancellationToken = default)
    {
        var stop = await StopAsync(profile, cancellationToken);
        if (!stop.Succeeded)
        {
            await RefreshProfileStateAsync(profile, cancellationToken);
            return stop;
        }

        var start = await StartAsync(profile, cancellationToken);
        await RefreshProfileStateAsync(profile, cancellationToken);
        return start.Succeeded ? BackendResult.Ok("VM restarted.") : start;
    }

    private async Task<IReadOnlyList<AutomationMaintenanceResult>> CleanupOldSnapshotsAsync(
        VmProfile profile,
        CancellationToken cancellationToken)
    {
        var results = new List<AutomationMaintenanceResult>();
        var retention = Math.Clamp(profile.Automation.SnapshotRetentionCount, 1, 50);
        var stale = ListSnapshots(profile)
            .Skip(retention)
            .ToList();

        if (stale.Count == 0)
        {
            return results;
        }

        if (profile.State != VmPowerState.Stopped)
        {
            var message = $"Skipped snapshot cleanup because VM is {profile.State}. Cleanup is offline-only.";
            EmitManagerLog(LogLevel.Warning, profile.Id, message);
            EmitManagerEvent(profile.Id, "automation", "automation.cleanup.skipped", message);
            results.Add(NewAutomationResult(profile, LogLevel.Warning, "cleanup", message));
            return results;
        }

        foreach (var snapshot in stale)
        {
            var delete = await DeleteSnapshotAsync(profile, snapshot, cancellationToken);
            var level = delete.Succeeded ? LogLevel.Warning : LogLevel.Error;
            var message = delete.Succeeded
                ? $"Auto-cleaned old snapshot '{snapshot.Name}'."
                : $"Could not auto-clean snapshot '{snapshot.Name}': {delete.Message}";
            EmitManagerLog(level, profile.Id, message);
            EmitManagerEvent(profile.Id, "automation", delete.Succeeded ? "automation.snapshot.cleaned" : "automation.snapshot.cleanup.failed", message);
            results.Add(NewAutomationResult(profile, level, "cleanup", message));
        }

        return results;
    }

    private async Task<AutomationMaintenanceResult?> CreateScheduledSnapshotIfDueAsync(
        VmProfile profile,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        if (profile.Automation.ScheduledSnapshotCadence == AutomationCadence.Disabled)
        {
            return null;
        }

        if (profile.State != VmPowerState.Stopped)
        {
            var skip = $"Scheduled snapshot skipped because VM is {profile.State}. Scheduled snapshots are offline-only.";
            EmitManagerLog(LogLevel.Warning, profile.Id, skip);
            EmitManagerEvent(profile.Id, "automation", "automation.snapshot.skipped", skip);
            return NewAutomationResult(profile, LogLevel.Warning, "scheduled snapshot", skip);
        }

        var key = "automation.lastScheduledSnapshot";
        var due = !profile.Metadata.TryGetValue(key, out var lastRaw)
            || !DateTimeOffset.TryParse(lastRaw, out var last)
            || now - last >= CadenceToInterval(profile.Automation.ScheduledSnapshotCadence);

        if (!due)
        {
            return null;
        }

        var result = await CreateSnapshotAsync(
            profile,
            $"Scheduled {now.ToLocalTime():yyyy-MM-dd HH-mm}",
            "Created by automation maintenance.",
            "scheduled, automation",
            cancellationToken);
        if (!result.Succeeded)
        {
            var failed = $"Scheduled snapshot failed: {result.Message}";
            EmitManagerLog(LogLevel.Error, profile.Id, failed);
            EmitManagerEvent(profile.Id, "automation", "automation.snapshot.failed", failed);
            return NewAutomationResult(profile, LogLevel.Error, "scheduled snapshot", failed);
        }

        profile.Metadata[key] = now.ToString("O");
        await _profileStore.SaveAsync(profile, cancellationToken);
        var message = $"Created scheduled snapshot '{result.Value?.Name}'.";
        EmitManagerLog(LogLevel.Info, profile.Id, message);
        EmitManagerEvent(profile.Id, "automation", "automation.snapshot.created", message);
        return NewAutomationResult(profile, LogLevel.Info, "scheduled snapshot", message);
    }

    private async Task<AutomationMaintenanceResult> RunAutoStartAsync(VmProfile profile, CancellationToken cancellationToken)
    {
        if (profile.State != VmPowerState.Stopped)
        {
            var skip = $"Auto-start skipped because VM is {profile.State}.";
            EmitManagerLog(LogLevel.Info, profile.Id, skip);
            EmitManagerEvent(profile.Id, "automation", "automation.autostart.skipped", skip);
            return NewAutomationResult(profile, LogLevel.Info, "auto-start", skip);
        }

        if (profile.Automation.StartupDelaySeconds > 0)
        {
            var delay = $"Auto-start waiting {profile.Automation.StartupDelaySeconds}s before starting.";
            EmitManagerLog(LogLevel.Info, profile.Id, delay);
            EmitManagerEvent(profile.Id, "automation", "automation.autostart.delay", delay);
            await Task.Delay(TimeSpan.FromSeconds(profile.Automation.StartupDelaySeconds), cancellationToken);
            await RefreshProfileStateAsync(profile, cancellationToken);
            if (profile.State != VmPowerState.Stopped)
            {
                var changed = $"Auto-start skipped after delay because VM is {profile.State}.";
                return NewAutomationResult(profile, LogLevel.Info, "auto-start", changed);
            }
        }

        var start = await StartAsync(profile, cancellationToken);
        var level = start.Succeeded ? LogLevel.Info : LogLevel.Error;
        var message = start.Succeeded ? "Auto-start completed." : $"Auto-start failed: {start.Message}";
        EmitManagerLog(level, profile.Id, message);
        EmitManagerEvent(profile.Id, "automation", start.Succeeded ? "automation.autostart.completed" : "automation.autostart.failed", message);
        return NewAutomationResult(profile, level, "auto-start", message);
    }

    private async Task<BackendResult> RunAutomationCommandAsync(
        VmProfile profile,
        string command,
        string phase,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(command))
        {
            return BackendResult.Ok($"{phase} command not configured.");
        }

        NormalizeAutomation(profile.Automation);
        var errors = AutomationService.ValidateAutomation(profile.Automation);
        if (errors.Count > 0)
        {
            return BackendResult.Fail(string.Join(" ", errors));
        }

        EmitManagerLog(LogLevel.Info, profile.Id, $"Running {phase} automation command.");
        EmitManagerEvent(profile.Id, "automation", $"automation.command.{phase}.started", $"Running {phase} command.");

        try
        {
            Paths.EnsureVmDirectories(profile.Id);
            var startInfo = new ProcessStartInfo
            {
                FileName = "powershell.exe",
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
                WorkingDirectory = Paths.GetVmRoot(profile.Id)
            };
            startInfo.ArgumentList.Add("-NoProfile");
            startInfo.ArgumentList.Add("-ExecutionPolicy");
            startInfo.ArgumentList.Add("Bypass");
            startInfo.ArgumentList.Add("-Command");
            startInfo.ArgumentList.Add(command);
            startInfo.Environment["AEGISVM_VM_ID"] = profile.Id.ToString("N");
            startInfo.Environment["AEGISVM_VM_NAME"] = profile.Name;
            startInfo.Environment["AEGISVM_VM_ROOT"] = Paths.GetVmRoot(profile.Id);

            using var process = Process.Start(startInfo);
            if (process is null)
            {
                return BackendResult.Fail($"{phase} automation command did not start.");
            }

            var stdoutTask = process.StandardOutput.ReadToEndAsync(cancellationToken);
            var stderrTask = process.StandardError.ReadToEndAsync(cancellationToken);
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(TimeSpan.FromSeconds(profile.Automation.CommandTimeoutSeconds));
            try
            {
                await process.WaitForExitAsync(timeout.Token);
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                TryKillProcess(process);
                var timeoutMessage = $"{phase} automation command timed out after {profile.Automation.CommandTimeoutSeconds}s.";
                EmitManagerLog(LogLevel.Error, profile.Id, timeoutMessage);
                EmitManagerEvent(profile.Id, "automation", $"automation.command.{phase}.timeout", timeoutMessage);
                return BackendResult.Fail(timeoutMessage);
            }

            var stdout = await stdoutTask;
            var stderr = await stderrTask;
            if (!string.IsNullOrWhiteSpace(stdout))
            {
                EmitManagerLog(LogLevel.Info, profile.Id, $"{phase} automation stdout: {TrimCommandOutput(stdout)}");
            }

            if (!string.IsNullOrWhiteSpace(stderr))
            {
                EmitManagerLog(process.ExitCode == 0 ? LogLevel.Warning : LogLevel.Error, profile.Id, $"{phase} automation stderr: {TrimCommandOutput(stderr)}");
            }

            if (process.ExitCode != 0)
            {
                var message = $"{phase} automation command exited with code {process.ExitCode}.";
                EmitManagerEvent(profile.Id, "automation", $"automation.command.{phase}.failed", message);
                return BackendResult.Fail(message);
            }

            EmitManagerLog(LogLevel.Info, profile.Id, $"{phase} automation command completed.");
            EmitManagerEvent(profile.Id, "automation", $"automation.command.{phase}.completed", $"{phase} command completed.");
            return BackendResult.Ok($"{phase} automation command completed.");
        }
        catch (Exception ex) when (ex is InvalidOperationException or IOException or UnauthorizedAccessException or System.ComponentModel.Win32Exception)
        {
            var message = $"{phase} automation command failed: {ex.Message}";
            EmitManagerLog(LogLevel.Error, profile.Id, message);
            EmitManagerEvent(profile.Id, "automation", $"automation.command.{phase}.failed", message);
            return BackendResult.Fail(message);
        }
    }

    private static void NormalizeAutomation(VmAutomationSettings automation)
    {
        automation.StartupDelaySeconds = Math.Clamp(automation.StartupDelaySeconds, 0, 600);
        automation.ShutdownTimeoutSeconds = Math.Clamp(automation.ShutdownTimeoutSeconds <= 0 ? 20 : automation.ShutdownTimeoutSeconds, 5, 300);
        automation.CommandTimeoutSeconds = Math.Clamp(automation.CommandTimeoutSeconds <= 0 ? 30 : automation.CommandTimeoutSeconds, 5, 300);
        automation.SnapshotRetentionCount = Math.Clamp(automation.SnapshotRetentionCount <= 0 ? 5 : automation.SnapshotRetentionCount, 1, 50);
        automation.PreStartCommand = automation.PreStartCommand.Trim();
        automation.PostStopCommand = automation.PostStopCommand.Trim();
    }

    private static TimeSpan CadenceToInterval(AutomationCadence cadence) => cadence switch
    {
        AutomationCadence.Hourly => TimeSpan.FromHours(1),
        AutomationCadence.Daily => TimeSpan.FromDays(1),
        AutomationCadence.Weekly => TimeSpan.FromDays(7),
        _ => TimeSpan.MaxValue
    };

    private static AutomationMaintenanceResult NewAutomationResult(
        VmProfile profile,
        LogLevel level,
        string action,
        string message)
    {
        return new AutomationMaintenanceResult
        {
            VmId = profile.Id,
            VmName = profile.Name,
            Level = level,
            Action = action,
            Message = message
        };
    }

    private static string TrimCommandOutput(string output)
    {
        var normalized = output.Replace("\r", string.Empty).Trim();
        return normalized.Length <= 600 ? normalized : normalized[^600..];
    }

    private static void TryKillProcess(Process process)
    {
        try
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
            }
        }
        catch (InvalidOperationException)
        {
        }
    }

    public async Task DeleteAsync(VmProfile profile, CancellationToken cancellationToken = default)
    {
        if (GetBackendSelection(profile) == "qemu")
        {
            await _qemuAdapter.Stop(profile.Id, cancellationToken);
        }

        await _backend.DeleteVMAsync(profile.Id, cancellationToken);
        await _profileStore.DeleteAsync(profile.Id, cancellationToken);
        EmitManagerLog(LogLevel.Warning, profile.Id, $"Deleted VM profile '{profile.Name}'.");
    }

    public async Task ExportProfileAsync(VmProfile profile, string targetPath, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(targetPath))
        {
            throw new ArgumentException("Export path is required.", nameof(targetPath));
        }

        var directory = Path.GetDirectoryName(targetPath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        await using var stream = File.Create(targetPath);
        await JsonSerializer.SerializeAsync(stream, profile, AegisJson.Options, cancellationToken);
        EmitManagerLog(LogLevel.Info, profile.Id, $"Exported VM profile '{profile.Name}' to '{targetPath}'.");
    }

    public async Task<VmProfile> ImportProfileAsync(string sourcePath, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(sourcePath) || !File.Exists(sourcePath))
        {
            throw new FileNotFoundException("Import profile file was not found.", sourcePath);
        }

        VmProfile? profile;
        try
        {
            await using var stream = File.OpenRead(sourcePath);
            profile = await JsonSerializer.DeserializeAsync<VmProfile>(stream, AegisJson.Options, cancellationToken);
        }
        catch (JsonException ex)
        {
            throw new InvalidOperationException($"Import profile JSON is invalid: {ex.Message}", ex);
        }

        if (profile is null)
        {
            throw new InvalidOperationException("Import profile JSON decoded to null.");
        }

        ValidateEditableFields(profile.Name, profile.Hardware.CpuCount, profile.Hardware.MemoryMb);
        profile.Id = Guid.NewGuid();
        profile.Name = $"{profile.Name} (Imported)";
        profile.CreatedAt = DateTimeOffset.UtcNow;
        profile.UpdatedAt = DateTimeOffset.UtcNow;
        Paths.EnsureVmDirectories(profile.Id);
        await _profileStore.SaveAsync(profile, cancellationToken);
        await WriteAllDiskManifestsAsync(profile, cancellationToken);
        await _backend.CreateVMAsync(profile, cancellationToken);
        EmitManagerLog(LogLevel.Info, profile.Id, $"Imported VM profile '{profile.Name}' from '{sourcePath}'.");
        return profile;
    }

    public Task<VmMetrics> GetMetricsAsync(VmProfile profile, CancellationToken cancellationToken = default)
    {
        return GetBackendSelection(profile) == "qemu"
            ? _qemuAdapter.QueryMetrics(profile.Id, cancellationToken)
            : _backend.GetMetricsAsync(profile.Id, cancellationToken);
    }

    public async Task RefreshRuntimeStatesAsync(IEnumerable<VmProfile> profiles, CancellationToken cancellationToken = default)
    {
        foreach (var profile in profiles)
        {
            await RefreshProfileStateAsync(profile, cancellationToken);
        }
    }

    public void RecordDesktopLog(LogLevel level, Guid? vmId, string message)
    {
        EmitLog(level, vmId, "desktop", message);
    }

    private async Task RefreshProfileStateAsync(VmProfile profile, CancellationToken cancellationToken)
    {
        var oldState = profile.State;
        var oldProgress = profile.BootProgress;
        var oldError = profile.LastError;
        VmMetrics? metrics = null;
        BackendCrashReport? crash = null;

        if (GetBackendSelection(profile) == "qemu")
        {
            crash = await _qemuAdapter.DetectCrash(profile.Id, cancellationToken);
            if (crash.HasCrashed)
            {
                profile.State = VmPowerState.Crashed;
                profile.BootProgress = crash.Kind == BackendCrashKind.StartFailed ? "QEMU start failed" : "QEMU exited unexpectedly";
                profile.LastError = crash.Message;
                metrics = new VmMetrics { VmId = profile.Id, State = VmPowerState.Crashed };
                _lastMetrics[profile.Id] = metrics;
            }
            else
            {
                metrics = await _qemuAdapter.QueryMetrics(profile.Id, cancellationToken);
                _lastMetrics[profile.Id] = metrics;
                profile.State = metrics.State;
                var runtimeInfo = _qemuAdapter.GetRuntimeInfo(profile.Id);
                profile.BootProgress = !string.IsNullOrWhiteSpace(runtimeInfo?.BootProgress)
                    ? runtimeInfo.BootProgress
                    : profile.State switch
                {
                    VmPowerState.Starting => "QEMU process is starting",
                    VmPowerState.Running => "QEMU process is running",
                    VmPowerState.Stopping => "QEMU process is stopping",
                    VmPowerState.Paused => "QEMU process is paused",
                    VmPowerState.Crashed => "QEMU process crashed",
                    _ => "Stopped"
                };
                if (profile.State != VmPowerState.Crashed)
                {
                    profile.LastError = string.Empty;
                }
            }
        }
        else
        {
            metrics = await _backend.GetMetricsAsync(profile.Id, cancellationToken);
            _lastMetrics[profile.Id] = metrics;
            profile.State = metrics.State;
            profile.BootProgress = profile.State switch
            {
                VmPowerState.Starting => "Mock backend is starting",
                VmPowerState.Running => "Mock backend is running",
                VmPowerState.Stopping => "Mock backend is stopping",
                VmPowerState.Paused => "Mock backend is paused",
                VmPowerState.Crashed => "Mock backend crashed",
                _ => "Stopped"
            };
            profile.LastError = profile.State == VmPowerState.Crashed ? profile.LastError : string.Empty;
        }

        var monitoringChanged = UpdateMonitoringState(profile, oldState, profile.State, metrics, crash);
        if (metrics is not null && (IsActiveState(metrics.State) || oldState != profile.State))
        {
            RecordMetric(profile, metrics);
        }

        if (oldState != profile.State || oldProgress != profile.BootProgress || oldError != profile.LastError || monitoringChanged)
        {
            await _profileStore.SaveAsync(profile, cancellationToken);
        }
    }

    private bool UpdateMonitoringState(
        VmProfile profile,
        VmPowerState oldState,
        VmPowerState newState,
        VmMetrics? metrics,
        BackendCrashReport? crash)
    {
        profile.Monitoring ??= new VmMonitoringState();
        var now = metrics?.Timestamp ?? DateTimeOffset.UtcNow;
        var monitoring = profile.Monitoring;
        var changed = false;

        if (oldState != newState)
        {
            monitoring.LastStateChangeAt = now;
            changed = true;
            EmitManagerEvent(profile.Id, "lifecycle", "vm.state.changed", $"State changed from {oldState} to {newState}.");
        }

        if (IsActiveState(newState) && monitoring.CurrentSessionStartedAt is null)
        {
            monitoring.CurrentSessionStartedAt = now;
            monitoring.LastStartedAt = now;
            changed = true;
        }

        if (oldState == VmPowerState.Starting && newState == VmPowerState.Running && monitoring.CurrentSessionStartedAt is { } startedAt)
        {
            monitoring.LastBootDuration = now - startedAt;
            changed = true;
        }

        if (IsActiveState(oldState) && !IsActiveState(newState) && monitoring.CurrentSessionStartedAt is { } sessionStartedAt)
        {
            monitoring.TotalUptime += now - sessionStartedAt;
            monitoring.CurrentSessionStartedAt = null;
            monitoring.LastStoppedAt = now;
            changed = true;
        }

        if (oldState != VmPowerState.Crashed && newState == VmPowerState.Crashed)
        {
            monitoring.CrashCount++;
            monitoring.LastCrashAt = crash?.Timestamp ?? now;
            _monitoringStore.AppendCrash(new VmCrashHistoryEntry
            {
                VmId = profile.Id,
                BackendId = GetBackendSelection(profile),
                Timestamp = crash?.Timestamp ?? now,
                Kind = crash?.Kind ?? BackendCrashKind.ProcessExited,
                Message = string.IsNullOrWhiteSpace(crash?.Message) ? profile.LastError : crash.Message,
                ExitCode = crash?.ExitCode,
                LogTail = crash?.LogTail ?? string.Empty
            });
            changed = true;
        }

        return changed;
    }

    private void RecordMetric(VmProfile profile, VmMetrics metrics)
    {
        profile.Monitoring ??= new VmMonitoringState();
        profile.Monitoring.RecentSamples ??= [];
        var sample = new VmMetricSample
        {
            Timestamp = metrics.Timestamp,
            CpuUsagePercent = metrics.CpuUsagePercent,
            MemoryUsagePercent = metrics.MemoryUsagePercent,
            DiskMbps = Math.Round(metrics.DiskReadMbps + metrics.DiskWriteMbps, 1),
            NetworkMbps = Math.Round(metrics.NetworkRxMbps + metrics.NetworkTxMbps, 1)
        };

        profile.Monitoring.RecentSamples.Add(sample);
        while (profile.Monitoring.RecentSamples.Count > 120)
        {
            profile.Monitoring.RecentSamples.RemoveAt(0);
        }

        _monitoringStore.AppendMetric(new VmMetricsHistoryRecord
        {
            VmId = profile.Id,
            VmName = profile.Name,
            BackendId = GetBackendSelection(profile),
            State = metrics.State,
            Timestamp = metrics.Timestamp,
            CpuUsagePercent = metrics.CpuUsagePercent,
            MemoryUsagePercent = metrics.MemoryUsagePercent,
            MemoryUsedMb = metrics.MemoryUsedMb,
            AssignedMemoryMb = profile.Hardware.MemoryMb,
            CpuCount = profile.Hardware.CpuCount,
            DiskReadMbps = metrics.DiskReadMbps,
            DiskWriteMbps = metrics.DiskWriteMbps,
            NetworkRxMbps = metrics.NetworkRxMbps,
            NetworkTxMbps = metrics.NetworkTxMbps,
            BootProgress = profile.BootProgress,
            LastError = profile.LastError
        });
    }

    private void RecordDiagnostics(BackendDiagnosticsReport report)
    {
        _monitoringStore.AppendDiagnostics(new VmDiagnosticsHistoryEntry
        {
            VmId = report.VmId,
            BackendId = report.BackendId,
            ObservedState = report.ObservedState,
            Timestamp = report.Timestamp,
            Severity = report.WorstSeverity,
            ErrorCount = report.Items.Count(item => item.Severity == BackendDiagnosticSeverity.Error),
            WarningCount = report.Items.Count(item => item.Severity == BackendDiagnosticSeverity.Warning),
            InfoCount = report.Items.Count(item => item.Severity == BackendDiagnosticSeverity.Info),
            ProcessId = report.ProcessId,
            HasRunningProcess = report.HasRunningProcess,
            BootTimeoutDetected = report.BootTimeoutDetected,
            Summary = report.Summary
        });
    }

    private void EmitManagerLog(LogLevel level, Guid? vmId, string message)
    {
        EmitLog(level, vmId, "manager", message);
    }

    private void EmitManagerEvent(Guid? vmId, string category, string name, string detail)
    {
        var evt = new VmEvent
        {
            VmId = vmId,
            Category = category,
            Name = name,
            Detail = detail
        };
        _monitoringStore.AppendEvent(evt);
        EventEmitted?.Invoke(this, evt);
    }

    private void ForwardBackendEvent(VmEvent evt)
    {
        _monitoringStore.AppendEvent(evt);
        EventEmitted?.Invoke(this, evt);
    }

    private void EmitLog(LogLevel level, Guid? vmId, string source, string message)
    {
        var entry = new VmLogEntry
        {
            Level = level,
            VmId = vmId,
            Source = source,
            Message = message
        };

        _logStore.Append(entry);
        LogEmitted?.Invoke(this, entry);
    }

    private async Task<BackendResult> EnsureQemuDisksAsync(VmProfile profile, CancellationToken cancellationToken)
    {
        foreach (var disk in profile.Disks.Where(disk => disk.IsAttached))
        {
            var validation = ValidateDiskForAttach(disk);
            if (validation is not null)
            {
                return BackendResult.Fail(validation);
            }

            if (File.Exists(disk.Path))
            {
                disk.SizeOnDiskBytes = new FileInfo(disk.Path).Length;
                await WriteDiskManifestAsync(profile.Id, disk, cancellationToken);
                continue;
            }

            if (disk.SizeOnDiskBytes > 0)
            {
                return BackendResult.Fail($"Attached disk is missing and will not be recreated because it previously existed: {disk.Path}");
            }

            var result = await _qemuAdapter.CreateDisk(profile, disk, cancellationToken);
            if (!result.Succeeded)
            {
                EmitManagerLog(LogLevel.Error, profile.Id, $"QEMU disk preparation failed: {result.Message}");
                return BackendResult.Fail(result.Message);
            }

            await WriteDiskManifestAsync(profile.Id, disk, cancellationToken);
        }

        return BackendResult.Ok("QEMU disks are ready.");
    }

    private async Task WriteDiskManifestAsync(Guid vmId, VirtualDiskDefinition disk, CancellationToken cancellationToken)
    {
        Paths.EnsureVmDirectories(vmId);
        var path = Paths.GetVmDiskMetadataPath(vmId, disk.Id);
        var tempPath = $"{path}.tmp";
        await using var stream = File.Create(tempPath);
        await JsonSerializer.SerializeAsync(stream, disk, AegisJson.Options, cancellationToken);
        await stream.FlushAsync(cancellationToken);
        stream.Close();
        File.Move(tempPath, path, overwrite: true);
    }

    private async Task WriteAllDiskManifestsAsync(VmProfile profile, CancellationToken cancellationToken)
    {
        foreach (var disk in profile.Disks)
        {
            await WriteDiskManifestAsync(profile.Id, disk, cancellationToken);
        }
    }

    private void TryDeleteDiskManifest(Guid vmId, Guid diskId)
    {
        var path = Paths.GetVmDiskMetadataPath(vmId, diskId);
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            EmitManagerLog(LogLevel.Warning, vmId, $"Disk metadata file could not be deleted: {ex.Message}");
        }
    }

    private void RefreshDiskMetadata(VmProfile profile)
    {
        foreach (var disk in profile.Disks)
        {
            if (File.Exists(disk.Path))
            {
                disk.SizeOnDiskBytes = new FileInfo(disk.Path).Length;
            }
        }
    }

    private bool TryFindDisk(VmProfile profile, Guid diskId, out VirtualDiskDefinition disk)
    {
        var existing = profile.Disks.FirstOrDefault(item => item.Id == diskId);
        if (existing is not null)
        {
            disk = existing;
            return true;
        }

        disk = null!;
        return false;
    }

    private string? ValidateDiskRequest(VmProfile profile, string name, long capacityGb, DiskFormat format, bool attach)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return "Disk name is required.";
        }

        if (NormalizeDiskName(name).Length > 120)
        {
            return "Disk name must be 120 characters or fewer.";
        }

        if (capacityGb < 1 || capacityGb > 4096)
        {
            return "Disk size must be between 1 GB and 4096 GB.";
        }

        if (!IsSupportedMvpDiskFormat(format))
        {
            return "MVP disk manager supports only qcow2 and raw formats.";
        }

        return attach && !CanChangeDiskAttachment(profile) ? "Stop the VM before creating and attaching a disk." : null;
    }

    private static string? ValidateDiskForAttach(VirtualDiskDefinition disk)
    {
        if (string.IsNullOrWhiteSpace(disk.Path))
        {
            return $"Disk '{disk.DisplayName}' has no backing path.";
        }

        return IsSupportedMvpDiskFormat(disk.Format)
            ? null
            : $"Disk '{disk.DisplayName}' uses unsupported MVP format '{disk.Format}'. Use qcow2 or raw.";
    }

    private static bool CanChangeDiskAttachment(VmProfile profile)
    {
        return profile.State is not (VmPowerState.Running or VmPowerState.Starting or VmPowerState.Stopping or VmPowerState.Paused);
    }

    private string CreateUniqueDiskPath(Guid vmId, string name, DiskFormat format)
    {
        var directory = Paths.GetVmDiskDirectory(vmId);
        Directory.CreateDirectory(directory);
        var extension = $".{GetDiskExtension(format)}";
        var safeName = SanitizeFileName(NormalizeDiskName(name));
        var candidate = Path.Combine(directory, $"{safeName}{extension}");
        var counter = 2;
        while (File.Exists(candidate))
        {
            candidate = Path.Combine(directory, $"{safeName}-{counter}{extension}");
            counter++;
        }

        return candidate;
    }

    private static string GetDiskExtension(DiskFormat format)
    {
        return format switch
        {
            DiskFormat.Raw => "raw",
            DiskFormat.Vhdx => "vhdx",
            _ => "qcow2"
        };
    }

    private static T CloneObject<T>(T value)
    {
        return JsonSerializer.Deserialize<T>(JsonSerializer.Serialize(value, AegisJson.Options), AegisJson.Options)
            ?? throw new InvalidOperationException($"Could not clone {typeof(T).Name}.");
    }

    private string TryDeleteBackingDisk(Guid vmId, string diskPath)
    {
        if (string.IsNullOrWhiteSpace(diskPath) || !File.Exists(diskPath))
        {
            return "Backing file was already missing.";
        }

        if (!IsOwnedDiskPath(vmId, diskPath))
        {
            return $"Backing file was preserved because it is outside the VM disk folder: {diskPath}";
        }

        try
        {
            File.Delete(diskPath);
            return "Backing file deleted.";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return $"Backing file was preserved because delete failed: {ex.Message}";
        }
    }

    private void TryDeletePartialClone(Guid vmId)
    {
        try
        {
            var vmRoot = Paths.GetVmRoot(vmId);
            if (Directory.Exists(vmRoot) && IsOwnedVmDirectory(vmRoot))
            {
                Directory.Delete(vmRoot, recursive: true);
            }

            var runtimeRoot = Paths.GetVmRuntimeDirectory(vmId);
            if (Directory.Exists(runtimeRoot) && IsOwnedRuntimeDirectory(runtimeRoot))
            {
                Directory.Delete(runtimeRoot, recursive: true);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            EmitManagerLog(LogLevel.Warning, vmId, $"Partial clone cleanup failed: {ex.Message}");
        }
    }

    private bool IsOwnedVmDirectory(string directory)
    {
        try
        {
            var root = Path.GetFullPath(Paths.VmDirectory);
            if (!root.EndsWith(Path.DirectorySeparatorChar))
            {
                root += Path.DirectorySeparatorChar;
            }

            var candidate = Path.GetFullPath(directory);
            return candidate.StartsWith(root, StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return false;
        }
    }

    private bool IsOwnedRuntimeDirectory(string directory)
    {
        try
        {
            var root = Path.GetFullPath(Paths.RuntimeDirectory);
            if (!root.EndsWith(Path.DirectorySeparatorChar))
            {
                root += Path.DirectorySeparatorChar;
            }

            var candidate = Path.GetFullPath(directory);
            return candidate.StartsWith(root, StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return false;
        }
    }

    private bool IsOwnedDiskPath(Guid vmId, string diskPath)
    {
        try
        {
            var root = Path.GetFullPath(Paths.GetVmDiskDirectory(vmId));
            if (!root.EndsWith(Path.DirectorySeparatorChar))
            {
                root += Path.DirectorySeparatorChar;
            }

            var metadataRoot = Path.GetFullPath(Paths.GetVmDiskMetadataDirectory(vmId));
            if (!metadataRoot.EndsWith(Path.DirectorySeparatorChar))
            {
                metadataRoot += Path.DirectorySeparatorChar;
            }

            var candidate = Path.GetFullPath(diskPath);
            return candidate.StartsWith(root, StringComparison.OrdinalIgnoreCase)
                && !candidate.StartsWith(metadataRoot, StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return false;
        }
    }

    private async Task WriteSnapshotManifestAsync(VmSnapshotDefinition snapshot, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(snapshot.Directory))
        {
            throw new InvalidOperationException("Snapshot directory is required before writing metadata.");
        }

        Directory.CreateDirectory(snapshot.Directory);
        var path = Path.Combine(snapshot.Directory, "snapshot.json");
        var tempPath = $"{path}.tmp";
        await using var stream = File.Create(tempPath);
        await JsonSerializer.SerializeAsync(stream, snapshot, AegisJson.Options, cancellationToken);
        await stream.FlushAsync(cancellationToken);
        stream.Close();
        File.Move(tempPath, path, overwrite: true);
    }

    private bool TryFindSnapshot(VmProfile profile, Guid snapshotId, out VmSnapshotDefinition snapshot)
    {
        var existing = profile.Snapshots.FirstOrDefault(item => item.Id == snapshotId && item.State != SnapshotState.Deleted);
        if (existing is not null)
        {
            snapshot = existing;
            return true;
        }

        snapshot = null!;
        return false;
    }

    private string TryDeleteSnapshotDirectory(Guid vmId, string snapshotDirectory)
    {
        if (string.IsNullOrWhiteSpace(snapshotDirectory) || !Directory.Exists(snapshotDirectory))
        {
            return string.Empty;
        }

        if (!IsOwnedSnapshotDirectory(vmId, snapshotDirectory))
        {
            return $"Snapshot metadata folder was left in place because it is outside the VM snapshot root: {snapshotDirectory}";
        }

        try
        {
            Directory.Delete(snapshotDirectory, recursive: true);
            return string.Empty;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return $"Snapshot metadata was removed from the profile, but folder cleanup failed: {ex.Message}";
        }
    }

    private bool IsOwnedSnapshotDirectory(Guid vmId, string snapshotDirectory)
    {
        try
        {
            var root = Path.GetFullPath(Paths.GetVmSnapshotRoot(vmId));
            if (!root.EndsWith(Path.DirectorySeparatorChar))
            {
                root += Path.DirectorySeparatorChar;
            }

            var candidate = Path.GetFullPath(snapshotDirectory);
            return candidate.StartsWith(root, StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return false;
        }
    }

    private static bool IsMetadataOnlySnapshot(VmSnapshotDefinition snapshot)
    {
        return string.Equals(snapshot.Kind, "MetadataOnly", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsQcow2InternalSnapshot(VmSnapshotDefinition snapshot)
    {
        return string.Equals(snapshot.Kind, "Qcow2Internal", StringComparison.OrdinalIgnoreCase);
    }

    private static string? ValidateSnapshotName(string name)
    {
        var normalized = NormalizeSnapshotName(name);
        return normalized.Length > 120 ? "Snapshot name must be 120 characters or fewer." : null;
    }

    private static string NormalizeSnapshotName(string name)
    {
        return string.IsNullOrWhiteSpace(name)
            ? $"Snapshot {DateTimeOffset.Now:yyyy-MM-dd HH-mm-ss}"
            : name.Trim();
    }

    private static string NormalizeSnapshotNotes(string notes)
    {
        return string.IsNullOrWhiteSpace(notes) ? string.Empty : notes.Trim();
    }

    private static List<string> NormalizeSnapshotTags(string tags)
    {
        if (string.IsNullOrWhiteSpace(tags))
        {
            return [];
        }

        return tags.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Select(tag => tag.Length > 32 ? tag[..32] : tag)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Take(12)
            .ToList();
    }

    private static bool IsSupportedMvpDiskFormat(DiskFormat format)
    {
        return format is DiskFormat.Qcow2 or DiskFormat.Raw;
    }

    private static string NormalizeDiskName(string name)
    {
        return string.IsNullOrWhiteSpace(name) ? "Data Disk" : name.Trim();
    }

    private static string SanitizeFileName(string value)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var safe = new string(value.Select(ch => invalid.Contains(ch) ? '-' : ch).ToArray()).Trim();
        return string.IsNullOrWhiteSpace(safe) ? "disk" : safe;
    }

    private static bool IsSupportedMvpConsoleMode(ConsoleDisplayMode mode)
    {
        return mode is ConsoleDisplayMode.ExternalWindow or ConsoleDisplayMode.ExternalFullscreen or ConsoleDisplayMode.HeadlessLogsOnly;
    }

    private void EnsureReleaseCandidateFolders()
    {
        Paths.EnsureCreated();
        Directory.CreateDirectory(Path.Combine(Paths.UpdateDirectory, "staging"));
        Directory.CreateDirectory(Path.Combine(Paths.UpdateDirectory, "manifests"));
        Directory.CreateDirectory(Path.Combine(Paths.ReleaseDirectory, "manifests"));
        Directory.CreateDirectory(Path.Combine(Paths.MigrationDirectory, "applied"));
        Directory.CreateDirectory(Path.Combine(Paths.MigrationDirectory, "settings-backups"));
        Directory.CreateDirectory(Path.Combine(Paths.ExportDirectory, "support"));
    }

    private static void EnsureNetworkDefaults(VmProfile profile)
    {
        profile.Network ??= new VmNetworkSettings();
        if (string.IsNullOrWhiteSpace(profile.Network.GuestIpHint))
        {
            profile.Network.GuestIpHint = "10.0.2.15";
        }

        if (string.IsNullOrWhiteSpace(profile.Network.HostBindAddress))
        {
            profile.Network.HostBindAddress = "127.0.0.1";
        }

        if (profile.Network.AdapterModel == default)
        {
            profile.Network.AdapterModel = profile.Tuning.NetworkAdapter;
        }
    }

    private static void EnsurePerformanceDefaults(VmProfile profile)
    {
        profile.Tuning ??= new VmTuningProfile();
        profile.Backend ??= new BackendPreference();
        if (profile.Tuning.DiskCacheMode == default)
        {
            profile.Tuning.DiskCacheMode = DiskCacheMode.Writeback;
        }
    }

    private void ApplyPerformanceProfileValues(VmProfile profile, PerformancePreset preset, bool updateHardware = true)
    {
        EnsurePerformanceDefaults(profile);
        var definition = _performanceProfileService.GetProfile(preset, profile.OsType);
        profile.Preset = preset;
        profile.Tuning.DiskCacheMode = definition.DiskCacheMode;
        profile.Backend.Acceleration = definition.AccelerationMode;
        profile.Backend.AllowTcgFallback = definition.AllowTcgFallback;
        profile.Metadata.Remove("performance.custom");

        if (updateHardware)
        {
            profile.Hardware.CpuCount = definition.RecommendedCpuCount;
            profile.Hardware.MemoryMb = definition.RecommendedMemoryMb;
        }
    }

    private static void AddNetworkSummaryDiagnostics(VmProfile profile, VirtualNetworkDefinition? network, NetworkDiagnosticsReport report)
    {
        if (profile.NetworkMode == NetworkMode.Disabled)
        {
            report.Items.Add(new NetworkDiagnosticItem
            {
                Status = DiagnosticStatus.Pass,
                Code = "network.disabled",
                Message = "Networking is disabled. QEMU will launch without a virtual NIC.",
                Recovery = "Choose NAT for outbound internet access."
            });
            return;
        }

        if (profile.NetworkMode == NetworkMode.Nat)
        {
            report.Items.Add(new NetworkDiagnosticItem
            {
                Status = DiagnosticStatus.Pass,
                Code = "nat.supported",
                Message = "QEMU user-mode NAT is supported without host drivers. Guest DHCP/DNS are provided by QEMU.",
                Recovery = "Use port forwarding for inbound host-to-guest access."
            });
        }
        else
        {
            report.Items.Add(new NetworkDiagnosticItem
            {
                Status = DiagnosticStatus.Fail,
                Code = "network.mode.gated",
                Message = $"{profile.NetworkMode} is modeled but not launchable in Beta Task 3 without future TAP/bridge provisioning.",
                Recovery = "Use NAT for reliable connectivity now, or Disabled for isolated tests."
            });
        }

        if (network is null)
        {
            report.Items.Add(new NetworkDiagnosticItem
            {
                Status = DiagnosticStatus.Warning,
                Code = "network.profile.missing",
                Message = "No virtual network profile is selected.",
                Recovery = "Select Default NAT."
            });
        }
        else if (network.Kind == VirtualNetworkKind.Nat && profile.NetworkMode != NetworkMode.Nat)
        {
            report.Items.Add(new NetworkDiagnosticItem
            {
                Status = DiagnosticStatus.Warning,
                Code = "network.profile.mode-mismatch",
                Message = $"Selected profile '{network.Name}' is NAT but VM mode is {profile.NetworkMode}.",
                Recovery = "Use a profile matching the VM network mode."
            });
        }
    }

    private static void AddPortRuleDiagnostics(VmProfile profile, PortForwardRule rule, NetworkDiagnosticsReport report)
    {
        var validation = ValidatePortForwardRule(profile, rule);
        if (validation is not null)
        {
            report.Items.Add(new NetworkDiagnosticItem
            {
                Status = DiagnosticStatus.Fail,
                Code = "port.rule.invalid",
                Message = validation,
                Recovery = "Edit or remove the invalid port forwarding rule."
            });
            return;
        }

        if (profile.NetworkMode != NetworkMode.Nat)
        {
            report.Items.Add(new NetworkDiagnosticItem
            {
                Status = DiagnosticStatus.Warning,
                Code = "port.rule.ignored",
                Message = $"Port rule '{rule.Name}' is configured but only NAT mode applies QEMU host forwarding.",
                Recovery = "Switch to NAT or remove the rule."
            });
            return;
        }

        var portAvailable = IsHostPortAvailable(rule.Protocol, rule.HostAddress, rule.HostPort);
        report.Items.Add(new NetworkDiagnosticItem
        {
            Status = portAvailable || profile.State == VmPowerState.Running ? DiagnosticStatus.Pass : DiagnosticStatus.Fail,
            Code = portAvailable ? "port.available" : "port.conflict",
            Message = portAvailable
                ? $"Host {rule.Protocol}:{rule.HostAddress}:{rule.HostPort} can be reserved for guest {rule.GuestAddress}:{rule.GuestPort}."
                : $"Host port {rule.HostAddress}:{rule.HostPort} is already in use.",
            Recovery = portAvailable
                ? "Start or restart the VM to apply this rule."
                : "Choose another host port or stop the process using the port."
        });
    }

    private static string? ValidatePortForwardRule(VmProfile profile, PortForwardRule rule)
    {
        var protocol = string.IsNullOrWhiteSpace(rule.Protocol) ? string.Empty : rule.Protocol.Trim().ToLowerInvariant();
        if (protocol is not "tcp" and not "udp")
        {
            return "Port forwarding protocol must be tcp or udp.";
        }

        if (rule.HostPort < 1 || rule.HostPort > 65535 || rule.GuestPort < 1 || rule.GuestPort > 65535)
        {
            return "Host and guest ports must be between 1 and 65535.";
        }

        if (!IPAddress.TryParse(rule.HostAddress, out var hostAddress) || hostAddress.AddressFamily != AddressFamily.InterNetwork)
        {
            return $"Host bind address must be an IPv4 address: {rule.HostAddress}";
        }

        if (!IPAddress.TryParse(rule.GuestAddress, out var guestAddress) || guestAddress.AddressFamily != AddressFamily.InterNetwork)
        {
            return $"Guest address must be an IPv4 address: {rule.GuestAddress}";
        }

        var duplicate = profile.Network.PortForwards.Any(existing =>
            existing.Id != rule.Id &&
            existing.Enabled &&
            string.Equals(existing.Protocol, protocol, StringComparison.OrdinalIgnoreCase) &&
            string.Equals(existing.HostAddress, rule.HostAddress, StringComparison.OrdinalIgnoreCase) &&
            existing.HostPort == rule.HostPort);
        return duplicate ? $"Another enabled rule already uses {protocol}:{rule.HostAddress}:{rule.HostPort}." : null;
    }

    private static string NormalizeProtocol(string protocol)
    {
        return string.Equals(protocol, "udp", StringComparison.OrdinalIgnoreCase) ? "udp" : "tcp";
    }

    private static VirtualNetworkKind MapNetworkModeToVirtualKind(NetworkMode mode)
    {
        return mode switch
        {
            NetworkMode.HostOnly => VirtualNetworkKind.HostOnly,
            NetworkMode.Bridged => VirtualNetworkKind.Bridged,
            NetworkMode.Internal => VirtualNetworkKind.IsolatedLab,
            _ => VirtualNetworkKind.Nat
        };
    }

    private static bool IsHostPortAvailable(string protocol, string host, int port)
    {
        try
        {
            var address = IPAddress.TryParse(host, out var parsed) ? parsed : IPAddress.Loopback;
            if (NormalizeProtocol(protocol) == "udp")
            {
                using var udp = new UdpClient(new IPEndPoint(address, port));
                return true;
            }

            using var listener = new TcpListener(address, port);
            listener.Start();
            return true;
        }
        catch (SocketException)
        {
            return false;
        }
    }

    private void PreserveCorruptSettingsFile(string reason)
    {
        try
        {
            if (!File.Exists(Paths.SettingsPath))
            {
                return;
            }

            Directory.CreateDirectory(Paths.BackupDirectory);
            var target = Path.Combine(Paths.BackupDirectory, $"settings-corrupt-{DateTimeOffset.UtcNow:yyyyMMdd-HHmmss}.json");
            File.Copy(Paths.SettingsPath, target, overwrite: false);
            EmitManagerLog(LogLevel.Warning, null, $"Copied corrupt settings to '{target}'. Reason: {reason}");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            EmitManagerLog(LogLevel.Warning, null, $"Could not preserve corrupt settings file: {ex.Message}");
        }
    }

    private static void NormalizeSettings(MvpAppSettings settings)
    {
        settings.SchemaVersion = Math.Max(MvpAppSettings.CurrentSchemaVersion, settings.SchemaVersion);
        settings.PreferredBackend = IsSupportedMvpBackend(settings.PreferredBackend)
            ? NormalizeBackendId(settings.PreferredBackend)
            : "mock";
        settings.QemuSystemPath = settings.QemuSystemPath.Trim();
        settings.QemuImgPath = settings.QemuImgPath.Trim();
        settings.UpdateChannel = string.IsNullOrWhiteSpace(settings.UpdateChannel)
            ? "alpha"
            : settings.UpdateChannel.Trim().ToLowerInvariant();
        if (settings.UpdateChannel is not ("alpha" or "beta" or "stable"))
        {
            settings.UpdateChannel = "alpha";
        }

        settings.InstallMode = string.IsNullOrWhiteSpace(settings.InstallMode)
            ? "installed"
            : settings.InstallMode.Trim().ToLowerInvariant();
        if (settings.InstallMode is not ("installed" or "portable" or "custom"))
        {
            settings.InstallMode = "installed";
        }

        settings.LastKnownDataRoot = settings.LastKnownDataRoot.Trim();
    }

    private void StampInstallContext(MvpAppSettings settings)
    {
        settings.InstallMode = GetInstallMode();
        settings.LastKnownDataRoot = Paths.RootDirectory;
    }

    private static string GetInstallMode()
    {
        if (!string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("AEGISVM_HOME")))
        {
            return "custom";
        }

        var portableMarker = Path.Combine(AppContext.BaseDirectory, "portable.aegisvm");
        return File.Exists(portableMarker) ? "portable" : "installed";
    }

    private static void ApplySettingsEnvironment(MvpAppSettings settings)
    {
        if (!string.IsNullOrWhiteSpace(settings.QemuSystemPath))
        {
            Environment.SetEnvironmentVariable("AEGISVM_QEMU_PATH", settings.QemuSystemPath);
        }

        if (!string.IsNullOrWhiteSpace(settings.QemuImgPath))
        {
            Environment.SetEnvironmentVariable("AEGISVM_QEMU_IMG_PATH", settings.QemuImgPath);
        }
    }

    private static bool IsActiveState(VmPowerState state)
    {
        return state is VmPowerState.Starting or VmPowerState.Running or VmPowerState.Paused or VmPowerState.Stopping;
    }

    private VmMetricsSummary BuildMetricsSummary(VmProfile profile, IReadOnlyList<VmMetricsHistoryRecord> samples)
    {
        profile.Monitoring ??= new VmMonitoringState();
        var sessionUptime = GetCurrentSessionUptime(profile, DateTimeOffset.UtcNow);
        return new VmMetricsSummary
        {
            VmId = profile.Id,
            VmName = profile.Name,
            BackendId = GetBackendSelection(profile),
            CurrentState = profile.State,
            TotalUptime = profile.Monitoring.TotalUptime + sessionUptime,
            CurrentSessionUptime = sessionUptime,
            LastBootDuration = profile.Monitoring.LastBootDuration,
            CrashCount = profile.Monitoring.CrashCount,
            LastCrashAt = profile.Monitoring.LastCrashAt,
            SampleCount = samples.Count,
            AverageCpuPercent = samples.Count == 0 ? 0 : Math.Round(samples.Average(sample => sample.CpuUsagePercent), 1),
            PeakCpuPercent = samples.Count == 0 ? 0 : Math.Round(samples.Max(sample => sample.CpuUsagePercent), 1),
            AverageMemoryPercent = samples.Count == 0 ? 0 : Math.Round(samples.Average(sample => sample.MemoryUsagePercent), 1),
            PeakMemoryPercent = samples.Count == 0 ? 0 : Math.Round(samples.Max(sample => sample.MemoryUsagePercent), 1),
            PeakDiskWriteMbps = samples.Count == 0 ? 0 : Math.Round(samples.Max(sample => sample.DiskWriteMbps), 1),
            PeakNetworkMbps = samples.Count == 0 ? 0 : Math.Round(samples.Max(sample => sample.NetworkRxMbps + sample.NetworkTxMbps), 1),
            LastMetricAt = samples.Count == 0 ? null : samples.Max(sample => sample.Timestamp)
        };
    }

    private static TimeSpan GetCurrentSessionUptime(VmProfile profile, DateTimeOffset now)
    {
        if (!IsActiveState(profile.State) || profile.Monitoring?.CurrentSessionStartedAt is not { } startedAt)
        {
            return TimeSpan.Zero;
        }

        return now > startedAt ? now - startedAt : TimeSpan.Zero;
    }

    private static void AddDirectoryToArchive(
        ZipArchive archive,
        string sourceDirectory,
        string archiveRoot,
        List<string> included,
        IReadOnlyList<string> patterns)
    {
        if (!Directory.Exists(sourceDirectory))
        {
            return;
        }

        foreach (var pattern in patterns)
        {
            foreach (var file in Directory.GetFiles(sourceDirectory, pattern, SearchOption.TopDirectoryOnly))
            {
                var relativeName = $"{archiveRoot}/{Path.GetFileName(file)}";
                archive.CreateEntryFromFile(file, relativeName, CompressionLevel.Optimal);
                included.Add(relativeName);
            }
        }
    }

    private static string FormatLogLine(VmLogEntry entry)
    {
        return $"{entry.Timestamp:HH:mm:ss} [{entry.Level}] {entry.Source}: {entry.Message}";
    }

    private static string ReadTextTail(string path, int maxLines)
    {
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
        {
            return string.Empty;
        }

        try
        {
            return string.Join(Environment.NewLine, File.ReadLines(path).TakeLast(maxLines));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return $"Could not read log file: {ex.Message}";
        }
    }

    private static string FindDisplayError(string logText)
    {
        if (string.IsNullOrWhiteSpace(logText))
        {
            return string.Empty;
        }

        string[] markers =
        [
            "gtk initialization failed",
            "could not initialize sdl",
            "could not open display",
            "display initialization failed",
            "failed to initialize display",
            "unable to init server",
            "no available video device"
        ];

        var lines = logText.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        foreach (var line in lines.Reverse())
        {
            if (markers.Any(marker => line.Contains(marker, StringComparison.OrdinalIgnoreCase)))
            {
                return line;
            }
        }

        return string.Empty;
    }

    private static void ApplyRuntimeInfo(VmProfile profile, BackendRuntimeInfo runtime)
    {
        profile.State = runtime.State;
        profile.BootProgress = runtime.BootProgress;
        profile.LastError = string.Empty;
    }

    private static void ValidateEditableFields(string name, int cpuCount, int memoryMb)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("VM name is required.", nameof(name));
        }

        if (cpuCount < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(cpuCount), "CPU count must be at least 1.");
        }

        if (memoryMb < 512)
        {
            throw new ArgumentOutOfRangeException(nameof(memoryMb), "Memory must be at least 512 MB.");
        }
    }

    private static void ValidateIsoPath(string? isoPath)
    {
        if (string.IsNullOrWhiteSpace(isoPath))
        {
            return;
        }

        if (!isoPath.EndsWith(".iso", StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException("ISO path must point to a .iso file.", nameof(isoPath));
        }

        if (!File.Exists(isoPath))
        {
            throw new FileNotFoundException("ISO path does not exist.", isoPath);
        }

        try
        {
            var info = new FileInfo(isoPath);
            if (info.Length < 8L * 1024 * 1024)
            {
                throw new ArgumentException("ISO file is unusually small and is unlikely to be bootable.", nameof(isoPath));
            }

            using var stream = File.Open(isoPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            if (stream.Length == 0)
            {
                throw new ArgumentException("ISO file is empty.", nameof(isoPath));
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new IOException($"ISO file could not be read: {ex.Message}", ex);
        }
    }

    private static OsType InferOsType(string guestOs)
    {
        if (guestOs.Contains("Windows 11", StringComparison.OrdinalIgnoreCase))
        {
            return OsType.Windows11;
        }

        if (guestOs.Contains("Windows 10", StringComparison.OrdinalIgnoreCase))
        {
            return OsType.Windows10;
        }

        if (guestOs.Contains("Ubuntu", StringComparison.OrdinalIgnoreCase))
        {
            return OsType.Ubuntu;
        }

        if (guestOs.Contains("Linux", StringComparison.OrdinalIgnoreCase))
        {
            return OsType.OtherLinux;
        }

        return OsType.Other;
    }

    private static string FormatOsName(OsType osType)
    {
        return osType switch
        {
            OsType.Windows11 => "Windows 11",
            OsType.Windows10 => "Windows 10",
            OsType.OtherLinux => "Linux",
            _ => osType.ToString()
        };
    }

    private static bool IsSupportedMvpBackend(string backendId)
    {
        var normalized = NormalizeBackendId(backendId);
        return normalized is "mock" or "qemu";
    }

    private static string NormalizeBackendId(string backendId)
    {
        return backendId.Trim().Equals("qemu-preview", StringComparison.OrdinalIgnoreCase)
            ? "qemu"
            : backendId.Trim().ToLowerInvariant();
    }
}
