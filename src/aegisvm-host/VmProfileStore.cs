using System.Text.Json;
using AegisVM.Core;
using AegisVM.Core.Serialization;

namespace AegisVM.Host;

public sealed class VmProfileStore
{
    private readonly AegisPaths _paths;
    private readonly List<string> _loadWarnings = [];

    public VmProfileStore(AegisPaths paths)
    {
        _paths = paths;
    }

    public IReadOnlyList<string> LoadWarnings => _loadWarnings;

    public async Task<IReadOnlyList<VmProfile>> LoadAllAsync(CancellationToken cancellationToken = default)
    {
        _paths.EnsureCreated();
        _loadWarnings.Clear();
        var profiles = new List<VmProfile>();

        foreach (var file in Directory.GetFiles(_paths.ProfileDirectory, "*.aegisvm.json"))
        {
            var profile = await TryLoadProfileAsync(file, cancellationToken);
            if (profile is null)
            {
                continue;
            }

            profiles.Add(profile);
        }

        return profiles.OrderBy(profile => profile.Name).ToList();
    }

    public async Task SaveAsync(VmProfile profile, CancellationToken cancellationToken = default)
    {
        _paths.EnsureCreated();
        _paths.EnsureVmDirectories(profile.Id);
        ValidateProfileOrThrow(profile);
        profile.UpdatedAt = DateTimeOffset.UtcNow;
        var path = GetProfilePath(profile.Id);
        var tempPath = $"{path}.tmp";

        await using var stream = File.Create(tempPath);
        await JsonSerializer.SerializeAsync(stream, profile, AegisJson.Options, cancellationToken);
        await stream.FlushAsync(cancellationToken);
        stream.Close();
        File.Move(tempPath, path, overwrite: true);
    }

    public Task DeleteAsync(Guid vmId, CancellationToken cancellationToken = default)
    {
        _paths.EnsureCreated();
        var path = GetProfilePath(vmId);
        if (File.Exists(path))
        {
            File.Delete(path);
        }

        return Task.CompletedTask;
    }

    public async Task<VmProfile> EnsureSeedProfileAsync(CancellationToken cancellationToken = default)
    {
        var existing = await LoadAllAsync(cancellationToken);
        if (existing.Count > 0)
        {
            return existing[0];
        }

        var profile = new VmProfile
        {
            Name = "Windows 11 Lab",
            GuestOs = "Windows 11",
            Hardware = new VmHardwareProfile
            {
                CpuCount = 4,
                MemoryMb = 8192,
                EnableUefi = true
            },
            NetworkMode = NetworkMode.Nat
        };

        _paths.EnsureVmDirectories(profile.Id);
        profile.Disks.Add(new VirtualDiskDefinition
        {
            DisplayName = "Windows System",
            CapacityGb = 96,
            Bus = DiskBus.Nvme,
            Path = Path.Combine(_paths.GetVmDiskDirectory(profile.Id), "system.qcow2")
        });

        await SaveAsync(profile, cancellationToken);
        return profile;
    }

    public string GetProfilePath(Guid vmId) => Path.Combine(_paths.ProfileDirectory, $"{vmId:N}.aegisvm.json");

    private async Task<VmProfile?> TryLoadProfileAsync(string file, CancellationToken cancellationToken)
    {
        try
        {
            await using var stream = File.OpenRead(file);
            var profile = await JsonSerializer.DeserializeAsync<VmProfile>(stream, AegisJson.Options, cancellationToken);
            if (profile is null)
            {
                Quarantine(file, "Profile JSON decoded to null.");
                return null;
            }

            ValidateProfileOrThrow(profile);
            _paths.EnsureVmDirectories(profile.Id);
            return profile;
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException or ArgumentException or InvalidOperationException)
        {
            Quarantine(file, ex.Message);
            return null;
        }
    }

    private void Quarantine(string file, string reason)
    {
        try
        {
            Directory.CreateDirectory(_paths.CorruptProfileDirectory);
            var targetName = $"{Path.GetFileNameWithoutExtension(file)}.{DateTimeOffset.UtcNow:yyyyMMddHHmmss}.corrupt.json";
            var target = Path.Combine(_paths.CorruptProfileDirectory, targetName);
            File.Move(file, target, overwrite: true);
            _loadWarnings.Add($"Moved corrupt profile '{Path.GetFileName(file)}' to '{target}': {reason}");
        }
        catch (Exception moveEx) when (moveEx is IOException or UnauthorizedAccessException)
        {
            _loadWarnings.Add($"Could not load or quarantine profile '{file}': {reason}; quarantine failed: {moveEx.Message}");
        }
    }

    private static void ValidateProfileOrThrow(VmProfile profile)
    {
        if (profile.Id == Guid.Empty)
        {
            throw new InvalidOperationException("Profile ID is required.");
        }

        if (string.IsNullOrWhiteSpace(profile.Name))
        {
            throw new InvalidOperationException("Profile name is required.");
        }

        if (string.IsNullOrWhiteSpace(profile.GuestOs))
        {
            throw new InvalidOperationException("Guest OS is required.");
        }

        if (profile.Hardware.CpuCount < 1)
        {
            throw new InvalidOperationException("CPU count must be at least 1.");
        }

        if (profile.Hardware.MemoryMb < 512)
        {
            throw new InvalidOperationException("Memory must be at least 512 MB.");
        }
    }
}
