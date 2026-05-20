using System.Runtime.InteropServices;
using AegisVM.Core;

namespace AegisVM.Host;

public sealed class PerformanceProfileService
{
    public IReadOnlyList<PerformanceProfileDefinition> GetProfiles(OsType osType, HostResourceSnapshot? host = null)
    {
        host ??= CaptureHostResources();
        var isWindows = osType is OsType.Windows11 or OsType.Windows10;
        return
        [
            new PerformanceProfileDefinition
            {
                Preset = PerformancePreset.LowResource,
                DisplayName = "Low Resource",
                Summary = "Keeps host overhead low for small Linux labs or light compatibility checks.",
                RecommendedCpuCount = ClampCpu(isWindows ? 2 : 1, host),
                RecommendedMemoryMb = ClampMemory(isWindows ? 4096 : 2048, host),
                DiskCacheMode = DiskCacheMode.Writethrough,
                AccelerationMode = AccelerationMode.Auto,
                AllowTcgFallback = true,
                Changes = ["Conservative CPU allocation", "Lower RAM allocation", "Writethrough disk cache for safer writes", "Automatic acceleration with fallback"]
            },
            new PerformanceProfileDefinition
            {
                Preset = PerformancePreset.Balanced,
                DisplayName = "Balanced",
                Summary = "Default daily-use profile with good guest responsiveness and reasonable host headroom.",
                RecommendedCpuCount = ClampCpu(isWindows ? 4 : 2, host),
                RecommendedMemoryMb = ClampMemory(isWindows ? 8192 : 4096, host),
                DiskCacheMode = DiskCacheMode.Writeback,
                AccelerationMode = AccelerationMode.Auto,
                AllowTcgFallback = true,
                Changes = ["Balanced vCPU allocation", "Recommended RAM for the selected OS", "Writeback disk cache", "Automatic WHPX/TCG fallback"]
            },
            new PerformanceProfileDefinition
            {
                Preset = PerformancePreset.Performance,
                DisplayName = "Performance",
                Summary = "Prioritizes guest speed while still leaving reserve CPU and RAM for the host.",
                RecommendedCpuCount = ClampCpu(isWindows ? 6 : 4, host),
                RecommendedMemoryMb = ClampMemory(isWindows ? 12288 : 8192, host),
                DiskCacheMode = DiskCacheMode.Writeback,
                AccelerationMode = AccelerationMode.Whpx,
                AllowTcgFallback = true,
                Changes = ["Higher vCPU allocation", "Higher RAM allocation", "Writeback disk cache", "Prefer WHPX acceleration"]
            },
            new PerformanceProfileDefinition
            {
                Preset = PerformancePreset.DeveloperMode,
                DisplayName = "Developer / Test",
                Summary = "Useful for build/test workloads with extra RAM and predictable disk behavior.",
                RecommendedCpuCount = ClampCpu(isWindows ? 4 : 4, host),
                RecommendedMemoryMb = ClampMemory(isWindows ? 12288 : 6144, host),
                DiskCacheMode = DiskCacheMode.None,
                AccelerationMode = AccelerationMode.Whpx,
                AllowTcgFallback = true,
                Changes = ["Moderate-high vCPU allocation", "Extra RAM for tools and test services", "Bypass host page cache where QEMU supports it", "Prefer WHPX acceleration"]
            }
        ];
    }

    public PerformanceProfileDefinition GetProfile(PerformancePreset preset, OsType osType)
    {
        return GetProfiles(osType).FirstOrDefault(profile => profile.Preset == preset)
            ?? GetProfiles(osType).First(profile => profile.Preset == PerformancePreset.Balanced);
    }

    public PerformanceTuningReport Analyze(VmProfile profile)
    {
        var host = CaptureHostResources();
        var report = new PerformanceTuningReport
        {
            VmId = profile.Id,
            VmName = profile.Name,
            Preset = profile.Preset,
            CpuCount = profile.Hardware.CpuCount,
            MemoryMb = profile.Hardware.MemoryMb,
            DiskCacheMode = profile.Tuning.DiskCacheMode,
            AccelerationMode = profile.Backend.Acceleration,
            AllowTcgFallback = profile.Backend.AllowTcgFallback,
            Host = host
        };

        AddCpuDiagnostics(profile, host, report);
        AddMemoryDiagnostics(profile, host, report);
        AddDiskCacheDiagnostics(profile, report);
        AddAccelerationDiagnostics(profile, report);
        return report;
    }

    public HostResourceSnapshot CaptureHostResources()
    {
        var snapshot = new HostResourceSnapshot
        {
            LogicalProcessorCount = Math.Max(1, Environment.ProcessorCount)
        };

        if (OperatingSystem.IsWindows() && TryGetWindowsMemoryStatus(out var status))
        {
            snapshot.TotalMemoryMb = (long)(status.ullTotalPhys / 1024 / 1024);
            snapshot.AvailableMemoryMb = (long)(status.ullAvailPhys / 1024 / 1024);
        }
        else
        {
            var gcInfo = GC.GetGCMemoryInfo();
            snapshot.TotalMemoryMb = gcInfo.TotalAvailableMemoryBytes > 0
                ? gcInfo.TotalAvailableMemoryBytes / 1024 / 1024
                : 0;
            snapshot.AvailableMemoryMb = snapshot.TotalMemoryMb;
        }

        snapshot.RecommendedMaxCpuCount = Math.Max(1, snapshot.LogicalProcessorCount <= 2 ? 1 : snapshot.LogicalProcessorCount - 2);
        snapshot.RecommendedMaxMemoryMb = snapshot.AvailableMemoryMb > 0
            ? Math.Max(512, (long)(snapshot.AvailableMemoryMb * 0.75))
            : 0;
        return snapshot;
    }

    private static void AddCpuDiagnostics(VmProfile profile, HostResourceSnapshot host, PerformanceTuningReport report)
    {
        if (profile.Hardware.CpuCount < 1)
        {
            report.Items.Add(Fail("cpu.invalid", "CPU count must be at least 1.", "Choose one or more vCPUs."));
            return;
        }

        if (profile.Hardware.CpuCount > host.LogicalProcessorCount)
        {
            report.Items.Add(Fail(
                "cpu.over-host",
                $"VM requests {profile.Hardware.CpuCount} vCPUs, but the host reports {host.LogicalProcessorCount} logical processors.",
                "Reduce vCPU count or expect heavy scheduling contention."));
            return;
        }

        if (profile.Hardware.CpuCount > host.RecommendedMaxCpuCount)
        {
            report.Items.Add(Warning(
                "cpu.host-headroom",
                $"VM uses {profile.Hardware.CpuCount} vCPUs. Recommended maximum is {host.RecommendedMaxCpuCount} to keep the host responsive.",
                "Use Balanced or reduce CPU count if the host becomes sluggish."));
            return;
        }

        report.Items.Add(Pass("cpu.ok", $"CPU allocation looks safe: {profile.Hardware.CpuCount} vCPU.", "No action needed."));
    }

    private static void AddMemoryDiagnostics(VmProfile profile, HostResourceSnapshot host, PerformanceTuningReport report)
    {
        if (profile.Hardware.MemoryMb < 512)
        {
            report.Items.Add(Fail("memory.invalid", "RAM must be at least 512 MB.", "Increase VM memory."));
            return;
        }

        if (host.AvailableMemoryMb > 0 && profile.Hardware.MemoryMb > host.AvailableMemoryMb)
        {
            report.Items.Add(Fail(
                "memory.over-available",
                $"VM requests {profile.Hardware.MemoryMb} MB RAM, but the host reports about {host.AvailableMemoryMb} MB available.",
                "Close other apps, reduce VM RAM, or choose Low Resource/Balanced."));
            return;
        }

        if (host.RecommendedMaxMemoryMb > 0 && profile.Hardware.MemoryMb > host.RecommendedMaxMemoryMb)
        {
            report.Items.Add(Warning(
                "memory.host-headroom",
                $"VM RAM is {profile.Hardware.MemoryMb} MB. Recommended maximum for current host headroom is {host.RecommendedMaxMemoryMb} MB.",
                "Use a smaller profile if the host begins paging or stuttering."));
            return;
        }

        report.Items.Add(Pass("memory.ok", $"RAM allocation looks safe: {profile.Hardware.MemoryMb} MB.", "No action needed."));
    }

    private static void AddDiskCacheDiagnostics(VmProfile profile, PerformanceTuningReport report)
    {
        switch (profile.Tuning.DiskCacheMode)
        {
            case DiskCacheMode.Unsafe:
                report.Items.Add(Warning(
                    "disk-cache.unsafe",
                    "Unsafe disk cache can lose guest data if the host or QEMU crashes.",
                    "Use Writeback for performance or Writethrough for safer writes."));
                break;
            case DiskCacheMode.Writethrough:
                report.Items.Add(Warning(
                    "disk-cache.safe-slower",
                    "Writethrough cache favors write safety but can reduce disk performance.",
                    "Use Writeback for daily performance after snapshots/backups are in place."));
                break;
            case DiskCacheMode.None:
                report.Items.Add(Warning(
                    "disk-cache.direct",
                    "Cache=None can be useful for testing but may behave differently across host disks.",
                    "Use Writeback if disk latency becomes inconsistent."));
                break;
            default:
                report.Items.Add(Pass("disk-cache.ok", "Writeback disk cache is selected.", "No action needed."));
                break;
        }
    }

    private static void AddAccelerationDiagnostics(VmProfile profile, PerformanceTuningReport report)
    {
        switch (profile.Backend.Acceleration)
        {
            case AccelerationMode.Tcg:
                report.Items.Add(Warning(
                    "acceleration.tcg",
                    "TCG is portable but much slower than WHPX on Windows hosts.",
                    "Use Auto or WHPX when hardware virtualization is available."));
                break;
            case AccelerationMode.Native:
                report.Items.Add(Fail(
                    "acceleration.native-unavailable",
                    "Native AegisVMCore acceleration is experimental and is not a production QEMU launch mode.",
                    "Use Auto, WHPX, or TCG."));
                break;
            case AccelerationMode.Whpx:
            case AccelerationMode.HyperV:
                report.Items.Add(Pass("acceleration.whpx", "WHPX acceleration is preferred for QEMU on Windows.", "Run backend diagnostics if launch fails."));
                break;
            default:
                report.Items.Add(Pass("acceleration.auto", "Automatic acceleration will prefer WHPX and fall back only when allowed.", "No action needed."));
                break;
        }

        if (!profile.Backend.AllowTcgFallback && profile.Backend.Acceleration is AccelerationMode.Auto or AccelerationMode.Whpx or AccelerationMode.HyperV)
        {
            report.Items.Add(Warning(
                "acceleration.no-fallback",
                "TCG fallback is disabled. Launch can fail outright if WHPX is unavailable.",
                "Keep fallback enabled unless you are validating acceleration behavior."));
        }
    }

    private static int ClampCpu(int requested, HostResourceSnapshot host)
    {
        return Math.Max(1, Math.Min(requested, Math.Max(1, host.RecommendedMaxCpuCount)));
    }

    private static int ClampMemory(int requestedMb, HostResourceSnapshot host)
    {
        if (host.RecommendedMaxMemoryMb <= 0)
        {
            return requestedMb;
        }

        return Math.Max(512, (int)Math.Min(requestedMb, host.RecommendedMaxMemoryMb));
    }

    private static PerformanceTuningItem Pass(string code, string message, string recovery) => new()
    {
        Status = DiagnosticStatus.Pass,
        Code = code,
        Message = message,
        Recovery = recovery
    };

    private static PerformanceTuningItem Warning(string code, string message, string recovery) => new()
    {
        Status = DiagnosticStatus.Warning,
        Code = code,
        Message = message,
        Recovery = recovery
    };

    private static PerformanceTuningItem Fail(string code, string message, string recovery) => new()
    {
        Status = DiagnosticStatus.Fail,
        Code = code,
        Message = message,
        Recovery = recovery
    };

    private static bool TryGetWindowsMemoryStatus(out MemoryStatusEx status)
    {
        status = new MemoryStatusEx();
        status.dwLength = (uint)Marshal.SizeOf<MemoryStatusEx>();
        return GlobalMemoryStatusEx(ref status);
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GlobalMemoryStatusEx(ref MemoryStatusEx lpBuffer);

    [StructLayout(LayoutKind.Sequential)]
    private struct MemoryStatusEx
    {
        public uint dwLength;
        public uint dwMemoryLoad;
        public ulong ullTotalPhys;
        public ulong ullAvailPhys;
        public ulong ullTotalPageFile;
        public ulong ullAvailPageFile;
        public ulong ullTotalVirtual;
        public ulong ullAvailVirtual;
        public ulong ullAvailExtendedVirtual;
    }
}
