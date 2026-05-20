using System.Text.Json;

namespace AegisVM.Host;

public sealed class PlatformConsolidationService
{
    private static readonly string[] RequiredPolicyProperties =
    [
        "schemaVersion",
        "architectureAudit",
        "threatModel",
        "driverSafetyChecklist",
        "isolationModel",
        "pluginPermissionRules",
        "backendFallbackPolicy",
        "configMigrationPolicy",
        "crashFailureResponsePolicy",
        "releaseQualityGates",
        "testingMatrix",
        "maintenancePlan",
        "roadmap",
        "knownRemainingRisks"
    ];

    private readonly AegisPaths _paths;

    public PlatformConsolidationService(AegisPaths paths)
    {
        _paths = paths;
    }

    public PlatformConsolidationPlan CreateDefaultPlan()
    {
        return new PlatformConsolidationPlan(
            Name: "AegisVM Platform Consolidation",
            SchemaVersion: "1.0",
            ArchitectureAudit:
            [
                new ArchitectureAuditFinding(PlatformAuditArea.Architecture, PlatformReadinessStatus.Pass, "Core solution is separated into Core, Backends, Host, and Desktop layers.", "Keep UI dependent on host/controller APIs, not backend implementation details."),
                new ArchitectureAuditFinding(PlatformAuditArea.BackendAbstraction, PlatformReadinessStatus.Pass, "Backend adapter contract supports QEMU now and native migration later.", "Route new functionality through backend-neutral contracts."),
                new ArchitectureAuditFinding(PlatformAuditArea.AegisVMCore, PlatformReadinessStatus.Warning, "AegisVMCore is isolated research and not production-ready.", "Keep native execution behind migration gates and feature flags."),
                new ArchitectureAuditFinding(PlatformAuditArea.Storage, PlatformReadinessStatus.Warning, "Native storage has metadata and design coverage but no production write path.", "Do not mix QEMU and native writes for an active disk."),
                new ArchitectureAuditFinding(PlatformAuditArea.Plugins, PlatformReadinessStatus.Warning, "Plugin API is planned but not stabilized.", "Require manifest, permission review, and signed-plugin policy before third-party loading.")
            ],
            ThreatModel:
            [
                new ThreatModelItem("guest-escape", ThreatCategory.GuestEscape, ThreatSeverity.Critical, SecurityBoundary.GuestVm, "Guest attempts to escape through device emulation, display/input, shared folders, guest tools, or native hypervisor bugs.", ["Keep native device model gated.", "Disable passthrough by default.", "Constrain guest tools capabilities.", "Require crash-safe driver unload."], ["Device fuzz tests", "guest tools protocol tests", "driver unload tests"]),
                new ThreatModelItem("disk-corruption", ThreatCategory.DataLoss, ThreatSeverity.High, SecurityBoundary.VirtualDisk, "Snapshot restore or hybrid storage writes corrupt a VM disk.", ["Require stopped VM for destructive restore.", "Use atomic metadata writes.", "Block mixed native/QEMU active writes."], ["storage integrity test", "snapshot rollback test", "support bundle evidence"]),
                new ThreatModelItem("plugin-abuse", ThreatCategory.PluginAbuse, ThreatSeverity.High, SecurityBoundary.Plugin, "Plugin starts VMs, reads logs, modifies disks, or exports data without clear consent.", ["Default deny permissions.", "Require signed plugins for sensitive permissions.", "Show per-plugin consent."], ["plugin manifest validation", "permission audit log"]),
                new ThreatModelItem("support-leak", ThreatCategory.PrivacyLeak, ThreatSeverity.Medium, SecurityBoundary.SupportBundle, "Support bundle includes disks, ISOs, license tokens, or private paths.", ["Exclude sensitive files by default.", "Preview bundle manifest.", "No automatic upload."], ["support export test", "redaction test"]),
                new ThreatModelItem("update-tamper", ThreatCategory.SupplyChain, ThreatSeverity.High, SecurityBoundary.UpdateChannel, "Release artifact or update manifest is modified.", ["Sign packages.", "Verify checksums.", "Block unsigned stable releases."], ["signature checklist", "release manifest validation"])
            ],
            DriverSafetyChecklist:
            [
                new DriverSafetyChecklistItem("signed-only", PlatformReadinessStatus.Warning, "Production drivers must be signed and installed explicitly.", "Research driver is isolated from production installer.", "Blocks stable native-driver release."),
                new DriverSafetyChecklistItem("crash-safe-unload", PlatformReadinessStatus.Warning, "Driver unload must leave virtualization state clean on all processors.", "Phase 6 unload rules exist; long-run proof still pending.", "Blocks native hypervisor promotion."),
                new DriverSafetyChecklistItem("no-silent-driver", PlatformReadinessStatus.Pass, "Installer must not silently install kernel components.", "Release plan excludes AegisVMCore from production installer.", "Required for all releases."),
                new DriverSafetyChecklistItem("ioctl-authz", PlatformReadinessStatus.Warning, "Driver IOCTLs must authenticate caller intent and reject unsafe operations by default.", "IOCTL notes exist; enforcement is not production proven.", "Blocks native driver integration.")
            ],
            IsolationModel:
            [
                new IsolationRule("host-backend-boundary", SecurityBoundary.BackendProcess, "Backend processes are launched with explicit arguments, per-VM runtime folders, and captured logs.", ["safe command validation", "per-VM runtime directory", "launch preview"], ["QEMU launch plan"]),
                new IsolationRule("guest-data-boundary", SecurityBoundary.VirtualDisk, "VM disks and ISOs are never included in support bundles by default.", ["export exclusions", "bundle manifest"], ["support bundle policy"]),
                new IsolationRule("plugin-boundary", SecurityBoundary.Plugin, "Plugins are default-deny and must declare permissions before access.", ["manifest schema", "permission evaluation", "audit log"], ["plugin permission policy"]),
                new IsolationRule("driver-boundary", SecurityBoundary.Driver, "Native drivers remain research-gated until signed, reviewable, and reversible.", ["release gate", "explicit install", "safe unload checklist"], ["driver safety checklist"])
            ],
            PluginPermissionRules:
            [
                new PluginPermissionRule(PluginPermissionKind.ReadVmMetadata, true, false, false, "Read VM names, IDs, guest OS labels, and state.", ["user disables plugin"]),
                new PluginPermissionRule(PluginPermissionKind.ModifyVmProfiles, false, true, true, "Edit VM configuration files.", ["VM is running", "plugin unsigned"]),
                new PluginPermissionRule(PluginPermissionKind.StartStopVm, false, true, true, "Control VM lifecycle.", ["active migration/recovery", "plugin unsigned"]),
                new PluginPermissionRule(PluginPermissionKind.ReadLogs, false, true, false, "Read platform and backend logs.", ["private mode enabled"]),
                new PluginPermissionRule(PluginPermissionKind.ExportSupportBundle, false, true, true, "Create local support bundles.", ["bundle preview not shown"]),
                new PluginPermissionRule(PluginPermissionKind.DiskManagement, false, true, true, "Create, resize, compact, clone, attach, or detach disks.", ["VM running", "plugin unsigned"]),
                new PluginPermissionRule(PluginPermissionKind.ExperimentalBackend, false, true, true, "Enable experimental backend routes.", ["native route not passing readiness gates"]),
                new PluginPermissionRule(PluginPermissionKind.NativeDriverAccess, false, true, true, "Request native driver operations.", ["driver not signed", "stable channel"])
            ],
            BackendFallbackPolicy:
            [
                new BackendFallbackPolicyRule("qemu-baseline-required", BackendOperatingMode.Hybrid, true, ["native route warning", "regression threshold exceeded", "user selects fallback"], ["disable native route", "preserve VM state", "restart through QEMU when safe"]),
                new BackendFallbackPolicyRule("native-blocked-until-canary", BackendOperatingMode.NativeExperimental, true, ["critical route below NativeCanary", "driver safety warning"], ["block native start", "show readiness report"]),
                new BackendFallbackPolicyRule("recovery-preserves-data", BackendOperatingMode.FallbackRecovery, true, ["crash loop", "disk integrity warning"], ["stop VM", "preserve disks", "export diagnostics", "return to QEMU-only"])
            ],
            ConfigMigrationPolicy:
            [
                new ConfigMigrationPolicyRule("versioned-json", true, true, true, ["schema version must be present", "migration has dry-run output", "backup created before write"]),
                new ConfigMigrationPolicyRule("profile-migration", true, true, true, ["profile loads before and after migration", "launch preview remains explainable"]),
                new ConfigMigrationPolicyRule("rollback-migration", true, false, true, ["backup restore path exists", "failed migration leaves prior config intact"])
            ],
            CrashFailureResponsePolicy:
            [
                new FailureResponsePolicy("qemu-crash", "Backend process crash", ["mark VM crashed", "capture log tail", "prevent duplicate relaunch"], ["backend log", "launch plan", "profile"], ["Show recovery actions", "allow fallback retry"]),
                new FailureResponsePolicy("native-crash", "Native subsystem crash", ["disable native route", "switch to fallback recovery", "capture readiness report"], ["route table", "regression report", "driver telemetry if available"], ["Show native route disabled state"]),
                new FailureResponsePolicy("storage-integrity", "Disk integrity warning", ["stop destructive operation", "preserve disk", "block restore"], ["disk metadata", "snapshot manifest", "integrity result"], ["Tell user data was preserved"]),
                new FailureResponsePolicy("migration-fail", "Config migration failed", ["restore backup", "record migration error", "keep app usable"], ["source config", "backup path", "migration id"], ["Show rollback result"])
            ],
            ReleaseQualityGates:
            [
                new ReleaseQualityGateItem("builds-pass", PlatformReadinessStatus.Pass, "Main and research solutions build.", ["dotnet build AegisVM.slnx -m:1", "dotnet build research solution -m:1"], true),
                new ReleaseQualityGateItem("schema-checks-pass", PlatformReadinessStatus.Pass, "Release, product, backend, and consolidation schemas validate.", ["Check scripts pass"], true),
                new ReleaseQualityGateItem("support-export-safe", PlatformReadinessStatus.Pass, "Support bundles exclude VM disks and ISOs by default.", ["export policy", "privacy docs"], true),
                new ReleaseQualityGateItem("driver-gated", PlatformReadinessStatus.Warning, "Native drivers are not production integrated.", ["driver safety checklist"], false),
                new ReleaseQualityGateItem("plugin-api-stable", PlatformReadinessStatus.Warning, "Third-party plugin API is not stable yet.", ["permission model exists"], false),
                new ReleaseQualityGateItem("signed-release", PlatformReadinessStatus.Warning, "Production signing is not configured yet.", ["Phase 17 signing checklist"], true)
            ],
            TestingMatrix:
            [
                new TestingMatrixEntry("unit-config", "Core", "Config serialization and schema migrations.", ["QEMU-only", "Hybrid"], ["unit tests", "schema checks"]),
                new TestingMatrixEntry("backend-qemu", "Backend", "QEMU launch plan, disk creation, NAT boot smoke.", ["QEMU-only"], ["launch preview", "backend logs"]),
                new TestingMatrixEntry("backend-hybrid", "Backend", "Hybrid route readiness and fallback.", ["Hybrid", "FallbackRecovery"], ["backend migration report"]),
                new TestingMatrixEntry("support-bundle", "Support", "Bundle export excludes sensitive files.", ["QEMU-only", "Hybrid"], ["bundle manifest"]),
                new TestingMatrixEntry("plugin-permissions", "Plugins", "Default-deny sensitive permissions.", ["QEMU-only"], ["permission audit"]),
                new TestingMatrixEntry("driver-research", "AegisVMCore", "Driver load/unload and crash-safe cleanup.", ["NativeExperimental"], ["driver harness logs"])
            ],
            MaintenancePlan:
            [
                new MaintenancePolicyItem("weekly-triage", "Weekly", "platform owner", ["Review crash reports.", "Review backend migration warnings.", "Update known issues."]),
                new MaintenancePolicyItem("monthly-security", "Monthly", "security owner", ["Review threat model.", "Audit plugin permissions.", "Review dependency versions."]),
                new MaintenancePolicyItem("release-candidate", "Every release", "release owner", ["Run all check scripts.", "Build portable artifact.", "Verify support bundle policy.", "Update release notes."]),
                new MaintenancePolicyItem("driver-review", "Before native-driver release", "driver owner", ["Run driver safety checklist.", "Verify signing path.", "Run unload stress tests."])
            ],
            Roadmap:
            [
                new RoadmapItem(RoadmapHorizon.ThreeMonths, "Stabilize product shell", ["First-run setup UI", "Help center UI", "support bundle preview", "backend dependency setup"], ["Daily-use QEMU workflow is reliable."]),
                new RoadmapItem(RoadmapHorizon.SixMonths, "Hybrid backend maturity", ["lifecycle shadow controller", "memory parity validator", "storage metadata parity", "fallback recovery UI"], ["At least two native shadow subsystems pass comparison suite."]),
                new RoadmapItem(RoadmapHorizon.TwelveMonths, "Native subsystem promotion", ["native device registry", "native networking policy", "AegisVMCore Linux boot reliability", "signed driver path"], ["Native experimental mode runs isolated test profiles with recovery path."]),
                new RoadmapItem(RoadmapHorizon.Future, "Commercial-grade native virtualization", ["Windows guest path", "GPU research", "plugin ecosystem", "enterprise policy"], ["Stable release gates pass without critical blockers."])
            ],
            KnownRemainingRisks:
            [
                "AegisVMCore is not production-ready and must remain isolated.",
                "Production code signing and update infrastructure are not configured.",
                "Plugin API needs implementation and permission enforcement.",
                "Native storage writes require stronger integrity and exclusivity proof.",
                "Security review must be repeated before enabling guest tools, passthrough, or native driver paths."
            ]);
    }

    public PlatformConsolidationReadinessReport EvaluateReadiness()
    {
        var plan = CreateDefaultPlan();
        var blockingGates = plan.ReleaseQualityGates
            .Where(gate => gate.BlocksStableRelease && gate.Status != PlatformReadinessStatus.Pass)
            .ToList();
        var criticalThreats = plan.ThreatModel
            .Where(threat => threat.Severity == ThreatSeverity.Critical)
            .ToList();
        var recommendations = new List<string>
        {
            "Keep QEMU-only mode as the stable release path.",
            "Treat native driver and CPU execution as research until safety gates pass.",
            "Implement plugin permission enforcement before third-party plugins.",
            "Require signed packages before stable release."
        };

        return new PlatformConsolidationReadinessReport(
            DateTimeOffset.UtcNow,
            plan.ArchitectureAudit,
            blockingGates,
            criticalThreats,
            recommendations);
    }

    public PlatformConsolidationValidation ValidatePolicyFile(string path)
    {
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
        {
            return new PlatformConsolidationValidation(path, false, ["Consolidation policy file was not found."]);
        }

        try
        {
            using var stream = File.OpenRead(path);
            using var doc = JsonDocument.Parse(stream);
            if (doc.RootElement.ValueKind != JsonValueKind.Object)
            {
                errors.Add("Consolidation policy root must be a JSON object.");
            }

            foreach (var property in RequiredPolicyProperties)
            {
                if (!doc.RootElement.TryGetProperty(property, out _))
                {
                    errors.Add($"Missing required property: {property}");
                }
            }

            ValidatePluginRules(doc.RootElement, errors);
            ValidateReleaseGates(doc.RootElement, errors);
            ValidateRoadmap(doc.RootElement, errors);
        }
        catch (JsonException ex)
        {
            errors.Add($"Invalid JSON: {ex.Message}");
        }
        catch (IOException ex)
        {
            errors.Add($"Unable to read consolidation policy: {ex.Message}");
        }

        return new PlatformConsolidationValidation(path, errors.Count == 0, errors);
    }

    private static void ValidatePluginRules(JsonElement root, List<string> errors)
    {
        if (!root.TryGetProperty("pluginPermissionRules", out var rules) || rules.ValueKind != JsonValueKind.Array)
        {
            errors.Add("pluginPermissionRules must be an array.");
            return;
        }

        var sensitiveDefaults = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "ModifyVmProfiles",
            "StartStopVm",
            "DiskManagement",
            "ExperimentalBackend",
            "NativeDriverAccess"
        };

        foreach (var rule in rules.EnumerateArray())
        {
            if (!rule.TryGetProperty("permission", out var permission))
            {
                errors.Add("Plugin permission rule is missing permission.");
                continue;
            }

            if (!rule.TryGetProperty("defaultAllowed", out var defaultAllowed))
            {
                errors.Add($"Plugin permission {permission.GetString()} is missing defaultAllowed.");
                continue;
            }

            if (sensitiveDefaults.Contains(permission.GetString() ?? string.Empty) && defaultAllowed.ValueKind == JsonValueKind.True)
            {
                errors.Add($"Sensitive plugin permission {permission.GetString()} must not be allowed by default.");
            }
        }
    }

    private static void ValidateReleaseGates(JsonElement root, List<string> errors)
    {
        if (!root.TryGetProperty("releaseQualityGates", out var gates) || gates.ValueKind != JsonValueKind.Array || gates.GetArrayLength() == 0)
        {
            errors.Add("releaseQualityGates must contain at least one gate.");
            return;
        }

        var hasBlockingGate = gates.EnumerateArray().Any(gate =>
            gate.TryGetProperty("blocksStableRelease", out var blocks) && blocks.ValueKind == JsonValueKind.True);
        if (!hasBlockingGate)
        {
            errors.Add("At least one release quality gate must block stable release.");
        }
    }

    private static void ValidateRoadmap(JsonElement root, List<string> errors)
    {
        if (!root.TryGetProperty("roadmap", out var roadmap) || roadmap.ValueKind != JsonValueKind.Array)
        {
            errors.Add("roadmap must be an array.");
            return;
        }

        var horizons = roadmap.EnumerateArray()
            .Where(item => item.TryGetProperty("horizon", out _))
            .Select(item => item.GetProperty("horizon").GetString())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        foreach (var required in new[] { "SixMonths", "TwelveMonths" })
        {
            if (!horizons.Contains(required))
            {
                errors.Add($"Roadmap is missing required horizon: {required}");
            }
        }
    }
}
