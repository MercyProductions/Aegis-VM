using AegisVM.Core;

namespace AegisVM.Backends;

public enum BackendHealthState
{
    Unknown,
    Ready,
    Warning,
    MissingDependency,
    Error
}

public enum BackendCrashKind
{
    None,
    ProcessExited,
    StartFailed,
    DependencyMissing,
    LaunchValidationFailed
}

public enum BackendDiagnosticSeverity
{
    Info,
    Warning,
    Error
}

public enum BackendRecoveryActionKind
{
    None,
    ValidateBackend,
    FixConfiguration,
    CleanupStaleLock,
    ForceStop,
    Restart,
    ReviewLogs
}

public sealed class BackendCapability
{
    public string Name { get; set; } = string.Empty;
    public bool IsAvailable { get; set; }
    public string Detail { get; set; } = string.Empty;
}

public sealed class BackendHealth
{
    public string BackendId { get; set; } = string.Empty;
    public string BackendName { get; set; } = string.Empty;
    public BackendHealthState State { get; set; } = BackendHealthState.Unknown;
    public string StatusMessage { get; set; } = string.Empty;
    public string BackendVersion { get; set; } = string.Empty;
    public string? QemuPath { get; set; }
    public string? QemuImgPath { get; set; }
    public string? FirmwarePath { get; set; }
    public bool WhpxAvailable { get; set; }
    public bool HyperVFeatureEnabled { get; set; }
    public double PerformanceScore { get; set; }
    public List<string> Warnings { get; set; } = [];
    public List<BackendCapability> Capabilities { get; set; } = [];

    public string WarningSummary => Warnings.Count == 0 ? "No warnings." : string.Join(Environment.NewLine, Warnings);
}

public sealed class BackendLaunchPlan
{
    public Guid VmId { get; set; }
    public string BackendId { get; set; } = string.Empty;
    public string ExecutablePath { get; set; } = string.Empty;
    public string WorkingDirectory { get; set; } = string.Empty;
    public string RuntimeDirectory { get; set; } = string.Empty;
    public string DiskDirectory { get; set; } = string.Empty;
    public string ConfigDirectory { get; set; } = string.Empty;
    public string LogPath { get; set; } = string.Empty;
    public string? FirmwarePath { get; set; }
    public int MonitorPort { get; set; }
    public List<string> Arguments { get; set; } = [];
    public List<string> Warnings { get; set; } = [];
    public List<string> ValidationErrors { get; set; } = [];
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public string CommandPreview => string.IsNullOrWhiteSpace(ExecutablePath)
        ? string.Empty
        : $"\"{ExecutablePath}\" {string.Join(" ", Arguments.Select(QuoteArgumentForPreview))}";

    public bool IsValid => ValidationErrors.Count == 0 && File.Exists(ExecutablePath);

    private static string QuoteArgumentForPreview(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return "\"\"";
        }

        return value.Contains(' ') || value.Contains('\t') || value.Contains('"')
            ? $"\"{value.Replace("\"", "\\\"")}\""
            : value;
    }
}

public sealed class BackendRuntimeInfo
{
    public Guid VmId { get; set; }
    public int? ProcessId { get; set; }
    public VmPowerState State { get; set; } = VmPowerState.Stopped;
    public string BootProgress { get; set; } = "Stopped";
    public string RuntimeDirectory { get; set; } = string.Empty;
    public string LogPath { get; set; } = string.Empty;
    public BackendLaunchPlan? LaunchPlan { get; set; }
}

public sealed class BackendDiagnosticItem
{
    public BackendDiagnosticSeverity Severity { get; set; } = BackendDiagnosticSeverity.Info;
    public string Code { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public BackendRecoveryActionKind RecoveryAction { get; set; } = BackendRecoveryActionKind.None;
}

public sealed class BackendDiagnosticsReport
{
    public Guid VmId { get; set; }
    public string BackendId { get; set; } = string.Empty;
    public VmPowerState ObservedState { get; set; } = VmPowerState.Stopped;
    public string RuntimeDirectory { get; set; } = string.Empty;
    public string LockFilePath { get; set; } = string.Empty;
    public int? ProcessId { get; set; }
    public bool HasRunningProcess { get; set; }
    public bool HasStaleLock { get; set; }
    public bool BootTimeoutDetected { get; set; }
    public DateTimeOffset Timestamp { get; set; } = DateTimeOffset.UtcNow;
    public List<BackendDiagnosticItem> Items { get; set; } = [];

    public BackendDiagnosticSeverity WorstSeverity
    {
        get
        {
            if (Items.Any(item => item.Severity == BackendDiagnosticSeverity.Error))
            {
                return BackendDiagnosticSeverity.Error;
            }

            return Items.Any(item => item.Severity == BackendDiagnosticSeverity.Warning)
                ? BackendDiagnosticSeverity.Warning
                : BackendDiagnosticSeverity.Info;
        }
    }

    public string Summary => Items.Count == 0
        ? "No diagnostics have been reported."
        : string.Join(Environment.NewLine, Items.Select(item => $"[{item.Severity}] {item.Code}: {item.Message}"));
}

public sealed class BackendCrashReport
{
    public Guid VmId { get; set; }
    public BackendCrashKind Kind { get; set; } = BackendCrashKind.None;
    public bool HasCrashed => Kind != BackendCrashKind.None;
    public string Message { get; set; } = string.Empty;
    public int? ExitCode { get; set; }
    public string LogTail { get; set; } = string.Empty;
    public DateTimeOffset Timestamp { get; set; } = DateTimeOffset.UtcNow;
}
