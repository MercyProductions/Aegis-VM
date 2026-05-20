using System.Text.Json;
using AegisVM.Backends;

namespace AegisVM.Host;

public sealed class BackendMigrationService
{
    private static readonly string[] RequiredMigrationProperties =
    [
        "schemaVersion",
        "defaultMode",
        "routes",
        "replacementOrder",
        "comparisonSuite",
        "regressionRules",
        "fallbackPolicy"
    ];

    private readonly AegisPaths _paths;

    public BackendMigrationService(AegisPaths paths)
    {
        _paths = paths;
    }

    public BackendMigrationPlan CreateDefaultPlan()
    {
        return new BackendMigrationPlan(
            Name: "AegisVM Backend Independence Migration",
            SchemaVersion: "1.0",
            DefaultMode: BackendOperatingMode.Hybrid,
            Routes:
            [
                Route(BackendSubsystem.Lifecycle, BackendSubsystemProvider.Qemu, BackendSubsystemProvider.Qemu, SubsystemReplacementStage.ShadowMode, ["Native lifecycle mirrors state and never owns process kill yet."]),
                Route(BackendSubsystem.CpuVirtualization, BackendSubsystemProvider.Qemu, BackendSubsystemProvider.Qemu, SubsystemReplacementStage.ContractOnly, ["AegisVMCore CPU execution remains isolated from production launch."]),
                Route(BackendSubsystem.GuestMemory, BackendSubsystemProvider.AegisNativeHost, BackendSubsystemProvider.Qemu, SubsystemReplacementStage.ShadowMode, ["Native memory map can be validated against QEMU launch plan."]),
                Route(BackendSubsystem.DeviceModel, BackendSubsystemProvider.AegisNativeHost, BackendSubsystemProvider.Qemu, SubsystemReplacementStage.ContractOnly, ["Device registry is modeled before it handles guest-visible IO."]),
                Route(BackendSubsystem.Storage, BackendSubsystemProvider.AegisNativeHost, BackendSubsystemProvider.Qemu, SubsystemReplacementStage.ShadowMode, ["Native disk metadata and validation can run before native block IO."]),
                Route(BackendSubsystem.Networking, BackendSubsystemProvider.AegisNativeHost, BackendSubsystemProvider.Qemu, SubsystemReplacementStage.ContractOnly, ["Native packet policy is observed before it transmits packets."]),
                Route(BackendSubsystem.Display, BackendSubsystemProvider.Qemu, BackendSubsystemProvider.Qemu, SubsystemReplacementStage.ContractOnly, ["Display stays QEMU-owned until framebuffer console is stable."]),
                Route(BackendSubsystem.Snapshots, BackendSubsystemProvider.AegisNativeHost, BackendSubsystemProvider.Qemu, SubsystemReplacementStage.ShadowMode, ["Native snapshot metadata must match backend state before restore."]),
                Route(BackendSubsystem.Telemetry, BackendSubsystemProvider.AegisNativeHost, BackendSubsystemProvider.Qemu, SubsystemReplacementStage.HybridActive, ["Telemetry observes both QEMU and native experiments."])
            ],
            ReplacementOrder:
            [
                Replacement(BackendSubsystem.Telemetry, 1, "Build backend-neutral telemetry and regression evidence before swapping behavior.", SubsystemReplacementStage.HybridActive, ["Unified event schema", "Comparison reports", "Regression gates"]),
                Replacement(BackendSubsystem.Lifecycle, 2, "Own VM state transitions while QEMU still owns execution.", SubsystemReplacementStage.ShadowMode, ["Native state machine", "Duplicate launch guard", "Recovery transitions"]),
                Replacement(BackendSubsystem.GuestMemory, 3, "Validate native guest memory maps beside QEMU launch plans.", SubsystemReplacementStage.ShadowMode, ["Memory region planner", "Alignment checks", "Guard page policy"]),
                Replacement(BackendSubsystem.Storage, 4, "Move disk metadata, validation, and snapshot manifests native before native block IO.", SubsystemReplacementStage.ShadowMode, ["Disk catalog", "Integrity checks", "Rollback metadata"]),
                Replacement(BackendSubsystem.Networking, 5, "Move network policy and diagnostics native before packet forwarding.", SubsystemReplacementStage.ContractOnly, ["Network policy engine", "Port rules", "Packet log schema"]),
                Replacement(BackendSubsystem.DeviceModel, 6, "Introduce a native device registry and IO dispatch contracts.", SubsystemReplacementStage.ContractOnly, ["Device registry", "PIO/MMIO routing", "IRQ contracts"]),
                Replacement(BackendSubsystem.Display, 7, "Add native framebuffer console after lifecycle, memory, and device routing are stable.", SubsystemReplacementStage.ContractOnly, ["Framebuffer contract", "Input routing", "Fallback console"]),
                Replacement(BackendSubsystem.CpuVirtualization, 8, "Keep CPU virtualization last until AegisVMCore safely runs tiny guests and Linux boot tests.", SubsystemReplacementStage.ContractOnly, ["vCPU run loop", "Exit dispatcher", "Crash-safe unload"])
            ],
            LifecycleController: new NativeVmLifecycleControllerPlan(
                Responsibilities: ["Profile validation", "state transition authority", "start lock", "crash classification", "fallback restart policy"],
                StateTransitions: ["Stopped -> Starting", "Starting -> Running", "Running -> Paused", "Running -> Crashed", "Crashed -> FallbackRecovery", "FallbackRecovery -> Stopped"],
                SafetyRules: ["Prevent duplicate launches.", "Never promote native execution while fallback is unavailable.", "Persist state changes before invoking backend operations."]),
            DeviceManager: new NativeDeviceManagerPlan(
                DeviceRegistry: ["serial", "timer", "interrupt-controller", "pci-root", "block", "nic", "framebuffer"],
                DispatchRules: ["All PIO/MMIO handlers are registered by address range.", "Unclaimed IO traps fail closed in native mode.", "QEMU compatibility IDs are tracked per device."],
                QemuCompatibilityTargets: ["e1000", "virtio-blk", "virtio-net", "ramfb", "ich9/pc-q35 shape later"]),
            MemoryManager: new NativeMemoryManagerPlan(
                MemoryRegions: ["low-memory", "firmware", "ram", "mmio-window", "pci-mmio", "framebuffer"],
                MappingRules: ["page-aligned regions only", "no overlapping guest physical ranges", "read-only firmware regions", "explicit dirty tracking flag"],
                GuardRails: ["reject maps beyond configured guest memory", "log every region promotion", "fallback to QEMU memory ownership on validation failure"]),
            StoragePipeline: new NativeStoragePipelinePlan(
                Layers: ["disk catalog", "image metadata", "block queue", "cache policy", "snapshot manifest", "integrity checker"],
                ConsistencyRules: ["flush before snapshot", "restore requires stopped VM", "write barrier events are logged", "metadata update is atomic"],
                FallbackRules: ["Use QEMU disk IO until native block device passes boot tests.", "Never mix native writes with QEMU writes for the same running disk."]),
            NetworkingPipeline: new NativeNetworkingPipelinePlan(
                Modes: ["nat-policy", "host-only-policy", "isolated-lab-policy"],
                PacketFlow: ["guest-nic -> native queue -> policy -> backend bridge -> host adapter"],
                Diagnostics: ["link state", "dhcp lease trace", "dns trace", "port forward trace", "packet drop reason"]),
            ComparisonSuite: new BackendComparisonSuite(
                Id: "backend-parity-v1",
                TestProfiles: ["tiny-linux-serial", "linux-iso-nat", "windows-installer-preview", "snapshot-restore-smoke"],
                Metrics:
                [
                    new BackendComparisonMetric("boot-time-delta", BackendSubsystem.Lifecycle, "native_or_hybrid_vs_qemu_boot_time_delta", 15, 30, "percent"),
                    new BackendComparisonMetric("disk-read-latency", BackendSubsystem.Storage, "p95_read_latency_delta", 20, 40, "percent"),
                    new BackendComparisonMetric("network-startup", BackendSubsystem.Networking, "dhcp_ready_delta", 20, 50, "percent"),
                    new BackendComparisonMetric("crash-rate", BackendSubsystem.Telemetry, "crashes_per_100_runs", 1, 3, "count"),
                    new BackendComparisonMetric("config-parity", BackendSubsystem.DeviceModel, "launch_config_diff_count", 1, 3, "count")
                ],
                ReportSections: ["capability matrix", "launch parity", "performance delta", "failure comparison", "fallback events"]),
            RegressionRules:
            [
                new RegressionDetectionRule("no-fallback-route", BackendSubsystem.CpuVirtualization, RegressionRuleSeverity.Blocker, "Native or hybrid route has no QEMU fallback.", "Block mode promotion."),
                new RegressionDetectionRule("boot-delta-high", BackendSubsystem.Lifecycle, RegressionRuleSeverity.Warning, "Boot time exceeds QEMU baseline by more than 15 percent.", "Require investigation before rollout."),
                new RegressionDetectionRule("disk-integrity-fail", BackendSubsystem.Storage, RegressionRuleSeverity.Blocker, "Disk integrity check fails after native write path.", "Disable native storage route."),
                new RegressionDetectionRule("packet-loss", BackendSubsystem.Networking, RegressionRuleSeverity.Warning, "Packet drop rate exceeds threshold.", "Fall back to QEMU user-mode NAT."),
                new RegressionDetectionRule("crash-loop", BackendSubsystem.Telemetry, RegressionRuleSeverity.Blocker, "Three crashes occur in a compatibility run.", "Switch VM to fallback recovery mode.")
            ],
            CompatibilityChecklist:
            [
                new BackendCompatibilityChecklistItem("qemu-baseline", BackendSubsystem.Lifecycle, BackendCompatibilityStatus.Pass, "QEMU-only mode remains available.", "QEMU route remains primary/fallback in all critical routes."),
                new BackendCompatibilityChecklistItem("hybrid-fallbacks", BackendSubsystem.Telemetry, BackendCompatibilityStatus.Pass, "Hybrid routes must include fallback providers.", "Default routes require fallback."),
                new BackendCompatibilityChecklistItem("native-cpu", BackendSubsystem.CpuVirtualization, BackendCompatibilityStatus.Warning, "Native CPU execution is not production ready.", "AegisVMCore remains research-gated."),
                new BackendCompatibilityChecklistItem("native-storage", BackendSubsystem.Storage, BackendCompatibilityStatus.Warning, "Native storage cannot write active VM disks yet.", "Shadow mode only."),
                new BackendCompatibilityChecklistItem("native-network", BackendSubsystem.Networking, BackendCompatibilityStatus.Warning, "Native packet forwarding is not active yet.", "Policy-only mode.")
            ],
            CodingOrder:
            [
                "Add backend migration plan and schema.",
                "Add backend comparison report model.",
                "Add lifecycle shadow controller.",
                "Add memory map parity validator.",
                "Add storage metadata parity validator.",
                "Add network policy parity validator.",
                "Add device registry contract tests.",
                "Add fallback recovery mode UX.",
                "Enable one subsystem at a time behind feature flags.",
                "Promote native CPU execution only after AegisVMCore Linux boot reliability passes."
            ],
            KnownBlockers:
            [
                "AegisVMCore does not boot production guests yet.",
                "Native device model is contract-level only.",
                "Native block IO must not write disks used by QEMU until exclusivity is enforced.",
                "Native networking requires packet bridge implementation and policy tests.",
                "Hybrid mode needs clear UX so users understand experimental ownership."
            ]);
    }

    public BackendMigrationReadinessReport EvaluateMode(BackendOperatingMode mode, BackendHealth? qemuHealth = null)
    {
        var plan = CreateDefaultPlan();
        var checks = new List<BackendMigrationReadinessCheck>
        {
            CheckMigrationDirectory(),
            CheckFallbackRoutes(plan),
            CheckModeSafety(mode, plan),
            CheckQemuHealth(mode, qemuHealth),
            CheckNativeCriticalPath(mode, plan)
        };

        return new BackendMigrationReadinessReport(DateTimeOffset.UtcNow, mode, checks);
    }

    public BackendMigrationValidation ValidateConfigFile(string path)
    {
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
        {
            return new BackendMigrationValidation(path, false, ["Migration config file was not found."]);
        }

        try
        {
            using var stream = File.OpenRead(path);
            using var doc = JsonDocument.Parse(stream);
            if (doc.RootElement.ValueKind != JsonValueKind.Object)
            {
                errors.Add("Migration config root must be a JSON object.");
            }

            foreach (var property in RequiredMigrationProperties)
            {
                if (!doc.RootElement.TryGetProperty(property, out _))
                {
                    errors.Add($"Missing required property: {property}");
                }
            }

            if (doc.RootElement.TryGetProperty("routes", out var routes))
            {
                if (routes.ValueKind != JsonValueKind.Array || routes.GetArrayLength() == 0)
                {
                    errors.Add("routes must contain at least one subsystem route.");
                }
                else
                {
                    foreach (var route in routes.EnumerateArray())
                    {
                        ValidateRoute(route, errors);
                    }
                }
            }
        }
        catch (JsonException ex)
        {
            errors.Add($"Invalid JSON: {ex.Message}");
        }
        catch (IOException ex)
        {
            errors.Add($"Unable to read migration config: {ex.Message}");
        }

        return new BackendMigrationValidation(path, errors.Count == 0, errors);
    }

    private static HybridBackendRoute Route(
        BackendSubsystem subsystem,
        BackendSubsystemProvider primary,
        BackendSubsystemProvider fallback,
        SubsystemReplacementStage stage,
        IReadOnlyList<string> safetyGates)
    {
        return new HybridBackendRoute(subsystem, primary, fallback, stage, fallback != BackendSubsystemProvider.Disabled, safetyGates);
    }

    private static SubsystemReplacementPlan Replacement(
        BackendSubsystem subsystem,
        int order,
        string goal,
        SubsystemReplacementStage stage,
        IReadOnlyList<string> deliverables)
    {
        return new SubsystemReplacementPlan(
            subsystem,
            order,
            goal,
            stage,
            deliverables,
            ["QEMU parity check", "fallback route available", "regression report clean"],
            ["crash loop", "data integrity warning", "boot regression", "manual user rollback"]);
    }

    private BackendMigrationReadinessCheck CheckMigrationDirectory()
    {
        try
        {
            Directory.CreateDirectory(_paths.BackendMigrationDirectory);
            return new BackendMigrationReadinessCheck("Migration workspace", BackendCompatibilityStatus.Pass, _paths.BackendMigrationDirectory);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return new BackendMigrationReadinessCheck("Migration workspace", BackendCompatibilityStatus.Fail, ex.Message);
        }
    }

    private static BackendMigrationReadinessCheck CheckFallbackRoutes(BackendMigrationPlan plan)
    {
        var missing = plan.Routes
            .Where(route => route.FallbackRequired && route.FallbackProvider == BackendSubsystemProvider.Disabled)
            .Select(route => route.Subsystem.ToString())
            .ToList();

        return missing.Count == 0
            ? new BackendMigrationReadinessCheck("Fallback routes", BackendCompatibilityStatus.Pass, "Every fallback-required route has a provider.")
            : new BackendMigrationReadinessCheck("Fallback routes", BackendCompatibilityStatus.Fail, $"Missing fallback for: {string.Join(", ", missing)}");
    }

    private static BackendMigrationReadinessCheck CheckModeSafety(BackendOperatingMode mode, BackendMigrationPlan plan)
    {
        return mode switch
        {
            BackendOperatingMode.QemuOnly => new BackendMigrationReadinessCheck("Mode safety", BackendCompatibilityStatus.Pass, "QEMU-only mode keeps all experimental native routes inactive."),
            BackendOperatingMode.Hybrid => new BackendMigrationReadinessCheck("Mode safety", BackendCompatibilityStatus.Pass, "Hybrid mode is allowed because routes preserve QEMU fallback."),
            BackendOperatingMode.FallbackRecovery => new BackendMigrationReadinessCheck("Mode safety", BackendCompatibilityStatus.Pass, "Fallback recovery is always allowed when QEMU fallback routes exist."),
            BackendOperatingMode.NativeExperimental => plan.Routes.Any(route => route.Stage < SubsystemReplacementStage.NativeCanary)
                ? new BackendMigrationReadinessCheck("Mode safety", BackendCompatibilityStatus.Fail, "Native experimental mode is blocked until all critical routes reach NativeCanary or better.")
                : new BackendMigrationReadinessCheck("Mode safety", BackendCompatibilityStatus.Warning, "Native experimental mode is gated and must remain opt-in."),
            _ => new BackendMigrationReadinessCheck("Mode safety", BackendCompatibilityStatus.Unknown, "Unknown mode.")
        };
    }

    private static BackendMigrationReadinessCheck CheckQemuHealth(BackendOperatingMode mode, BackendHealth? qemuHealth)
    {
        if (mode == BackendOperatingMode.NativeExperimental && qemuHealth is null)
        {
            return new BackendMigrationReadinessCheck("QEMU fallback health", BackendCompatibilityStatus.Warning, "QEMU health was not supplied; native experimental mode still needs a recovery path.");
        }

        if (qemuHealth is null)
        {
            return new BackendMigrationReadinessCheck("QEMU fallback health", BackendCompatibilityStatus.Warning, "QEMU health was not supplied.");
        }

        return qemuHealth.State switch
        {
            BackendHealthState.Ready => new BackendMigrationReadinessCheck("QEMU fallback health", BackendCompatibilityStatus.Pass, qemuHealth.StatusMessage),
            BackendHealthState.Warning => new BackendMigrationReadinessCheck("QEMU fallback health", BackendCompatibilityStatus.Warning, qemuHealth.StatusMessage),
            BackendHealthState.MissingDependency or BackendHealthState.Error => new BackendMigrationReadinessCheck("QEMU fallback health", BackendCompatibilityStatus.Fail, qemuHealth.StatusMessage),
            _ => new BackendMigrationReadinessCheck("QEMU fallback health", BackendCompatibilityStatus.Unknown, qemuHealth.StatusMessage)
        };
    }

    private static BackendMigrationReadinessCheck CheckNativeCriticalPath(BackendOperatingMode mode, BackendMigrationPlan plan)
    {
        if (mode is BackendOperatingMode.QemuOnly or BackendOperatingMode.FallbackRecovery)
        {
            return new BackendMigrationReadinessCheck("Native critical path", BackendCompatibilityStatus.Pass, "Native routes are not required for this mode.");
        }

        var blockers = plan.CompatibilityChecklist
            .Where(item => item.Status == BackendCompatibilityStatus.Fail)
            .Select(item => item.Id)
            .ToList();

        if (blockers.Count > 0)
        {
            return new BackendMigrationReadinessCheck("Native critical path", BackendCompatibilityStatus.Fail, $"Blocking checklist items: {string.Join(", ", blockers)}");
        }

        var warnings = plan.CompatibilityChecklist
            .Where(item => item.Status == BackendCompatibilityStatus.Warning)
            .Select(item => item.Id)
            .ToList();

        return warnings.Count == 0
            ? new BackendMigrationReadinessCheck("Native critical path", BackendCompatibilityStatus.Pass, "No native critical path warnings.")
            : new BackendMigrationReadinessCheck("Native critical path", BackendCompatibilityStatus.Warning, $"Native work is still gated: {string.Join(", ", warnings)}");
    }

    private static void ValidateRoute(JsonElement route, List<string> errors)
    {
        foreach (var property in new[] { "subsystem", "primaryProvider", "fallbackProvider", "stage", "fallbackRequired" })
        {
            if (!route.TryGetProperty(property, out _))
            {
                errors.Add($"Route is missing required property: {property}");
            }
        }

        if (route.TryGetProperty("fallbackRequired", out var fallbackRequired) &&
            fallbackRequired.ValueKind == JsonValueKind.True &&
            route.TryGetProperty("fallbackProvider", out var fallbackProvider) &&
            string.Equals(fallbackProvider.GetString(), "disabled", StringComparison.OrdinalIgnoreCase))
        {
            errors.Add("Route requires fallback but fallbackProvider is disabled.");
        }
    }
}
