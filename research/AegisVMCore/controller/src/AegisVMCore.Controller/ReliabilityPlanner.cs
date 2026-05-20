using System.Text.Json;

namespace AegisVMCore.Controller;

public static class ReliabilityPlanner
{
    public static AegisReliabilityPlan CreateDefaultPlan()
    {
        return new AegisReliabilityPlan(
            "AegisVMCore Phase 16 performance profiling and reliability",
            "aegisvmcore.reliability.v0",
            CreateProfilerPlan(),
            CreateBaselineExitAnalytics(),
            CreateHostResourceMonitor(),
            CreateGuestResourceReporting(),
            CreateLatencyTargets(),
            CreateStressTests(),
            CreateCrashReportFormat(),
            CreateLeakDetectionRules(),
            CreateWatchdogRules(),
            CreateAutomatedReportSections(),
            CreateStabilityTestPlan(),
            CreateCodingOrder(),
            CreateTestingChecklist(),
            CreateKnownLimitations());
    }

    public static AegisReliabilitySmokeResult RunSmokeTests()
    {
        var plan = CreateDefaultPlan();
        var started = DateTimeOffset.UtcNow;
        var exitWindow = new AegisVmExitAnalytics(
            TimeSpan.FromSeconds(10),
            TotalExits: 2400,
            ExitsPerSecond: 240,
            Counters:
            [
                new AegisVmExitCounter(AegisVmExitCategory.IoPort, 1200, 3.5, 18.0),
                new AegisVmExitCounter(AegisVmExitCategory.Mmio, 600, 5.2, 24.0),
                new AegisVmExitCounter(AegisVmExitCategory.Cpuid, 40, 2.0, 4.2),
                new AegisVmExitCounter(AegisVmExitCategory.Hlt, 560, 1.1, 3.0)
            ],
            HotspotRules: plan.VmExitAnalytics.HotspotRules);

        var hostSnapshots = new[]
        {
            new AegisHostResourceSnapshot(started, 18.2, 11.4, 420UL * 1024UL * 1024UL, 520UL * 1024UL * 1024UL, 2048UL * 1024UL * 1024UL, 8UL * 1024UL * 1024UL, 4UL * 1024UL * 1024UL, 512UL * 1024UL, 384UL * 1024UL),
            new AegisHostResourceSnapshot(started.AddSeconds(30), 19.8, 12.1, 428UL * 1024UL * 1024UL, 530UL * 1024UL * 1024UL, 2048UL * 1024UL * 1024UL, 9UL * 1024UL * 1024UL, 5UL * 1024UL * 1024UL, 768UL * 1024UL, 512UL * 1024UL)
        };

        var guestReports = new[]
        {
            new AegisGuestResourceReport(started.AddSeconds(10), GuestToolsAvailable: true, 7.5, 768UL * 1024UL * 1024UL, 2UL * 1024UL * 1024UL, 1UL * 1024UL * 1024UL, "guest-tools"),
            new AegisGuestResourceReport(started.AddSeconds(40), GuestToolsAvailable: true, 8.1, 780UL * 1024UL * 1024UL, 3UL * 1024UL * 1024UL, 2UL * 1024UL * 1024UL, "guest-tools")
        };

        var latencies = new[]
        {
            new AegisLatencySample(AegisLatencyChannel.DiskRead, 1.4, 5.6, 11.2, 18.3, 800),
            new AegisLatencySample(AegisLatencyChannel.DiskWrite, 2.2, 8.1, 15.8, 22.4, 700),
            new AegisLatencySample(AegisLatencyChannel.NetworkRx, 0.9, 2.5, 5.0, 7.2, 500),
            new AegisLatencySample(AegisLatencyChannel.DisplayPresent, 8.0, 16.6, 28.0, 34.0, 120)
        };

        var findings = BuildFindings(exitWindow, hostSnapshots, guestReports, latencies);
        var report = new AegisReliabilityReport(
            $"rel-{Guid.NewGuid():N}",
            started,
            started.AddMinutes(2),
            [exitWindow],
            hostSnapshots,
            guestReports,
            latencies,
            findings);

        var triggeredWatchdogs = WatchdogEvaluator.Evaluate(plan.Watchdogs, new Dictionary<AegisWatchdogCondition, TimeSpan>
        {
            [AegisWatchdogCondition.NoHeartbeat] = TimeSpan.FromSeconds(4),
            [AegisWatchdogCondition.VcpuNoProgress] = TimeSpan.FromSeconds(2),
            [AegisWatchdogCondition.DisplayNoPresent] = TimeSpan.FromSeconds(1)
        });

        var tests = new List<AegisReliabilityTestResult>();
        tests.Add(new AegisReliabilityTestResult(
            "exit-counter-total-matches-window",
            exitWindow.Counters.Aggregate(0UL, (total, counter) => total + counter.Count) == exitWindow.TotalExits,
            $"totalExits={exitWindow.TotalExits}"));
        tests.Add(new AegisReliabilityTestResult(
            "host-memory-growth-within-limit",
            ResourceLeakAnalyzer.CalculateGrowthBytes(hostSnapshots.Select(snapshot => snapshot.WorkingSetBytes)) <= 16UL * 1024UL * 1024UL,
            $"growth={ResourceLeakAnalyzer.CalculateGrowthBytes(hostSnapshots.Select(snapshot => snapshot.WorkingSetBytes))} bytes"));
        tests.Add(new AegisReliabilityTestResult(
            "latency-samples-include-core-channels",
            new[] { AegisLatencyChannel.DiskRead, AegisLatencyChannel.DiskWrite, AegisLatencyChannel.NetworkRx, AegisLatencyChannel.DisplayPresent }
                .All(channel => latencies.Any(sample => sample.Channel == channel)),
            $"latencies={latencies.Length}"));
        tests.Add(new AegisReliabilityTestResult(
            "watchdog-does-not-trigger-healthy-session",
            triggeredWatchdogs.Count == 0,
            $"triggered={triggeredWatchdogs.Count}"));
        tests.Add(new AegisReliabilityTestResult(
            "crash-report-has-required-fields",
            plan.CrashReport.RequiredFields.Contains("vmId") &&
            plan.CrashReport.RequiredFields.Contains("lastVmExitReason") &&
            plan.CrashReport.RequiredFields.Contains("recoveryAction"),
            string.Join(", ", plan.CrashReport.RequiredFields)));
        tests.Add(new AegisReliabilityTestResult(
            "stress-suite-covers-repeated-boot-and-crash-recovery",
            plan.StressTests.Any(test => test.Kind == AegisStressTestKind.RepeatedBootShutdown) &&
            plan.StressTests.Any(test => test.Kind == AegisStressTestKind.CrashRecoveryLoop),
            $"stressTests={plan.StressTests.Count}"));

        var events = new List<AegisReliabilityEvent>
        {
            CreateEvent("reliability.profiler.sample", "info", new Dictionary<string, object?>
            {
                ["sampleIntervalMs"] = plan.Profiler.SampleInterval.TotalMilliseconds,
                ["metrics"] = plan.Profiler.Metrics.Count
            }),
            CreateEvent("reliability.exits.window_completed", "info", new Dictionary<string, object?>
            {
                ["totalExits"] = exitWindow.TotalExits,
                ["exitsPerSecond"] = exitWindow.ExitsPerSecond
            }),
            CreateEvent("reliability.report.generated", "info", new Dictionary<string, object?>
            {
                ["reportId"] = report.ReportId,
                ["findings"] = report.Findings.Count
            }),
            CreateEvent("reliability.watchdog.evaluated", "info", new Dictionary<string, object?>
            {
                ["rules"] = plan.Watchdogs.Count,
                ["triggered"] = triggeredWatchdogs.Count
            })
        };

        return new AegisReliabilitySmokeResult(
            "AegisVMCore Phase 16 reliability smoke",
            plan,
            report,
            triggeredWatchdogs,
            tests,
            events);
    }

    public static AegisReliabilityEvent CreateSampleEvent()
    {
        return CreateEvent("reliability.report.generated", "info", new Dictionary<string, object?>
        {
            ["vmId"] = "vm.reliability-lab",
            ["phase"] = "phase-16-harness",
            ["summary"] = "sample reliability report event"
        });
    }

    public static AegisReliabilityConfigValidation ValidateConfigFile(string configPath)
    {
        var errors = new List<string>();
        if (!File.Exists(configPath))
        {
            return new AegisReliabilityConfigValidation(configPath, false, ["Config file does not exist."]);
        }

        try
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(configPath));
            var root = doc.RootElement;
            Require(root, "schemaVersion", errors);
            Require(root, "vmId", errors);
            Require(root, "profiler", errors);
            Require(root, "vmExitAnalytics", errors);
            Require(root, "resourceMonitor", errors);
            Require(root, "latencyTracking", errors);
            Require(root, "stressTests", errors);
            Require(root, "watchdogs", errors);
            Require(root, "crashReports", errors);
            Require(root, "leakDetection", errors);
            Require(root, "reports", errors);

            if (root.TryGetProperty("schemaVersion", out var schema) &&
                schema.GetString() != "aegisvmcore.reliability.v0")
            {
                errors.Add("schemaVersion must be aegisvmcore.reliability.v0.");
            }
        }
        catch (Exception ex)
        {
            errors.Add(ex.Message);
        }

        return new AegisReliabilityConfigValidation(configPath, errors.Count == 0, errors);
    }

    private static AegisProfilerPlan CreateProfilerPlan()
    {
        return new AegisProfilerPlan(
            "profiler.default",
            TimeSpan.FromSeconds(1),
            [
                AegisReliabilityMetricKind.VmExitRate,
                AegisReliabilityMetricKind.CpuOverhead,
                AegisReliabilityMetricKind.MemoryWorkingSet,
                AegisReliabilityMetricKind.DiskLatency,
                AegisReliabilityMetricKind.NetworkLatency,
                AegisReliabilityMetricKind.DisplayLatency,
                AegisReliabilityMetricKind.BootDuration,
                AegisReliabilityMetricKind.ShutdownDuration,
                AegisReliabilityMetricKind.CrashFrequency,
                AegisReliabilityMetricKind.LeakGrowth
            ],
            [
                "Aegis structured JSONL events",
                "future ETW provider",
                "future Windows Performance Recorder profile",
                "guest tools resource reports when available"
            ],
            [
                "Collect low-overhead 1 second samples during normal sessions.",
                "Enable high-frequency VM-exit sampling only in diagnostics mode.",
                "Use monotonic timestamps for latency measurements.",
                "Never block vCPU execution on report writing.",
                "Flush crash-critical events synchronously before destructive cleanup."
            ],
            [
                "jsonl",
                "summary.json",
                "future etl",
                "future html"
            ]);
    }

    private static AegisVmExitAnalytics CreateBaselineExitAnalytics()
    {
        return new AegisVmExitAnalytics(
            TimeSpan.FromSeconds(10),
            TotalExits: 0,
            ExitsPerSecond: 0,
            Counters: [],
            HotspotRules:
            [
                "Flag any single exit category above 70 percent of total exits.",
                "Flag sustained exit rate above 50000 exits per second in normal boot.",
                "Flag max exit handler time above 1000 us.",
                "Correlate exit spikes with device events and guest boot stage.",
                "Keep CPUID/MSR/I/O/MMIO/EPT violations separate."
            ]);
    }

    private static IReadOnlyList<string> CreateHostResourceMonitor()
    {
        return
        [
            "VM process CPU percent.",
            "Aegis service/controller CPU percent.",
            "working set and private bytes.",
            "committed guest memory.",
            "thread count and handle count.",
            "disk read/write bytes per second.",
            "network receive/transmit bytes per second.",
            "display present latency and upload bytes.",
            "host free memory and disk space."
        ];
    }

    private static IReadOnlyList<string> CreateGuestResourceReporting()
    {
        return
        [
            "Guest resource reports are optional and depend on guest tools.",
            "Guest CPU, memory, disk, and network counters are advisory.",
            "Host-side backend state remains authoritative for lifecycle and crash detection.",
            "Missing guest reports should degrade diagnostics, not fail the VM session."
        ];
    }

    private static IReadOnlyList<AegisLatencySample> CreateLatencyTargets()
    {
        return
        [
            new AegisLatencySample(AegisLatencyChannel.DiskRead, 2.0, 10.0, 25.0, 50.0, 0),
            new AegisLatencySample(AegisLatencyChannel.DiskWrite, 3.0, 15.0, 35.0, 75.0, 0),
            new AegisLatencySample(AegisLatencyChannel.NetworkRx, 2.0, 10.0, 25.0, 50.0, 0),
            new AegisLatencySample(AegisLatencyChannel.NetworkTx, 2.0, 10.0, 25.0, 50.0, 0),
            new AegisLatencySample(AegisLatencyChannel.DisplayPresent, 16.7, 33.3, 50.0, 75.0, 0),
            new AegisLatencySample(AegisLatencyChannel.VmStart, 5000.0, 15000.0, 30000.0, 60000.0, 0),
            new AegisLatencySample(AegisLatencyChannel.VmStop, 2000.0, 10000.0, 20000.0, 45000.0, 0)
        ];
    }

    private static IReadOnlyList<AegisStressTestDefinition> CreateStressTests()
    {
        return
        [
            new AegisStressTestDefinition(
                "stress.boot-shutdown.100",
                AegisStressTestKind.RepeatedBootShutdown,
                100,
                TimeSpan.FromMinutes(5),
                ["No leaked process handles.", "No crash reports.", "Boot and shutdown complete within thresholds."],
                ["Three consecutive boot failures.", "Host free memory below configured floor.", "Watchdog force-stop action triggered."]),
            new AegisStressTestDefinition(
                "stress.snapshot-restore.50",
                AegisStressTestKind.SnapshotRestoreLoop,
                50,
                TimeSpan.FromMinutes(8),
                ["Snapshot restore completes.", "Disk integrity check passes.", "VM returns to expected state."],
                ["Snapshot integrity failure.", "Disk flush timeout.", "Restore rollback failure."]),
            new AegisStressTestDefinition(
                "stress.io-pressure.30m",
                AegisStressTestKind.DiskIoPressure,
                1,
                TimeSpan.FromMinutes(30),
                ["P95 disk latency remains below target.", "No queue stall watchdog.", "No data integrity failure."],
                ["P99 disk latency above failure threshold.", "Storage queue stalled.", "Guest filesystem reports corruption."]),
            new AegisStressTestDefinition(
                "stress.crash-recovery.25",
                AegisStressTestKind.CrashRecoveryLoop,
                25,
                TimeSpan.FromMinutes(6),
                ["Crash report generated.", "Runtime folder cleaned.", "Next start is not blocked unless policy requires review."],
                ["Crash report missing.", "Orphaned process remains.", "Config backup restore failed."])
        ];
    }

    private static AegisCrashReportFormat CreateCrashReportFormat()
    {
        return new AegisCrashReportFormat(
            "aegisvmcore.crashReport.v0",
            [
                "reportId",
                "vmId",
                "backend",
                "bootAttemptId",
                "lastKnownState",
                "lastVmExitReason",
                "lastDeviceEvent",
                "lastStorageEvent",
                "lastNetworkEvent",
                "lastDisplayEvent",
                "watchdogCondition",
                "recoveryAction",
                "createdUtc"
            ],
            [
                "vm-config.json",
                "runtime-manifest.json",
                "recent-events.jsonl",
                "metrics-summary.json",
                "watchdog-summary.json",
                "crash-screenshot.png if available",
                "guest-dump-reference.txt if user enabled guest dump collection"
            ],
            [
                new AegisCrashRecoveryStep("stop-runtime", "Stop or confirm stopped VM runtime process.", true, TimeSpan.FromSeconds(20)),
                new AegisCrashRecoveryStep("flush-logs", "Flush structured logs and metrics.", true, TimeSpan.FromSeconds(10)),
                new AegisCrashRecoveryStep("collect-artifacts", "Collect crash report attachments with redaction.", true, TimeSpan.FromSeconds(30)),
                new AegisCrashRecoveryStep("cleanup-locks", "Release runtime locks and temp files.", true, TimeSpan.FromSeconds(20)),
                new AegisCrashRecoveryStep("mark-state", "Mark VM as crashed or stopped with recovery note.", true, TimeSpan.FromSeconds(5))
            ],
            [
                "Do not include clipboard payloads.",
                "Do not include raw guest memory by default.",
                "Redact host user profile paths when exporting reports.",
                "Store guest dumps by reference unless explicit debug collection is enabled."
            ]);
    }

    private static IReadOnlyList<AegisLeakDetectionRule> CreateLeakDetectionRules()
    {
        return
        [
            new AegisLeakDetectionRule("leak.working-set", "process working set", 64UL * 1024UL * 1024UL, 256UL * 1024UL * 1024UL, TimeSpan.FromMinutes(30), "Compare start/end working set across long-run windows."),
            new AegisLeakDetectionRule("leak.handles", "process handles", 512, 2048, TimeSpan.FromMinutes(30), "Track handle count growth after boot/shutdown loops."),
            new AegisLeakDetectionRule("leak.runtime-files", "runtime temp files", 16UL * 1024UL * 1024UL, 128UL * 1024UL * 1024UL, TimeSpan.FromHours(1), "Track runtime folder growth after crashes and restores."),
            new AegisLeakDetectionRule("leak.guest-memory-mappings", "guest memory mappings", 1, 1, TimeSpan.FromMinutes(5), "After VM teardown, no guest memory mappings may remain.")
        ];
    }

    private static IReadOnlyList<AegisWatchdogRule> CreateWatchdogRules()
    {
        return
        [
            new AegisWatchdogRule("watchdog.heartbeat", AegisWatchdogCondition.NoHeartbeat, TimeSpan.FromSeconds(30), AegisWatchdogAction.CaptureDiagnostics, "heartbeat-timeout", true),
            new AegisWatchdogRule("watchdog.vcpu-progress", AegisWatchdogCondition.VcpuNoProgress, TimeSpan.FromSeconds(15), AegisWatchdogAction.CaptureDiagnostics, "vcpu-no-progress", true),
            new AegisWatchdogRule("watchdog.storage-queue", AegisWatchdogCondition.StorageQueueStalled, TimeSpan.FromSeconds(10), AegisWatchdogAction.RequestGracefulStop, "storage-queue-stall", true),
            new AegisWatchdogRule("watchdog.network-queue", AegisWatchdogCondition.NetworkQueueStalled, TimeSpan.FromSeconds(20), AegisWatchdogAction.RecordWarning, "network-queue-stall", true),
            new AegisWatchdogRule("watchdog.display-present", AegisWatchdogCondition.DisplayNoPresent, TimeSpan.FromSeconds(45), AegisWatchdogAction.RecordWarning, "display-no-present", true),
            new AegisWatchdogRule("watchdog.process-exit", AegisWatchdogCondition.ProcessExited, TimeSpan.Zero, AegisWatchdogAction.CaptureDiagnostics, "backend-process-exit", true),
            new AegisWatchdogRule("watchdog.memory-growth", AegisWatchdogCondition.MemoryGrowthExceeded, TimeSpan.FromMinutes(10), AegisWatchdogAction.CaptureDiagnostics, "memory-growth", true),
            new AegisWatchdogRule("watchdog.deadlock", AegisWatchdogCondition.DeadlockSuspected, TimeSpan.FromSeconds(60), AegisWatchdogAction.BlockRestartUntilReviewed, "deadlock-suspected", true)
        ];
    }

    private static IReadOnlyList<string> CreateAutomatedReportSections()
    {
        return
        [
            "run summary",
            "environment and backend capabilities",
            "VM lifecycle timeline",
            "VM exit histogram and hotspots",
            "host resource usage",
            "guest resource reports",
            "latency percentiles",
            "watchdog triggers",
            "crash recovery steps",
            "leak detection deltas",
            "stress-test pass/fail matrix",
            "recommended next investigation"
        ];
    }

    private static IReadOnlyList<string> CreateStabilityTestPlan()
    {
        return
        [
            "Run repeated boot/shutdown loops before long idle tests.",
            "Run disk I/O pressure with integrity checks before snapshot loops.",
            "Run network latency sweeps with packet queue diagnostics.",
            "Run display resize loops with present latency metrics.",
            "Run crash recovery loops with intentional backend termination only in lab mode.",
            "Run overnight idle session after shorter loops are clean.",
            "Block promotion when watchdog or leak failures are unexplained."
        ];
    }

    private static IReadOnlyList<string> CreateCodingOrder()
    {
        return
        [
            "Add reliability models and schema.",
            "Add profiler sample model.",
            "Add VM exit analytics aggregation.",
            "Add host resource snapshot collector.",
            "Add guest resource report ingestion from guest tools.",
            "Add latency sample model and percentile summary.",
            "Add watchdog rule evaluator.",
            "Add crash report format writer.",
            "Add leak detection deltas.",
            "Add stress-suite definitions and dry-run runner.",
            "Add automated reliability report generator.",
            "Wire QEMU-backed app metrics after research model is stable.",
            "Wire AegisVMCore driver/provider metrics only after kernel paths are safe."
        ];
    }

    private static IReadOnlyList<string> CreateTestingChecklist()
    {
        return
        [
            "Reliability schema parses.",
            "Sample reliability config parses.",
            "Exit counter totals match window totals.",
            "Host memory growth is calculated.",
            "Latency samples include disk, network, and display channels.",
            "Watchdog evaluator does not trigger for healthy sessions.",
            "Watchdog evaluator triggers for stale sessions in future negative tests.",
            "Crash report format has required fields.",
            "Stress suite includes repeated boot and crash recovery tests.",
            "Automated report includes findings.",
            "Production app remains isolated from AegisVMCore."
        ];
    }

    private static IReadOnlyList<string> CreateKnownLimitations()
    {
        return
        [
            "Phase 16 uses modeled data in the harness; it does not attach to real VM sessions yet.",
            "No ETW provider is registered yet.",
            "No WPR/WPA profile is generated yet.",
            "Guest resource reporting depends on future guest tools integration.",
            "Crash reports are format definitions, not production report bundles yet.",
            "Stress tests are definitions and smoke-model checks, not destructive runtime loops.",
            "No GPU passthrough, stealth behavior, or production backend replacement is included."
        ];
    }

    private static IReadOnlyList<AegisReliabilityFinding> BuildFindings(
        AegisVmExitAnalytics exitWindow,
        IReadOnlyList<AegisHostResourceSnapshot> hostSnapshots,
        IReadOnlyList<AegisGuestResourceReport> guestReports,
        IReadOnlyList<AegisLatencySample> latencies)
    {
        var findings = new List<AegisReliabilityFinding>();
        findings.Add(new AegisReliabilityFinding(
            "exit-rate",
            exitWindow.ExitsPerSecond < 50000 ? AegisReliabilityStatus.Pass : AegisReliabilityStatus.Warning,
            $"Exit rate {exitWindow.ExitsPerSecond:N0}/s."));

        var memoryGrowth = ResourceLeakAnalyzer.CalculateGrowthBytes(hostSnapshots.Select(snapshot => snapshot.WorkingSetBytes));
        findings.Add(new AegisReliabilityFinding(
            "working-set-growth",
            memoryGrowth < 64UL * 1024UL * 1024UL ? AegisReliabilityStatus.Pass : AegisReliabilityStatus.Warning,
            $"Working set grew {memoryGrowth} bytes."));

        findings.Add(new AegisReliabilityFinding(
            "guest-reports",
            guestReports.All(report => report.GuestToolsAvailable) ? AegisReliabilityStatus.Pass : AegisReliabilityStatus.Warning,
            $"Guest reports available: {guestReports.Count(report => report.GuestToolsAvailable)}/{guestReports.Count}."));

        findings.Add(new AegisReliabilityFinding(
            "latency-p95",
            latencies.All(sample => sample.P95Ms <= 33.3 || sample.Channel is AegisLatencyChannel.DiskWrite or AegisLatencyChannel.VmStart or AegisLatencyChannel.VmStop)
                ? AegisReliabilityStatus.Pass
                : AegisReliabilityStatus.Warning,
            "Core latency channels are within smoke thresholds."));

        return findings;
    }

    private static AegisReliabilityEvent CreateEvent(string eventName, string severity, IReadOnlyDictionary<string, object?> fields)
    {
        return new AegisReliabilityEvent(DateTimeOffset.UtcNow, "reliability", eventName, severity, fields);
    }

    private static void Require(JsonElement root, string propertyName, List<string> errors)
    {
        if (!root.TryGetProperty(propertyName, out _))
        {
            errors.Add($"Missing required property: {propertyName}.");
        }
    }
}

public static class ResourceLeakAnalyzer
{
    public static ulong CalculateGrowthBytes(IEnumerable<ulong> samples)
    {
        var values = samples.ToArray();
        if (values.Length < 2)
        {
            return 0;
        }

        return values[^1] > values[0] ? values[^1] - values[0] : 0;
    }
}

public static class WatchdogEvaluator
{
    public static IReadOnlyList<AegisWatchdogRule> Evaluate(
        IEnumerable<AegisWatchdogRule> rules,
        IReadOnlyDictionary<AegisWatchdogCondition, TimeSpan> observedDurations)
    {
        return rules
            .Where(rule => rule.Enabled)
            .Where(rule => observedDurations.TryGetValue(rule.Condition, out var observed) && observed > rule.Timeout)
            .ToArray();
    }
}
