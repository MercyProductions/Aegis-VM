using AegisVM.Core;

namespace AegisVM.Host;

public sealed class MonitoringService
{
    public void RecordSample(VmProfile profile, VmMetrics metrics)
    {
        profile.Monitoring.RecentSamples.Add(new VmMetricSample
        {
            Timestamp = metrics.Timestamp,
            CpuUsagePercent = metrics.CpuUsagePercent,
            MemoryUsagePercent = metrics.MemoryUsagePercent,
            DiskMbps = metrics.DiskReadMbps + metrics.DiskWriteMbps,
            NetworkMbps = metrics.NetworkRxMbps + metrics.NetworkTxMbps
        });

        while (profile.Monitoring.RecentSamples.Count > 180)
        {
            profile.Monitoring.RecentSamples.RemoveAt(0);
        }
    }

    public void MarkStarted(VmProfile profile)
    {
        profile.Monitoring.LastStartedAt = DateTimeOffset.UtcNow;
    }

    public void MarkStopped(VmProfile profile)
    {
        var now = DateTimeOffset.UtcNow;
        if (profile.Monitoring.LastStartedAt is not null)
        {
            profile.Monitoring.TotalUptime += now - profile.Monitoring.LastStartedAt.Value;
        }

        profile.Monitoring.LastStoppedAt = now;
    }

    public void MarkCrashed(VmProfile profile)
    {
        profile.Monitoring.CrashCount++;
        profile.Monitoring.LastCrashAt = DateTimeOffset.UtcNow;
    }
}

