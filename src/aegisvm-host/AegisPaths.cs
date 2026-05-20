namespace AegisVM.Host;

public sealed class AegisPaths
{
    public AegisPaths(string rootDirectory)
    {
        RootDirectory = rootDirectory;
        ProfileDirectory = Path.Combine(rootDirectory, "profiles");
        CorruptProfileDirectory = Path.Combine(ProfileDirectory, "_corrupt");
        DiskDirectory = Path.Combine(rootDirectory, "disks");
        LogDirectory = Path.Combine(rootDirectory, "logs");
        PluginDirectory = Path.Combine(rootDirectory, "plugins");
        VmDirectory = Path.Combine(rootDirectory, "vms");
        RuntimeDirectory = Path.Combine(rootDirectory, "runtime");
        NetworkDirectory = Path.Combine(rootDirectory, "networks");
        TemplateDirectory = Path.Combine(rootDirectory, "templates");
        BackupDirectory = Path.Combine(rootDirectory, "backups");
        ExportDirectory = Path.Combine(rootDirectory, "exports");
        DiagnosticsDirectory = Path.Combine(rootDirectory, "diagnostics");
        ReleaseDirectory = Path.Combine(rootDirectory, "release");
        UpdateDirectory = Path.Combine(rootDirectory, "updates");
        CrashReportDirectory = Path.Combine(rootDirectory, "crash-reports");
        MigrationDirectory = Path.Combine(rootDirectory, "migrations");
        ProductDirectory = Path.Combine(rootDirectory, "product");
        LicenseDirectory = Path.Combine(ProductDirectory, "licenses");
        FeatureFlagDirectory = Path.Combine(ProductDirectory, "feature-flags");
        FeedbackDirectory = Path.Combine(ProductDirectory, "feedback");
        HelpCacheDirectory = Path.Combine(ProductDirectory, "help");
        ReleaseNotesDirectory = Path.Combine(ProductDirectory, "release-notes");
        BackendMigrationDirectory = Path.Combine(rootDirectory, "backend-migration");
        PlatformDirectory = Path.Combine(rootDirectory, "platform");
        SecurityReviewDirectory = Path.Combine(PlatformDirectory, "security-reviews");
        PluginPolicyDirectory = Path.Combine(PlatformDirectory, "plugin-policies");
        RoadmapDirectory = Path.Combine(PlatformDirectory, "roadmap");
        SettingsPath = Path.Combine(rootDirectory, "settings.json");
    }

    public string RootDirectory { get; }
    public string ProfileDirectory { get; }
    public string CorruptProfileDirectory { get; }
    public string DiskDirectory { get; }
    public string LogDirectory { get; }
    public string PluginDirectory { get; }
    public string VmDirectory { get; }
    public string RuntimeDirectory { get; }
    public string NetworkDirectory { get; }
    public string TemplateDirectory { get; }
    public string BackupDirectory { get; }
    public string ExportDirectory { get; }
    public string DiagnosticsDirectory { get; }
    public string ReleaseDirectory { get; }
    public string UpdateDirectory { get; }
    public string CrashReportDirectory { get; }
    public string MigrationDirectory { get; }
    public string ProductDirectory { get; }
    public string LicenseDirectory { get; }
    public string FeatureFlagDirectory { get; }
    public string FeedbackDirectory { get; }
    public string HelpCacheDirectory { get; }
    public string ReleaseNotesDirectory { get; }
    public string BackendMigrationDirectory { get; }
    public string PlatformDirectory { get; }
    public string SecurityReviewDirectory { get; }
    public string PluginPolicyDirectory { get; }
    public string RoadmapDirectory { get; }
    public string SettingsPath { get; }

    public static AegisPaths CreateDefault()
    {
        var configured = Environment.GetEnvironmentVariable("AEGISVM_HOME");
        if (!string.IsNullOrWhiteSpace(configured))
        {
            return new AegisPaths(configured);
        }

        var portableMarker = Path.Combine(AppContext.BaseDirectory, "portable.aegisvm");
        if (File.Exists(portableMarker))
        {
            return new AegisPaths(Path.Combine(AppContext.BaseDirectory, "AegisVMData"));
        }

        var root = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "AegisVM");
        return new AegisPaths(root);
    }

    public void EnsureCreated()
    {
        Directory.CreateDirectory(RootDirectory);
        Directory.CreateDirectory(ProfileDirectory);
        Directory.CreateDirectory(CorruptProfileDirectory);
        Directory.CreateDirectory(DiskDirectory);
        Directory.CreateDirectory(LogDirectory);
        Directory.CreateDirectory(PluginDirectory);
        Directory.CreateDirectory(VmDirectory);
        Directory.CreateDirectory(RuntimeDirectory);
        Directory.CreateDirectory(NetworkDirectory);
        Directory.CreateDirectory(TemplateDirectory);
        Directory.CreateDirectory(BackupDirectory);
        Directory.CreateDirectory(ExportDirectory);
        Directory.CreateDirectory(DiagnosticsDirectory);
        Directory.CreateDirectory(ReleaseDirectory);
        Directory.CreateDirectory(UpdateDirectory);
        Directory.CreateDirectory(CrashReportDirectory);
        Directory.CreateDirectory(MigrationDirectory);
        Directory.CreateDirectory(ProductDirectory);
        Directory.CreateDirectory(LicenseDirectory);
        Directory.CreateDirectory(FeatureFlagDirectory);
        Directory.CreateDirectory(FeedbackDirectory);
        Directory.CreateDirectory(HelpCacheDirectory);
        Directory.CreateDirectory(ReleaseNotesDirectory);
        Directory.CreateDirectory(BackendMigrationDirectory);
        Directory.CreateDirectory(PlatformDirectory);
        Directory.CreateDirectory(SecurityReviewDirectory);
        Directory.CreateDirectory(PluginPolicyDirectory);
        Directory.CreateDirectory(RoadmapDirectory);
    }

    public string GetVmRoot(Guid vmId) => Path.Combine(VmDirectory, vmId.ToString("N"));
    public string GetVmDiskDirectory(Guid vmId) => Path.Combine(GetVmRoot(vmId), "disks");
    public string GetVmDiskMetadataDirectory(Guid vmId) => Path.Combine(GetVmDiskDirectory(vmId), "metadata");
    public string GetVmDiskMetadataPath(Guid vmId, Guid diskId) => Path.Combine(GetVmDiskMetadataDirectory(vmId), $"{diskId:N}.disk.json");
    public string GetVmConfigDirectory(Guid vmId) => Path.Combine(GetVmRoot(vmId), "config");
    public string GetVmLogDirectory(Guid vmId) => Path.Combine(GetVmRoot(vmId), "logs");
    public string GetVmSnapshotRoot(Guid vmId) => Path.Combine(GetVmRoot(vmId), "snapshots");
    public string GetVmSnapshotDirectory(Guid vmId, Guid snapshotId) => Path.Combine(GetVmSnapshotRoot(vmId), snapshotId.ToString("N"));
    public string GetVmRuntimeDirectory(Guid vmId) => Path.Combine(RuntimeDirectory, vmId.ToString("N"));

    public void EnsureVmDirectories(Guid vmId)
    {
        EnsureCreated();
        Directory.CreateDirectory(GetVmRoot(vmId));
        Directory.CreateDirectory(GetVmDiskDirectory(vmId));
        Directory.CreateDirectory(GetVmDiskMetadataDirectory(vmId));
        Directory.CreateDirectory(GetVmConfigDirectory(vmId));
        Directory.CreateDirectory(GetVmLogDirectory(vmId));
        Directory.CreateDirectory(GetVmSnapshotRoot(vmId));
        Directory.CreateDirectory(GetVmRuntimeDirectory(vmId));
    }
}
