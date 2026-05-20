using AegisVM.Core;
using AegisVM.Core.Serialization;

namespace AegisVM.Host;

public sealed class TemplateCatalogService
{
    private readonly AegisPaths _paths;

    public TemplateCatalogService(AegisPaths paths)
    {
        _paths = paths;
    }

    public IReadOnlyList<VmTemplateDefinition> LoadTemplates()
    {
        _paths.EnsureCreated();
        var templates = BuiltIns().ToList();
        foreach (var file in Directory.GetFiles(_paths.TemplateDirectory, "*.template.json"))
        {
            try
            {
                var custom = System.Text.Json.JsonSerializer.Deserialize<VmTemplateDefinition>(
                    File.ReadAllText(file),
                    AegisJson.Options);
                if (custom is not null)
                {
                    NormalizeTemplate(custom);
                    templates.RemoveAll(item => item.Id == custom.Id);
                    templates.Add(custom);
                }
            }
            catch
            {
                // A broken custom template should not prevent the app from loading.
            }
        }

        return templates.OrderBy(item => item.Name).ToList();
    }

    public async Task SaveCustomTemplateAsync(VmTemplateDefinition template, CancellationToken cancellationToken = default)
    {
        _paths.EnsureCreated();
        NormalizeTemplate(template);

        var path = Path.Combine(_paths.TemplateDirectory, $"{template.Id}.template.json");
        await File.WriteAllTextAsync(
            path,
            System.Text.Json.JsonSerializer.Serialize(template, AegisJson.Options),
            cancellationToken);
    }

    public async Task<VmTemplateDefinition> ImportTemplateAsync(string sourcePath, CancellationToken cancellationToken = default)
    {
        await using var stream = File.OpenRead(sourcePath);
        var template = await System.Text.Json.JsonSerializer.DeserializeAsync<VmTemplateDefinition>(stream, AegisJson.Options, cancellationToken)
            ?? throw new InvalidOperationException("Template file decoded to null.");
        NormalizeTemplate(template);
        if (!template.Id.StartsWith("custom-", StringComparison.OrdinalIgnoreCase))
        {
            template.Id = $"custom-{template.Id}";
        }

        await SaveCustomTemplateAsync(template, cancellationToken);
        return template;
    }

    public async Task ExportTemplateAsync(VmTemplateDefinition template, string targetPath, CancellationToken cancellationToken = default)
    {
        NormalizeTemplate(template);
        var directory = Path.GetDirectoryName(targetPath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        await File.WriteAllTextAsync(
            targetPath,
            System.Text.Json.JsonSerializer.Serialize(template, AegisJson.Options),
            cancellationToken);
    }

    public VmProfile CreateProfileFromTemplate(VmTemplateDefinition template, string vmName, string? isoPath)
    {
        var profile = new VmProfile
        {
            Name = string.IsNullOrWhiteSpace(vmName) ? template.Name : vmName,
            GuestOs = FormatOsName(template.OsType),
            OsType = template.OsType,
            Preset = template.Preset,
            TemplateId = template.Id,
            IsoPath = isoPath,
            Hardware = new VmHardwareProfile
            {
                CpuCount = template.CpuCount,
                MemoryMb = template.MemoryMb,
                FirmwareMode = template.FirmwareMode,
                EnableUefi = template.FirmwareMode == FirmwareMode.Uefi
            },
            Tuning = new VmTuningProfile
            {
                StorageController = template.StorageController,
                NetworkAdapter = template.NetworkAdapter,
                GpuMode = template.GpuMode
            }
        };

        profile.Disks.Add(new VirtualDiskDefinition
        {
            DisplayName = "System Disk",
            CapacityGb = template.DiskGb,
            Format = DiskFormat.Qcow2,
            Bus = template.StorageController == StorageController.Sata ? DiskBus.Sata : DiskBus.Nvme,
            Path = Path.Combine(_paths.GetVmDiskDirectory(profile.Id), $"{SanitizeFileName(profile.Name)}.qcow2")
        });

        return profile;
    }

    private static IEnumerable<VmTemplateDefinition> BuiltIns()
    {
        yield return new VmTemplateDefinition { Id = "windows-11", Name = "Windows 11", OsType = OsType.Windows11, Preset = PerformancePreset.Balanced, CpuCount = 4, MemoryMb = 8192, DiskGb = 96, StorageController = StorageController.Nvme, NetworkAdapter = NetworkAdapterModel.E1000, Notes = "General Windows 11 testing VM. UEFI and NAT are recommended." };
        yield return new VmTemplateDefinition { Id = "windows-10", Name = "Windows 10", OsType = OsType.Windows10, Preset = PerformancePreset.Balanced, CpuCount = 4, MemoryMb = 6144, DiskGb = 80, StorageController = StorageController.Nvme, NetworkAdapter = NetworkAdapterModel.E1000, Notes = "Compatibility-focused Windows 10 test VM." };
        yield return new VmTemplateDefinition { Id = "ubuntu", Name = "Ubuntu", OsType = OsType.Ubuntu, Preset = PerformancePreset.Balanced, CpuCount = 2, MemoryMb = 4096, DiskGb = 48, NetworkAdapter = NetworkAdapterModel.VirtioNet, Notes = "Ubuntu desktop/server testing with virtio networking." };
        yield return new VmTemplateDefinition { Id = "kali-linux", Name = "Kali / Linux Testing", OsType = OsType.OtherLinux, Preset = PerformancePreset.DeveloperMode, CpuCount = 4, MemoryMb = 8192, DiskGb = 80, NetworkAdapter = NetworkAdapterModel.VirtioNet, Notes = "Linux testing lab template. Keep networking isolated unless deliberately needed." };
        yield return new VmTemplateDefinition { Id = "lightweight-linux", Name = "Lightweight Linux", OsType = OsType.OtherLinux, Preset = PerformancePreset.LowResource, CpuCount = 2, MemoryMb = 2048, DiskGb = 24, FirmwareMode = FirmwareMode.Uefi, NetworkAdapter = NetworkAdapterModel.VirtioNet, Notes = "Small Linux test VM." };
    }

    private static string FormatOsName(OsType osType) => osType switch
    {
        OsType.Windows11 => "Windows 11",
        OsType.Windows10 => "Windows 10",
        OsType.OtherLinux => "Linux",
        _ => osType.ToString()
    };

    private static string SanitizeFileName(string name)
    {
        var cleaned = string.Join("-", name.Split(Path.GetInvalidFileNameChars(), StringSplitOptions.RemoveEmptyEntries)).Trim();
        return string.IsNullOrWhiteSpace(cleaned) ? "vm" : cleaned.ToLowerInvariant().Replace(' ', '-');
    }

    private static void NormalizeTemplate(VmTemplateDefinition template)
    {
        template.Id = string.IsNullOrWhiteSpace(template.Id)
            ? $"custom-{Guid.NewGuid():N}"
            : SanitizeTemplateId(template.Id);
        template.Name = string.IsNullOrWhiteSpace(template.Name) ? "Custom Template" : template.Name.Trim();
        template.CpuCount = Math.Clamp(template.CpuCount, 1, 64);
        template.MemoryMb = Math.Max(512, template.MemoryMb);
        template.DiskGb = Math.Max(1, template.DiskGb);
        template.Notes = template.Notes?.Trim() ?? string.Empty;
    }

    private static string SanitizeTemplateId(string value)
    {
        var safe = new string(value.Trim().ToLowerInvariant().Select(ch => char.IsLetterOrDigit(ch) || ch == '-' ? ch : '-').ToArray());
        while (safe.Contains("--", StringComparison.Ordinal))
        {
            safe = safe.Replace("--", "-", StringComparison.Ordinal);
        }

        return string.IsNullOrWhiteSpace(safe.Trim('-')) ? $"custom-{Guid.NewGuid():N}" : safe.Trim('-');
    }
}
