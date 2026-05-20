using System.Diagnostics;
using AegisVM.Backends;
using AegisVM.Core;

namespace AegisVM.Host;

public sealed class BackendBenchmarkService
{
    public async Task<BackendBenchmarkResult> RunAsync(IBackendAdapter? adapter, BackendHealth health, VmProfile? profile, CancellationToken cancellationToken = default)
    {
        var result = new BackendBenchmarkResult
        {
            BackendId = health.BackendId,
            Summary = "Backend benchmark completed."
        };

        result.EnvironmentScore = health.State switch
        {
            BackendHealthState.Ready => 100,
            BackendHealthState.Warning => 70,
            BackendHealthState.MissingDependency => 10,
            BackendHealthState.Error => 0,
            _ => 30
        };

        if (health.WhpxAvailable)
        {
            result.Notes.Add("WHPX acceleration appears available.");
            result.EnvironmentScore = Math.Min(100, result.EnvironmentScore + 10);
        }

        if (adapter is not null && profile is not null)
        {
            var sw = Stopwatch.StartNew();
            var plan = await adapter.BuildLaunchPlan(profile, cancellationToken);
            sw.Stop();
            result.LaunchPlanScore = plan.ValidationErrors.Count == 0 ? 100 : Math.Max(0, 80 - plan.ValidationErrors.Count * 20);
            result.Notes.Add($"Launch plan generated in {sw.ElapsedMilliseconds} ms.");
        }
        else
        {
            result.LaunchPlanScore = 50;
            result.Notes.Add("No VM selected for launch-plan benchmark.");
        }

        result.DiskScore = health.QemuImgPath is not null && File.Exists(health.QemuImgPath) ? 90 : 20;
        result.OverallScore = Math.Round((result.EnvironmentScore * 0.45) + (result.LaunchPlanScore * 0.35) + (result.DiskScore * 0.2), 1);
        result.Summary = result.OverallScore >= 85 ? "Excellent" : result.OverallScore >= 65 ? "Usable" : "Needs attention";
        return result;
    }
}

