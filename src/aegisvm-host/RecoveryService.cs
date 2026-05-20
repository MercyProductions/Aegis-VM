using System.Text.Json;
using AegisVM.Core;
using AegisVM.Core.Serialization;

namespace AegisVM.Host;

public sealed class RecoveryService
{
    private readonly AegisPaths _paths;

    public RecoveryService(AegisPaths paths)
    {
        _paths = paths;
    }

    public async Task<ConfigBackupInfo> BackupConfigAsync(VmProfile profile, string reason, CancellationToken cancellationToken = default)
    {
        _paths.EnsureCreated();
        var vmBackupDir = Path.Combine(_paths.BackupDirectory, profile.Id.ToString("N"));
        Directory.CreateDirectory(vmBackupDir);
        var backup = new ConfigBackupInfo
        {
            VmId = profile.Id,
            Reason = reason,
            Path = Path.Combine(vmBackupDir, $"{DateTimeOffset.Now:yyyyMMdd-HHmmss}.profile.json")
        };

        await File.WriteAllTextAsync(backup.Path, JsonSerializer.Serialize(profile, AegisJson.Options), cancellationToken);
        return backup;
    }

    public IReadOnlyList<ConfigBackupInfo> ListBackups(Guid vmId)
    {
        var vmBackupDir = Path.Combine(_paths.BackupDirectory, vmId.ToString("N"));
        if (!Directory.Exists(vmBackupDir))
        {
            return [];
        }

        return Directory.GetFiles(vmBackupDir, "*.profile.json")
            .OrderByDescending(File.GetCreationTimeUtc)
            .Select(path => new ConfigBackupInfo
            {
                VmId = vmId,
                Path = path,
                CreatedAt = File.GetCreationTimeUtc(path),
                Reason = "Config backup"
            })
            .ToList();
    }

    public async Task<VmProfile?> RestoreBackupAsync(string path, CancellationToken cancellationToken = default)
    {
        if (!File.Exists(path))
        {
            return null;
        }

        await using var stream = File.OpenRead(path);
        return await JsonSerializer.DeserializeAsync<VmProfile>(stream, AegisJson.Options, cancellationToken);
    }
}

