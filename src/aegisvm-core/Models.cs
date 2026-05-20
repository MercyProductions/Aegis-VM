using System.Text.Json.Serialization;

namespace AegisVM.Core;

public enum VmPowerState
{
    Stopped,
    Starting,
    Running,
    Paused,
    Crashed,
    Stopping
}

public enum NetworkMode
{
    Nat,
    HostOnly,
    Internal,
    Bridged,
    Disabled
}

public enum BackendProvider
{
    Auto,
    Qemu,
    Whpx,
    HyperV,
    AegisVMCore
}

public enum BackendFallbackPolicy
{
    Disabled,
    PreferAcceleration,
    CompatibilityFirst
}

public enum AccelerationMode
{
    Auto,
    Whpx,
    Tcg,
    HyperV,
    Native
}

public enum DiskCacheMode
{
    Writeback,
    Writethrough,
    None,
    Unsafe
}

public enum StorageController
{
    Nvme,
    Sata,
    VirtioScsi,
    VirtioBlock
}

public enum NetworkAdapterModel
{
    E1000,
    VirtioNet,
    Rtl8139,
    VmXnet3
}

public enum GpuMode
{
    Basic,
    VirtioGpu,
    Qxl,
    RamFb,
    PassthroughFuture
}

public enum BootDevice
{
    Disk,
    CdRom,
    Network
}

public enum VirtualNetworkKind
{
    Nat,
    Bridged,
    HostOnly,
    IsolatedLab
}

public enum DiskBus
{
    Nvme,
    Sata,
    VirtioBlock
}

public enum DiskFormat
{
    Qcow2,
    Raw,
    Vhdx
}

public enum OsType
{
    Windows11,
    Windows10,
    Ubuntu,
    Debian,
    Fedora,
    OtherLinux,
    Other
}

public enum FirmwareMode
{
    Uefi,
    Bios
}

public enum PerformancePreset
{
    LowResource,
    Balanced,
    Performance,
    DeveloperMode,
    GamingTestMode
}

public enum ConsoleDisplayMode
{
    ExternalWindow,
    ExternalFullscreen,
    HeadlessLogsOnly
}

public enum SnapshotState
{
    Ready,
    Restoring,
    Broken,
    Deleted
}

public enum ValidationSeverity
{
    Info,
    Warning,
    Error
}

public enum DiagnosticStatus
{
    Pass,
    Warning,
    Fail,
    Unknown
}

public enum AutomationCadence
{
    Disabled,
    Hourly,
    Daily,
    Weekly
}

public enum LogLevel
{
    Trace,
    Info,
    Warning,
    Error
}

public sealed class VmProfile
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "New VM";
    public string GuestOs { get; set; } = "Windows 11";
    public OsType OsType { get; set; } = OsType.Windows11;
    public PerformancePreset Preset { get; set; } = PerformancePreset.Balanced;
    public ConsoleDisplayMode ConsoleMode { get; set; } = ConsoleDisplayMode.ExternalWindow;
    public BackendPreference Backend { get; set; } = new();
    public VmTuningProfile Tuning { get; set; } = new();
    public VmNetworkSettings Network { get; set; } = new();
    public VmAutomationSettings Automation { get; set; } = new();
    public VmMonitoringState Monitoring { get; set; } = new();
    public string TemplateId { get; set; } = string.Empty;
    public VmHardwareProfile Hardware { get; set; } = new();
    public List<VirtualDiskDefinition> Disks { get; set; } = [];
    public string? IsoPath { get; set; }
    public NetworkMode NetworkMode { get; set; } = NetworkMode.Nat;
    public VmPowerState State { get; set; } = VmPowerState.Stopped;
    public List<VmSnapshotDefinition> Snapshots { get; set; } = [];
    public string BootProgress { get; set; } = "Stopped";
    public string LastError { get; set; } = string.Empty;
    public Dictionary<string, string> Metadata { get; set; } = [];
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;

    [JsonIgnore]
    public string PrimaryDiskSummary
    {
        get
        {
            var disk = Disks.FirstOrDefault();
            return disk is null ? "No disk" : $"{disk.DisplayName} ({disk.CapacityGb} GB, {disk.Bus})";
        }
    }

    [JsonIgnore]
    public string IsoDisplay => string.IsNullOrWhiteSpace(IsoPath) ? "None" : Path.GetFileName(IsoPath);

    [JsonIgnore]
    public string CpuMemorySummary => $"{Hardware.CpuCount} vCPU / {Hardware.MemoryMb} MB";
}

public sealed class VmHardwareProfile
{
    public int CpuCount { get; set; } = 2;
    public int MemoryMb { get; set; } = 4096;
    public FirmwareMode FirmwareMode { get; set; } = FirmwareMode.Uefi;
    public bool EnableUefi { get; set; } = true;
    public bool EnableSecureBoot { get; set; }
}

public sealed class BackendPreference
{
    public BackendProvider Provider { get; set; } = BackendProvider.Auto;
    public BackendFallbackPolicy FallbackPolicy { get; set; } = BackendFallbackPolicy.PreferAcceleration;
    public AccelerationMode Acceleration { get; set; } = AccelerationMode.Auto;
    public bool AllowTcgFallback { get; set; } = true;
}

public sealed class VmTuningProfile
{
    public string CpuAffinityMask { get; set; } = string.Empty;
    public bool EnableIoThreads { get; set; } = true;
    public bool EnableRamBallooning { get; set; }
    public DiskCacheMode DiskCacheMode { get; set; } = DiskCacheMode.Writeback;
    public StorageController StorageController { get; set; } = StorageController.Nvme;
    public NetworkAdapterModel NetworkAdapter { get; set; } = NetworkAdapterModel.E1000;
    public GpuMode GpuMode { get; set; } = GpuMode.Basic;
    public List<BootDevice> BootPriority { get; set; } = [BootDevice.CdRom, BootDevice.Disk, BootDevice.Network];
    public bool EnableHyperVEnlightenments { get; set; } = true;
}

public sealed class VmNetworkSettings
{
    public string NetworkProfileId { get; set; } = string.Empty;
    public NetworkAdapterModel AdapterModel { get; set; } = NetworkAdapterModel.E1000;
    public bool DhcpEnabled { get; set; } = true;
    public bool DnsEnabled { get; set; } = true;
    public string GuestIpHint { get; set; } = "10.0.2.15";
    public string HostBindAddress { get; set; } = "127.0.0.1";
    public string HostOnlyAdapterName { get; set; } = string.Empty;
    public string BridgeAdapterName { get; set; } = string.Empty;
    public List<PortForwardRule> PortForwards { get; set; } = [];
}

public sealed class VirtualDiskDefinition
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string DisplayName { get; set; } = "System Disk";
    public string Path { get; set; } = string.Empty;
    public long CapacityGb { get; set; } = 80;
    public DiskFormat Format { get; set; } = DiskFormat.Qcow2;
    public DiskBus Bus { get; set; } = DiskBus.Nvme;
    public bool IsSparse { get; set; } = true;
    public bool IsAttached { get; set; } = true;
    public long SizeOnDiskBytes { get; set; }
    public string Notes { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    [JsonIgnore]
    public string SizeOnDiskDisplay => SizeOnDiskBytes <= 0 ? "Not created" : $"{SizeOnDiskBytes / 1024d / 1024d / 1024d:0.00} GB";
}

public sealed class VmSnapshotDefinition
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "Snapshot";
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public string Kind { get; set; } = "DiskCopy";
    public SnapshotState State { get; set; } = SnapshotState.Ready;
    public VmPowerState SourceState { get; set; } = VmPowerState.Stopped;
    public string Notes { get; set; } = string.Empty;
    public List<string> Tags { get; set; } = [];
    public string Directory { get; set; } = string.Empty;
    public List<VmSnapshotDisk> Disks { get; set; } = [];
    public string BackendSnapshotId { get; set; } = string.Empty;
    public long StorageBytes { get; set; }
    public DateTimeOffset? LastVerifiedAt { get; set; }
    public string LastIntegrityStatus { get; set; } = "Not checked";
    public string RestoreFailureRecoveryPath { get; set; } = string.Empty;

    [JsonIgnore]
    public string TagsDisplay => Tags.Count == 0 ? "-" : string.Join(", ", Tags);

    [JsonIgnore]
    public string StorageDisplay => StorageBytes <= 0 ? "Shared/unknown" : $"{StorageBytes / 1024d / 1024d / 1024d:0.00} GB";
}

public sealed class VmSnapshotDisk
{
    public Guid DiskId { get; set; }
    public string OriginalPath { get; set; } = string.Empty;
    public string SnapshotPath { get; set; } = string.Empty;
    public string SnapshotMode { get; set; } = "DiskCopy";
    public string BackendSnapshotId { get; set; } = string.Empty;
    public long CapacityGb { get; set; }
    public DiskFormat Format { get; set; } = DiskFormat.Qcow2;
    public long SizeOnDiskBytes { get; set; }
    public string IntegrityStatus { get; set; } = "Not checked";
}

public sealed class VmMetrics
{
    public Guid VmId { get; set; }
    public VmPowerState State { get; set; } = VmPowerState.Stopped;
    public double CpuUsagePercent { get; set; }
    public double MemoryUsagePercent { get; set; }
    public long MemoryUsedMb { get; set; }
    public double DiskReadMbps { get; set; }
    public double DiskWriteMbps { get; set; }
    public double NetworkRxMbps { get; set; }
    public double NetworkTxMbps { get; set; }
    public DateTimeOffset Timestamp { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class VmAutomationSettings
{
    public bool AutoStart { get; set; }
    public string PreStartCommand { get; set; } = string.Empty;
    public string PostStopCommand { get; set; } = string.Empty;
    public AutomationCadence ScheduledSnapshotCadence { get; set; } = AutomationCadence.Disabled;
    public int SnapshotRetentionCount { get; set; } = 5;
    public bool AutoCleanOldSnapshots { get; set; } = true;
    public int StartupDelaySeconds { get; set; }
    public int ShutdownTimeoutSeconds { get; set; } = 20;
    public int CommandTimeoutSeconds { get; set; } = 30;
    public DateTimeOffset? LastMaintenanceRunAt { get; set; }
}

public sealed class VmMonitoringState
{
    public DateTimeOffset? LastStartedAt { get; set; }
    public DateTimeOffset? LastStoppedAt { get; set; }
    public DateTimeOffset? CurrentSessionStartedAt { get; set; }
    public DateTimeOffset? LastStateChangeAt { get; set; }
    public TimeSpan TotalUptime { get; set; }
    public TimeSpan LastBootDuration { get; set; }
    public int CrashCount { get; set; }
    public DateTimeOffset? LastCrashAt { get; set; }
    public List<VmMetricSample> RecentSamples { get; set; } = [];
}

public sealed class VmMetricSample
{
    public DateTimeOffset Timestamp { get; set; } = DateTimeOffset.UtcNow;
    public double CpuUsagePercent { get; set; }
    public double MemoryUsagePercent { get; set; }
    public double DiskMbps { get; set; }
    public double NetworkMbps { get; set; }
}

public sealed class VmLogEntry
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTimeOffset Timestamp { get; set; } = DateTimeOffset.UtcNow;
    public LogLevel Level { get; set; } = LogLevel.Info;
    public Guid? VmId { get; set; }
    public string Source { get; set; } = "platform";
    public string Message { get; set; } = string.Empty;
}

public sealed class VmEvent
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTimeOffset Timestamp { get; set; } = DateTimeOffset.UtcNow;
    public Guid? VmId { get; set; }
    public string Category { get; set; } = "lifecycle";
    public string Name { get; set; } = string.Empty;
    public string Detail { get; set; } = string.Empty;
}

public sealed class VmValidationIssue
{
    public ValidationSeverity Severity { get; set; } = ValidationSeverity.Info;
    public string Code { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
}

public sealed class DiagnosticCheckResult
{
    public string Name { get; set; } = string.Empty;
    public DiagnosticStatus Status { get; set; } = DiagnosticStatus.Unknown;
    public string Detail { get; set; } = string.Empty;
}

public sealed class DiagnosticReport
{
    public DateTimeOffset Timestamp { get; set; } = DateTimeOffset.UtcNow;
    public List<DiagnosticCheckResult> Checks { get; set; } = [];

    [JsonIgnore]
    public DiagnosticStatus OverallStatus
    {
        get
        {
            if (Checks.Any(check => check.Status == DiagnosticStatus.Fail))
            {
                return DiagnosticStatus.Fail;
            }

            if (Checks.Any(check => check.Status == DiagnosticStatus.Warning))
            {
                return DiagnosticStatus.Warning;
            }

            return Checks.Count == 0 ? DiagnosticStatus.Unknown : DiagnosticStatus.Pass;
        }
    }
}

public sealed class BackendBenchmarkResult
{
    public string BackendId { get; set; } = string.Empty;
    public DateTimeOffset Timestamp { get; set; } = DateTimeOffset.UtcNow;
    public double EnvironmentScore { get; set; }
    public double LaunchPlanScore { get; set; }
    public double DiskScore { get; set; }
    public double OverallScore { get; set; }
    public string Summary { get; set; } = string.Empty;
    public List<string> Notes { get; set; } = [];
}

public sealed class VirtualNetworkDefinition
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "Default NAT";
    public VirtualNetworkKind Kind { get; set; } = VirtualNetworkKind.Nat;
    public string SubnetCidr { get; set; } = "10.42.0.0/24";
    public string BridgeAdapterName { get; set; } = string.Empty;
    public string HostOnlyAdapterName { get; set; } = string.Empty;
    public string HostBindAddress { get; set; } = "127.0.0.1";
    public bool DhcpEnabled { get; set; } = true;
    public bool DnsEnabled { get; set; } = true;
    public string Notes { get; set; } = string.Empty;
    public bool IsDefault { get; set; }
    public List<PortForwardRule> PortForwards { get; set; } = [];
    public List<FirewallNote> FirewallNotes { get; set; } = [];
}

public sealed class PortForwardRule
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "Rule";
    public string Protocol { get; set; } = "tcp";
    public string HostAddress { get; set; } = "127.0.0.1";
    public int HostPort { get; set; }
    public string GuestAddress { get; set; } = "10.0.2.15";
    public int GuestPort { get; set; }
    public bool Enabled { get; set; } = true;
}

public sealed class FirewallNote
{
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public string Text { get; set; } = string.Empty;
}

public sealed class VmTemplateDefinition
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public OsType OsType { get; set; } = OsType.Other;
    public PerformancePreset Preset { get; set; } = PerformancePreset.Balanced;
    public int CpuCount { get; set; } = 2;
    public int MemoryMb { get; set; } = 4096;
    public long DiskGb { get; set; } = 64;
    public FirmwareMode FirmwareMode { get; set; } = FirmwareMode.Uefi;
    public StorageController StorageController { get; set; } = StorageController.Nvme;
    public NetworkAdapterModel NetworkAdapter { get; set; } = NetworkAdapterModel.E1000;
    public GpuMode GpuMode { get; set; } = GpuMode.Basic;
    public string Notes { get; set; } = string.Empty;
}

public sealed class ConfigBackupInfo
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid VmId { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public string Path { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
}

public static class PerformancePresetDefaults
{
    public static VmHardwareProfile CreateHardware(PerformancePreset preset, OsType osType)
    {
        return preset switch
        {
            PerformancePreset.LowResource => new VmHardwareProfile { CpuCount = 2, MemoryMb = 2048, FirmwareMode = FirmwareMode.Uefi, EnableUefi = true },
            PerformancePreset.Performance => new VmHardwareProfile { CpuCount = 6, MemoryMb = 12288, FirmwareMode = FirmwareMode.Uefi, EnableUefi = true },
            PerformancePreset.DeveloperMode => new VmHardwareProfile { CpuCount = 8, MemoryMb = 16384, FirmwareMode = FirmwareMode.Uefi, EnableUefi = true },
            PerformancePreset.GamingTestMode => new VmHardwareProfile { CpuCount = 8, MemoryMb = 16384, FirmwareMode = FirmwareMode.Uefi, EnableUefi = true },
            _ => osType is OsType.Windows11 or OsType.Windows10
                ? new VmHardwareProfile { CpuCount = 4, MemoryMb = 8192, FirmwareMode = FirmwareMode.Uefi, EnableUefi = true }
                : new VmHardwareProfile { CpuCount = 2, MemoryMb = 4096, FirmwareMode = FirmwareMode.Uefi, EnableUefi = true }
        };
    }

    public static long CreateDiskSizeGb(PerformancePreset preset, OsType osType)
    {
        return preset switch
        {
            PerformancePreset.LowResource => osType is OsType.Windows11 or OsType.Windows10 ? 64 : 32,
            PerformancePreset.Performance => osType is OsType.Windows11 or OsType.Windows10 ? 128 : 80,
            PerformancePreset.DeveloperMode => 160,
            PerformancePreset.GamingTestMode => 200,
            _ => osType is OsType.Windows11 or OsType.Windows10 ? 96 : 48
        };
    }
}

public sealed class PlatformSettings
{
    public string ActiveBackend { get; set; } = "mock";
    public string ProfileDirectory { get; set; } = string.Empty;
    public string DiskDirectory { get; set; } = string.Empty;
    public string LogDirectory { get; set; } = string.Empty;
    public bool EnableDeveloperTelemetry { get; set; } = true;
}

public sealed class PluginManifest
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Version { get; set; } = "0.1.0";
    public string EntryPoint { get; set; } = string.Empty;
    public List<string> Capabilities { get; set; } = [];
}
