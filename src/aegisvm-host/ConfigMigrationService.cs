using System.Text.Json;
using AegisVM.Core.Serialization;

namespace AegisVM.Host;

public sealed class ConfigMigrationService
{
    private readonly AegisPaths _paths;

    public ConfigMigrationService(AegisPaths paths)
    {
        _paths = paths;
    }

    public async Task<ConfigMigrationReport> MigrateSettingsAsync(MvpAppSettings settings, CancellationToken cancellationToken = default)
    {
        _paths.EnsureCreated();
        Directory.CreateDirectory(Path.Combine(_paths.MigrationDirectory, "applied"));

        var fromSchema = Math.Max(1, settings.SchemaVersion);
        var applied = new List<string>();
        var messages = new List<string>();
        string? backupPath = null;

        if (fromSchema < MvpAppSettings.CurrentSchemaVersion)
        {
            backupPath = BackupSettingsFile(fromSchema);
            applied.Add($"settings-schema-{fromSchema}-to-{MvpAppSettings.CurrentSchemaVersion}");
            messages.Add("Settings schema was upgraded for release packaging and install-layout metadata.");
            settings.SchemaVersion = MvpAppSettings.CurrentSchemaVersion;
            settings.LastMigrationUtc = DateTimeOffset.UtcNow;
        }
        else
        {
            settings.SchemaVersion = Math.Max(settings.SchemaVersion, MvpAppSettings.CurrentSchemaVersion);
            messages.Add("Settings schema is current.");
        }

        var report = new ConfigMigrationReport(
            TimestampUtc: DateTimeOffset.UtcNow,
            FromSchemaVersion: fromSchema,
            ToSchemaVersion: settings.SchemaVersion,
            AppliedSteps: applied,
            BackupPath: backupPath,
            Messages: messages);

        if (report.Changed)
        {
            var reportPath = Path.Combine(
                _paths.MigrationDirectory,
                "applied",
                $"settings-migration-{DateTimeOffset.UtcNow:yyyyMMdd-HHmmss}.json");
            await File.WriteAllTextAsync(
                reportPath,
                JsonSerializer.Serialize(report, AegisJson.Options),
                cancellationToken);
        }

        return report;
    }

    private string? BackupSettingsFile(int fromSchema)
    {
        if (!File.Exists(_paths.SettingsPath))
        {
            return null;
        }

        var backupDirectory = Path.Combine(_paths.MigrationDirectory, "settings-backups");
        Directory.CreateDirectory(backupDirectory);
        var target = Path.Combine(
            backupDirectory,
            $"settings-schema-{fromSchema}-{DateTimeOffset.UtcNow:yyyyMMdd-HHmmss}.json");
        File.Copy(_paths.SettingsPath, target, overwrite: false);
        return target;
    }
}
