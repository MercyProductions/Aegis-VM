using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Security.Principal;
using Microsoft.Win32;

namespace AegisVMCore.Controller;

public static class HostDiagnostics
{
    private const uint PfSecondLevelAddressTranslation = 20;
    private const uint PfVirtFirmwareEnabled = 21;

    public static async Task<AegisHostCapabilityReport> CollectAsync(CancellationToken cancellationToken = default)
    {
        var warnings = new List<string>();
        var isWindows = OperatingSystem.IsWindows();
        var isElevated = IsElevated();
        var firmwareVirtualization = isWindows ? IsProcessorFeaturePresentSafe(PfVirtFirmwareEnabled) : null;
        var slat = isWindows ? IsProcessorFeaturePresentSafe(PfSecondLevelAddressTranslation) : null;
        var hypervisorPresent = isWindows ? await QueryPowerShellBooleanAsync("(Get-CimInstance -ClassName Win32_ComputerSystem).HypervisorPresent", cancellationToken) : null;
        var cpuVendor = isWindows ? ReadRegistryString(@"HARDWARE\DESCRIPTION\System\CentralProcessor\0", "VendorIdentifier") ?? "unknown" : "unknown";
        var vbsEnabled = ReadRegistryDword(@"SYSTEM\CurrentControlSet\Control\DeviceGuard", "EnableVirtualizationBasedSecurity");
        var hvciEnabled = ReadRegistryDword(@"SYSTEM\CurrentControlSet\Control\DeviceGuard\Scenarios\HypervisorEnforcedCodeIntegrity", "Enabled");
        var driverPresent = isWindows && DriverClient.IsDriverDevicePresent();

        if (firmwareVirtualization == false)
        {
            warnings.Add("Firmware virtualization is not reported as enabled by Windows. Check BIOS/UEFI virtualization settings before VMX/SVM tests.");
        }

        if (hypervisorPresent == true)
        {
            warnings.Add("A hypervisor is already present. Raw VMX/SVM ownership may conflict with Hyper-V, VBS, WSL2, Sandbox, or Memory Integrity.");
        }

        if (vbsEnabled == true || hvciEnabled == true)
        {
            warnings.Add("VBS or HVCI appears enabled. Treat raw VMX/SVM experiments as blocked unless a dedicated test boot profile disables them.");
        }

        if (!driverPresent)
        {
            warnings.Add("AegisVMCore driver device is not present. Driver commands will fail until a signed test driver is installed and started.");
        }

        return new AegisHostCapabilityReport(
            Environment.MachineName,
            RuntimeInformation.OSDescription,
            RuntimeInformation.ProcessArchitecture.ToString(),
            isWindows,
            isElevated,
            cpuVendor,
            firmwareVirtualization,
            slat,
            hypervisorPresent,
            vbsEnabled,
            hvciEnabled,
            driverPresent ? "DevicePresent" : "NotLoaded",
            warnings);
    }

    private static bool IsElevated()
    {
        if (!OperatingSystem.IsWindows())
        {
            return false;
        }

        using var identity = WindowsIdentity.GetCurrent();
        var principal = new WindowsPrincipal(identity);
        return principal.IsInRole(WindowsBuiltInRole.Administrator);
    }

    private static bool? IsProcessorFeaturePresentSafe(uint feature)
    {
        try
        {
            return IsProcessorFeaturePresent(feature);
        }
        catch
        {
            return null;
        }
    }

    private static bool? ReadRegistryDword(string subKey, string valueName)
    {
        if (!OperatingSystem.IsWindows())
        {
            return null;
        }

        try
        {
            var value = Registry.GetValue($@"HKEY_LOCAL_MACHINE\{subKey}", valueName, null);
            return value is int i ? i != 0 : null;
        }
        catch
        {
            return null;
        }
    }

    private static string? ReadRegistryString(string subKey, string valueName)
    {
        if (!OperatingSystem.IsWindows())
        {
            return null;
        }

        try
        {
            return Registry.GetValue($@"HKEY_LOCAL_MACHINE\{subKey}", valueName, null)?.ToString();
        }
        catch
        {
            return null;
        }
    }

    private static async Task<bool?> QueryPowerShellBooleanAsync(string expression, CancellationToken cancellationToken)
    {
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = "powershell.exe",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            psi.ArgumentList.Add("-NoProfile");
            psi.ArgumentList.Add("-NonInteractive");
            psi.ArgumentList.Add("-ExecutionPolicy");
            psi.ArgumentList.Add("Bypass");
            psi.ArgumentList.Add("-Command");
            psi.ArgumentList.Add($"[Console]::Write(({expression}).ToString())");

            using var process = Process.Start(psi);
            if (process is null)
            {
                return null;
            }

            var outputTask = process.StandardOutput.ReadToEndAsync(cancellationToken);
            await process.WaitForExitAsync(cancellationToken);

            if (process.ExitCode != 0)
            {
                return null;
            }

            var output = (await outputTask).Trim();
            return bool.TryParse(output, out var value) ? value : null;
        }
        catch
        {
            return null;
        }
    }

    [DllImport("kernel32.dll", SetLastError = false)]
    private static extern bool IsProcessorFeaturePresent(uint processorFeature);
}

