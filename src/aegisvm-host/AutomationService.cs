using System.IO.Compression;
using System.Text.Json;
using AegisVM.Core;
using AegisVM.Core.Serialization;

namespace AegisVM.Host;

public sealed class AutomationService
{
    private readonly AegisPaths _paths;

    public AutomationService(AegisPaths paths)
    {
        _paths = paths;
    }

    public async Task<string> ExportProfileAsync(VmProfile profile, CancellationToken cancellationToken = default)
    {
        _paths.EnsureCreated();
        var exportPath = Path.Combine(_paths.ExportDirectory, $"{Sanitize(profile.Name)}-{DateTimeOffset.Now:yyyyMMdd-HHmmss}.aegisvm.zip");
        using var archive = ZipFile.Open(exportPath, ZipArchiveMode.Create);
        var entry = archive.CreateEntry("vm-profile.json");
        await using var stream = entry.Open();
        await JsonSerializer.SerializeAsync(stream, profile, AegisJson.Options, cancellationToken);
        return exportPath;
    }

    public async Task<VmProfile?> ImportProfileAsync(string packagePath, CancellationToken cancellationToken = default)
    {
        if (!File.Exists(packagePath))
        {
            return null;
        }

        using var archive = ZipFile.OpenRead(packagePath);
        var entry = archive.GetEntry("vm-profile.json");
        if (entry is null)
        {
            return null;
        }

        await using var stream = entry.Open();
        var profile = await JsonSerializer.DeserializeAsync<VmProfile>(stream, AegisJson.Options, cancellationToken);
        if (profile is not null)
        {
            profile.Id = Guid.NewGuid();
            profile.Name += " Import";
            profile.State = VmPowerState.Stopped;
        }

        return profile;
    }

    public IReadOnlyList<string> DescribeAutomation(VmProfile profile)
    {
        profile.Automation ??= new VmAutomationSettings();
        var items = new List<string>();
        if (profile.Automation.AutoStart)
        {
            items.Add($"Auto-start enabled with {profile.Automation.StartupDelaySeconds}s delay.");
        }

        if (!string.IsNullOrWhiteSpace(profile.Automation.PreStartCommand))
        {
            items.Add($"Pre-start command enabled ({profile.Automation.CommandTimeoutSeconds}s timeout).");
        }

        if (!string.IsNullOrWhiteSpace(profile.Automation.PostStopCommand))
        {
            items.Add($"Post-stop command enabled ({profile.Automation.CommandTimeoutSeconds}s timeout).");
        }

        if (profile.Automation.ScheduledSnapshotCadence != AutomationCadence.Disabled)
        {
            items.Add($"Scheduled snapshots: {profile.Automation.ScheduledSnapshotCadence}, retain {profile.Automation.SnapshotRetentionCount}.");
        }

        items.Add($"Shutdown timeout: {profile.Automation.ShutdownTimeoutSeconds}s.");
        if (profile.Automation.AutoCleanOldSnapshots)
        {
            items.Add("Old snapshot cleanup enabled.");
        }

        if (profile.Automation.LastMaintenanceRunAt is not null)
        {
            items.Add($"Last maintenance: {profile.Automation.LastMaintenanceRunAt.Value.ToLocalTime():g}.");
        }

        return items.Count == 0 ? ["No automation configured."] : items;
    }

    public static IReadOnlyList<string> ValidateAutomation(VmAutomationSettings automation)
    {
        var errors = new List<string>();
        if (automation.StartupDelaySeconds is < 0 or > 600)
        {
            errors.Add("Startup delay must be between 0 and 600 seconds.");
        }

        if (automation.ShutdownTimeoutSeconds is < 5 or > 300)
        {
            errors.Add("Shutdown timeout must be between 5 and 300 seconds.");
        }

        if (automation.CommandTimeoutSeconds is < 5 or > 300)
        {
            errors.Add("Command timeout must be between 5 and 300 seconds.");
        }

        if (automation.SnapshotRetentionCount is < 1 or > 50)
        {
            errors.Add("Snapshot retention must be between 1 and 50.");
        }

        ValidateCommand("pre-start", automation.PreStartCommand, errors);
        ValidateCommand("post-stop", automation.PostStopCommand, errors);
        return errors;
    }

    private static void ValidateCommand(string name, string command, List<string> errors)
    {
        if (string.IsNullOrWhiteSpace(command))
        {
            return;
        }

        if (command.Length > 1000)
        {
            errors.Add($"{name} command must be 1000 characters or fewer.");
        }

        if (command.Contains('\r') || command.Contains('\n'))
        {
            errors.Add($"{name} command must be a single line.");
        }
    }

    private static string Sanitize(string value)
    {
        var cleaned = string.Join("-", value.Split(Path.GetInvalidFileNameChars(), StringSplitOptions.RemoveEmptyEntries));
        return string.IsNullOrWhiteSpace(cleaned) ? "vm" : cleaned.ToLowerInvariant().Replace(' ', '-');
    }
}

public sealed class AutomationMaintenanceResult
{
    public Guid? VmId { get; set; }
    public string VmName { get; set; } = string.Empty;
    public LogLevel Level { get; set; } = LogLevel.Info;
    public string Action { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
}
