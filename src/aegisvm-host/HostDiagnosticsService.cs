using System.Diagnostics;
using AegisVM.Backends;
using AegisVM.Core;

namespace AegisVM.Host;

public sealed class HostDiagnosticsService
{
    private readonly AegisPaths _paths;

    public HostDiagnosticsService(AegisPaths paths)
    {
        _paths = paths;
    }

    public async Task<DiagnosticReport> RunAsync(BackendHealth backendHealth, CancellationToken cancellationToken = default)
    {
        var report = new DiagnosticReport();
        report.Checks.Add(new DiagnosticCheckResult
        {
            Name = "Backend health",
            Status = backendHealth.State switch
            {
                BackendHealthState.Ready => DiagnosticStatus.Pass,
                BackendHealthState.Warning => DiagnosticStatus.Warning,
                BackendHealthState.MissingDependency or BackendHealthState.Error => DiagnosticStatus.Fail,
                _ => DiagnosticStatus.Unknown
            },
            Detail = backendHealth.StatusMessage
        });

        report.Checks.Add(CheckPath("QEMU executable", backendHealth.QemuPath));
        report.Checks.Add(CheckPath("QEMU image tool", backendHealth.QemuImgPath));
        report.Checks.Add(CheckPath("UEFI firmware", backendHealth.FirmwarePath, warningOnly: true));
        report.Checks.Add(CheckDiskSpace());
        report.Checks.Add(CheckRuntimeFolders());
        report.Checks.Add(CheckMemory());
        report.Checks.Add(await CheckSystemInfoAsync(cancellationToken));
        report.Checks.Add(await CheckWindowsFeatureAsync("HypervisorPlatform", "WHPX / Windows Hypervisor Platform", cancellationToken));
        report.Checks.Add(await CheckWindowsFeatureAsync("Microsoft-Hyper-V-All", "Hyper-V feature", cancellationToken));
        report.Checks.Add(new DiagnosticCheckResult
        {
            Name = "Networking",
            Status = File.Exists(backendHealth.QemuPath) ? DiagnosticStatus.Pass : DiagnosticStatus.Warning,
            Detail = "QEMU user-mode NAT requires no host driver. Bridged/host-only networking is not implemented yet."
        });

        return report;
    }

    private DiagnosticCheckResult CheckPath(string name, string? path, bool warningOnly = false)
    {
        var exists = !string.IsNullOrWhiteSpace(path) && File.Exists(path);
        return new DiagnosticCheckResult
        {
            Name = name,
            Status = exists ? DiagnosticStatus.Pass : warningOnly ? DiagnosticStatus.Warning : DiagnosticStatus.Fail,
            Detail = exists ? path! : "Not found"
        };
    }

    private DiagnosticCheckResult CheckDiskSpace()
    {
        try
        {
            _paths.EnsureCreated();
            var root = Path.GetPathRoot(_paths.RootDirectory);
            var drive = DriveInfo.GetDrives().FirstOrDefault(item => string.Equals(item.Name, root, StringComparison.OrdinalIgnoreCase));
            if (drive is null)
            {
                return new DiagnosticCheckResult { Name = "Disk space", Status = DiagnosticStatus.Unknown, Detail = "Unable to resolve runtime drive." };
            }

            var freeGb = drive.AvailableFreeSpace / 1024d / 1024d / 1024d;
            return new DiagnosticCheckResult
            {
                Name = "Disk space",
                Status = freeGb >= 40 ? DiagnosticStatus.Pass : freeGb >= 15 ? DiagnosticStatus.Warning : DiagnosticStatus.Fail,
                Detail = $"{freeGb:0.0} GB free on {drive.Name}"
            };
        }
        catch (Exception ex)
        {
            return new DiagnosticCheckResult { Name = "Disk space", Status = DiagnosticStatus.Unknown, Detail = ex.Message };
        }
    }

    private DiagnosticCheckResult CheckRuntimeFolders()
    {
        try
        {
            _paths.EnsureCreated();
            return new DiagnosticCheckResult
            {
                Name = "Runtime folders",
                Status = DiagnosticStatus.Pass,
                Detail = _paths.RootDirectory
            };
        }
        catch (Exception ex)
        {
            return new DiagnosticCheckResult { Name = "Runtime folders", Status = DiagnosticStatus.Fail, Detail = ex.Message };
        }
    }

    private static DiagnosticCheckResult CheckMemory()
    {
        var gcInfo = GC.GetGCMemoryInfo();
        var totalMb = gcInfo.TotalAvailableMemoryBytes > 0 ? gcInfo.TotalAvailableMemoryBytes / 1024 / 1024 : 0;
        return new DiagnosticCheckResult
        {
            Name = "RAM availability",
            Status = totalMb >= 8192 ? DiagnosticStatus.Pass : totalMb >= 4096 ? DiagnosticStatus.Warning : DiagnosticStatus.Unknown,
            Detail = totalMb > 0 ? $"{totalMb} MB reported available to .NET runtime" : "Unable to query total physical RAM without platform API package."
        };
    }

    private static async Task<DiagnosticCheckResult> CheckSystemInfoAsync(CancellationToken cancellationToken)
    {
        var output = await RunProcessAsync("systeminfo.exe", "", cancellationToken);
        if (string.IsNullOrWhiteSpace(output))
        {
            return new DiagnosticCheckResult { Name = "Virtualization support", Status = DiagnosticStatus.Unknown, Detail = "systeminfo.exe did not return data." };
        }

        var enabled = output.Contains("Virtualization Enabled In Firmware: Yes", StringComparison.OrdinalIgnoreCase);
        var hypervisor = output.Contains("A hypervisor has been detected", StringComparison.OrdinalIgnoreCase);
        var detail = enabled
            ? "Virtualization appears enabled in firmware."
            : hypervisor
                ? "A hypervisor is detected; virtualization support is likely active."
                : "Could not confirm firmware virtualization support.";

        return new DiagnosticCheckResult
        {
            Name = "Virtualization support",
            Status = enabled || hypervisor ? DiagnosticStatus.Pass : DiagnosticStatus.Warning,
            Detail = detail
        };
    }

    private static async Task<DiagnosticCheckResult> CheckWindowsFeatureAsync(string featureName, string displayName, CancellationToken cancellationToken)
    {
        var output = await RunProcessAsync("dism.exe", $"/Online /Get-FeatureInfo /FeatureName:{featureName}", cancellationToken);
        if (string.IsNullOrWhiteSpace(output))
        {
            return new DiagnosticCheckResult { Name = displayName, Status = DiagnosticStatus.Unknown, Detail = "Unable to query Windows optional feature state." };
        }

        var enabled = output.Contains("State : Enabled", StringComparison.OrdinalIgnoreCase);
        var disabled = output.Contains("State : Disabled", StringComparison.OrdinalIgnoreCase);
        return new DiagnosticCheckResult
        {
            Name = displayName,
            Status = enabled ? DiagnosticStatus.Pass : disabled ? DiagnosticStatus.Warning : DiagnosticStatus.Unknown,
            Detail = enabled ? "Enabled" : disabled ? "Disabled" : "Unknown"
        };
    }

    private static async Task<string> RunProcessAsync(string fileName, string arguments, CancellationToken cancellationToken)
    {
        try
        {
            var startInfo = new ProcessStartInfo
            {
                FileName = fileName,
                Arguments = arguments,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };

            using var process = Process.Start(startInfo);
            if (process is null)
            {
                return string.Empty;
            }

            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(TimeSpan.FromSeconds(8));
            var output = await process.StandardOutput.ReadToEndAsync(timeout.Token);
            var error = await process.StandardError.ReadToEndAsync(timeout.Token);
            await process.WaitForExitAsync(timeout.Token);
            return output + Environment.NewLine + error;
        }
        catch
        {
            return string.Empty;
        }
    }
}

