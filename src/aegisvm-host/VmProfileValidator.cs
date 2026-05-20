using AegisVM.Backends;
using AegisVM.Core;

namespace AegisVM.Host;

public sealed class VmProfileValidator
{
    private readonly AegisPaths _paths;

    public VmProfileValidator(AegisPaths paths)
    {
        _paths = paths;
    }

    public IReadOnlyList<VmValidationIssue> Validate(VmProfile profile, BackendLaunchPlan? launchPlan = null)
    {
        var issues = new List<VmValidationIssue>();

        if (string.IsNullOrWhiteSpace(profile.Name))
        {
            issues.Add(Error("profile.name.empty", "VM name is required."));
        }

        if (profile.Hardware.CpuCount < 1)
        {
            issues.Add(Error("hardware.cpu.invalid", "CPU count must be at least 1."));
        }

        if (profile.Hardware.MemoryMb < 512)
        {
            issues.Add(Error("hardware.memory.invalid", "Memory must be at least 512 MB."));
        }

        if (!string.IsNullOrWhiteSpace(profile.IsoPath) && !File.Exists(profile.IsoPath))
        {
            issues.Add(Error("media.iso.missing", $"ISO path does not exist: {profile.IsoPath}"));
        }

        if (profile.Disks.Count == 0)
        {
            issues.Add(Warning("storage.disk.none", "No virtual disk is attached. The VM can only boot from removable media."));
        }

        foreach (var disk in profile.Disks)
        {
            if (string.IsNullOrWhiteSpace(disk.Path))
            {
                issues.Add(Error("storage.disk.path.empty", $"Disk '{disk.DisplayName}' has no path."));
                continue;
            }

            if (!IsPathUnderAegisOrAbsolute(disk.Path))
            {
                issues.Add(Warning("storage.disk.path.unusual", $"Disk path is unusual: {disk.Path}"));
            }

            if (!File.Exists(disk.Path))
            {
                issues.Add(Warning("storage.disk.missing", $"Disk will be created before launch: {disk.Path}"));
            }

            if (disk.CapacityGb < 1)
            {
                issues.Add(Error("storage.disk.capacity.invalid", $"Disk '{disk.DisplayName}' must be at least 1 GB."));
            }
        }

        if (profile.Disks.Select(disk => disk.Id).Distinct().Count() != profile.Disks.Count)
        {
            issues.Add(Error("storage.disk.duplicate-id", "Disk IDs must be unique."));
        }

        if (launchPlan is not null)
        {
            foreach (var warning in launchPlan.Warnings)
            {
                issues.Add(Warning("backend.launch.warning", warning));
            }

            foreach (var error in launchPlan.ValidationErrors)
            {
                issues.Add(Error("backend.launch.error", error));
            }

            if (launchPlan.MonitorPort > 0 && !IsTcpPortAvailable(launchPlan.MonitorPort))
            {
                issues.Add(Error("backend.port.conflict", $"QEMU monitor port {launchPlan.MonitorPort} is already in use."));
            }
        }

        return issues;
    }

    private bool IsPathUnderAegisOrAbsolute(string path)
    {
        return Path.IsPathFullyQualified(path)
            && (path.StartsWith(_paths.RootDirectory, StringComparison.OrdinalIgnoreCase) || Path.GetPathRoot(path) is not null);
    }

    private static bool IsTcpPortAvailable(int port)
    {
        try
        {
            var listener = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, port);
            listener.Start();
            listener.Stop();
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static VmValidationIssue Error(string code, string message) => new()
    {
        Severity = ValidationSeverity.Error,
        Code = code,
        Message = message
    };

    private static VmValidationIssue Warning(string code, string message) => new()
    {
        Severity = ValidationSeverity.Warning,
        Code = code,
        Message = message
    };
}

