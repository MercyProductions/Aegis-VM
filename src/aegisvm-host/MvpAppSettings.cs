namespace AegisVM.Host;

public sealed class MvpAppSettings
{
    public const int CurrentSchemaVersion = 2;

    public int SchemaVersion { get; set; } = CurrentSchemaVersion;
    public bool FirstRunCompleted { get; set; }
    public string PreferredBackend { get; set; } = "mock";
    public string QemuSystemPath { get; set; } = string.Empty;
    public string QemuImgPath { get; set; } = string.Empty;
    public string UpdateChannel { get; set; } = "alpha";
    public string InstallMode { get; set; } = "installed";
    public string LastKnownDataRoot { get; set; } = string.Empty;
    public bool EnableDeveloperTelemetry { get; set; } = true;
    public DateTimeOffset? LastBackendCheckUtc { get; set; }
    public DateTimeOffset? LastMigrationUtc { get; set; }
    public DateTimeOffset? LastRepairCheckUtc { get; set; }
}
