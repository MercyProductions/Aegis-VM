using System.Text.Json;

namespace AegisVM.Host;

public sealed class ProductizationService
{
    private static readonly string[] RequiredLicenseProperties =
    [
        "licenseId",
        "subject",
        "tier",
        "issuedUtc",
        "expiresUtc",
        "features",
        "signature"
    ];

    private static readonly string[] RequiredFeatureFlagProperties =
    [
        "schemaVersion",
        "flags"
    ];

    private readonly AegisPaths _paths;

    public ProductizationService(AegisPaths paths)
    {
        _paths = paths;
    }

    public ProductizationPlan CreateDefaultPlan()
    {
        return new ProductizationPlan(
            ProductName: "AegisVM",
            SchemaVersion: "1.0",
            Tiers:
            [
                new ProductTierDefinition(
                    ProductLicenseTier.Community,
                    "Community",
                    "Students, hobbyists, and basic local VM testing.",
                    [
                        new ProductTierFeature("vm.create", "Create and run local VMs", true, "Local use"),
                        new ProductTierFeature("backend.qemu", "QEMU backend", true, "Manual dependency setup"),
                        new ProductTierFeature("snapshots.basic", "Basic snapshots", true, "Powered-off snapshots"),
                        new ProductTierFeature("support.bundle", "Local support bundle export", true, "Manual export only"),
                        new ProductTierFeature("automation.advanced", "Advanced automation", false, "Upgrade required")
                    ],
                    ["Community documentation", "Self-service troubleshooting"]),
                new ProductTierDefinition(
                    ProductLicenseTier.Pro,
                    "Pro",
                    "Individual power users and independent developers.",
                    [
                        new ProductTierFeature("vm.create", "Create and run local VMs", true, "Local use"),
                        new ProductTierFeature("snapshots.timeline", "Snapshot timeline", true, "Per-VM timeline"),
                        new ProductTierFeature("templates.custom", "Custom templates", true, "Local catalog"),
                        new ProductTierFeature("automation.basic", "Basic automation", true, "Per-VM hooks"),
                        new ProductTierFeature("support.priority", "Priority support workflow", true, "Support bundle attached by choice")
                    ],
                    ["Priority documentation", "Issue templates", "Manual support bundle review"]),
                new ProductTierDefinition(
                    ProductLicenseTier.Workstation,
                    "Workstation",
                    "Professional labs, QA, and heavy local virtualization workflows.",
                    [
                        new ProductTierFeature("networks.advanced", "Advanced virtual networks", true, "NAT, host-only, isolated lab"),
                        new ProductTierFeature("automation.scheduled", "Scheduled snapshots", true, "Policy-limited"),
                        new ProductTierFeature("diagnostics.deep", "Deep diagnostics", true, "Local reports"),
                        new ProductTierFeature("feature.preview", "Preview features", true, "Opt-in only")
                    ],
                    ["Workstation setup guide", "Diagnostic bundle workflow"]),
                new ProductTierDefinition(
                    ProductLicenseTier.Enterprise,
                    "Enterprise",
                    "Teams that need managed licensing, policy, and offline activation.",
                    [
                        new ProductTierFeature("license.offline", "Offline license file", true, "Signed enterprise file"),
                        new ProductTierFeature("policy.managed", "Managed policy", true, "Future admin template"),
                        new ProductTierFeature("support.enterprise", "Enterprise support workflow", true, "Org-scoped support metadata")
                    ],
                    ["Admin documentation", "Offline activation guide", "Policy deployment notes"])
            ],
            LicenseValidation:
            [
                new LicenseValidationPlan(
                    ProductLicenseValidationMode.OfflineSignedToken,
                    RequiresNetwork: false,
                    AllowsGracePeriod: true,
                    GracePeriod: TimeSpan.FromDays(14),
                    ValidationSteps:
                    [
                        "Parse license file.",
                        "Validate required fields.",
                        "Verify signature against pinned product public key.",
                        "Check subject, machine binding, tier, feature entitlements, and expiration.",
                        "Cache last-known-good state for grace-period operation."
                    ],
                    FailureHandling:
                    [
                        "Keep Community features available.",
                        "Warn before disabling paid-only features.",
                        "Never stop a running VM solely because a license check fails."
                    ]),
                new LicenseValidationPlan(
                    ProductLicenseValidationMode.OnlineAccount,
                    RequiresNetwork: true,
                    AllowsGracePeriod: true,
                    GracePeriod: TimeSpan.FromDays(7),
                    ValidationSteps:
                    [
                        "Authenticate user with product account.",
                        "Fetch signed entitlement token.",
                        "Store token locally for offline checks.",
                        "Refresh token on update or account switch."
                    ],
                    FailureHandling:
                    [
                        "Fall back to cached token.",
                        "Show account status in settings.",
                        "Avoid blocking local troubleshooting when service is unavailable."
                    ])
            ],
            FeatureFlags:
            [
                new FeatureFlagDefinition("ui.help-center", "In-app help center surface.", true, FeatureFlagStage.PublicPreview, FeatureRolloutScope.AllUsers, [ProductLicenseTier.Community, ProductLicenseTier.Pro, ProductLicenseTier.Workstation, ProductLicenseTier.Enterprise], ["Help content must work offline."]),
                new FeatureFlagDefinition("support.issue-draft", "Guided feedback and issue report drafts.", true, FeatureFlagStage.PublicPreview, FeatureRolloutScope.AllUsers, [ProductLicenseTier.Community, ProductLicenseTier.Pro, ProductLicenseTier.Workstation, ProductLicenseTier.Enterprise], ["No automatic upload."]),
                new FeatureFlagDefinition("license.offline-file", "Offline license file validation.", false, FeatureFlagStage.Beta, FeatureRolloutScope.LicenseTier, [ProductLicenseTier.Enterprise, ProductLicenseTier.Internal], ["Must validate signature before enabling paid entitlements."]),
                new FeatureFlagDefinition("updates.release-notes", "Release notes shown with updates.", true, FeatureFlagStage.PublicPreview, FeatureRolloutScope.AllUsers, [ProductLicenseTier.Community, ProductLicenseTier.Pro, ProductLicenseTier.Workstation, ProductLicenseTier.Enterprise], ["Never hide security notes behind paid tiers."]),
                new FeatureFlagDefinition("diagnostics.deep-report", "Deep local diagnostics reports.", false, FeatureFlagStage.Beta, FeatureRolloutScope.LicenseTier, [ProductLicenseTier.Workstation, ProductLicenseTier.Enterprise, ProductLicenseTier.Internal], ["Reports remain local until user exports them."])
            ],
            Documentation:
            [
                new DocumentationPagePlan("quick-start", "Quick Start", "docs/product/quick-start.md", "New users", ["Install", "Choose backend", "Create VM", "Boot from ISO", "Export logs"]),
                new DocumentationPagePlan("troubleshooting", "Troubleshooting", "docs/product/troubleshooting.md", "All users", ["Backend missing", "VM fails to boot", "No UEFI firmware", "Networking issues", "Support bundle"]),
                new DocumentationPagePlan("licensing", "Licensing", "docs/product/licensing.md", "Prospective and paid users", ["Tiers", "Offline validation", "Grace period", "Privacy"]),
                new DocumentationPagePlan("privacy-security", "Privacy and Security", "docs/product/privacy-security.md", "All users", ["Local data", "Support bundles", "Crash reports", "Driver policy"])
            ],
            Troubleshooting:
            [
                new TroubleshootingArticlePlan(
                    "qemu-missing",
                    "QEMU backend not found",
                    ["Backend status is missing dependency.", "Launch preview is unavailable."],
                    ["Check configured backend folder.", "Check AEGISVM_QEMU_HOME.", "Check PATH."],
                    ["Select QEMU folder in settings.", "Install QEMU manually.", "Run diagnostics again."],
                    ["Backend health report", "Launch preview", "Support bundle"]),
                new TroubleshootingArticlePlan(
                    "uefi-missing",
                    "UEFI firmware missing",
                    ["UEFI guest cannot boot.", "Firmware path warning appears."],
                    ["Check OVMF path.", "Check firmware mode in VM profile."],
                    ["Install or select OVMF firmware.", "Switch test VM to BIOS if the guest supports it."],
                    ["VM profile", "Backend health report"]),
                new TroubleshootingArticlePlan(
                    "vm-crash",
                    "VM process crashed",
                    ["VM state is crashed.", "QEMU process exited unexpectedly."],
                    ["Inspect live logs.", "Check ISO and disk paths.", "Run diagnostics."],
                    ["Export support bundle.", "Try safe launch settings.", "Recreate launch preview."],
                    ["Logs", "Profile JSON", "Crash report"])
            ],
            Feedback: new FeedbackFlowPlan(
                IssueDrafts:
                [
                    new SupportIssueDraft("VM failed to start", SupportIssueCategory.VmLaunch, SupportSeverity.High, ["What guest OS?", "What ISO or disk?", "What did the launch preview show?"], true, ["Do not attach VM disks.", "Review profile paths before sharing."]),
                    new SupportIssueDraft("Backend setup problem", SupportIssueCategory.Backend, SupportSeverity.Normal, ["Where is QEMU installed?", "What does diagnostics report?", "Is WHPX enabled?"], true, ["No automatic upload."]),
                    new SupportIssueDraft("Licensing or activation issue", SupportIssueCategory.Licensing, SupportSeverity.Normal, ["What tier?", "Online or offline validation?", "What warning appears?"], false, ["Do not share private keys or full account tokens."])
                ],
                SubmissionChannels: ["Copy issue draft", "Export local support bundle", "Future authenticated support portal"],
                PrivacyRules: ["User reviews every bundle before sharing.", "No crash upload by default.", "No VM disk or ISO collection."]),
            ReleaseNotes:
            [
                new ReleaseNoteItem(
                    Version: "0.18.0-alpha.1",
                    Channel: "alpha",
                    ReleaseDateUtc: DateTimeOffset.Parse("2026-05-19T00:00:00Z"),
                    Highlights: ["Productization layer", "License and feature-tier contracts", "Help center documentation structure"],
                    Fixes: ["Support workflows now have explicit privacy rules."],
                    BreakingChanges: [],
                    KnownIssues: ["License signatures are schema-planned but not cryptographically verified yet."])
            ],
            UiIntegrationPlan:
            [
                "Add Account and License settings page.",
                "Add feature tier comparison to About/Account.",
                "Add Help Center navigation item.",
                "Add Troubleshooting guided flow from Diagnostics.",
                "Add Export Support Bundle button with preview.",
                "Add Feedback draft dialog with copy/export actions.",
                "Show release notes after update."
            ],
            CodingOrder:
            [
                "Add productization service and models.",
                "Add license and feature flag schemas.",
                "Add sample license and feature flag files.",
                "Add product documentation pages.",
                "Add check script for productization artifacts.",
                "Wire Account/Help UI to service.",
                "Implement real signature validation with pinned public key.",
                "Add optional online account service adapter."
            ],
            TestingChecklist:
            [
                "Community tier exposes core VM creation.",
                "Paid-only feature flags do not hide essential troubleshooting.",
                "Offline license file validates schema and failure paths.",
                "Expired license falls back without stopping running VMs.",
                "Support issue draft can be generated without network.",
                "Support bundle export excludes disks and ISO files.",
                "Release notes render offline."
            ],
            KnownLimitations:
            [
                "No payment processor or account service is implemented.",
                "Offline signatures are planned but not cryptographically enforced yet.",
                "Feature flags are local contracts, not remote rollout infrastructure.",
                "Help center UI is planned but not wired into WPF yet.",
                "Support submission is copy/export only, not uploaded."
            ]);
    }

    public ProductizationValidationResult ValidateLicenseFile(string path)
    {
        return ValidateRequiredJson(path, RequiredLicenseProperties, root =>
        {
            var errors = new List<string>();
            if (root.TryGetProperty("tier", out var tier) &&
                !Enum.TryParse<ProductLicenseTier>(tier.GetString(), ignoreCase: true, out _))
            {
                errors.Add("tier is not a known product tier.");
            }

            if (root.TryGetProperty("features", out var features) && features.ValueKind != JsonValueKind.Array)
            {
                errors.Add("features must be an array.");
            }

            return errors;
        });
    }

    public ProductizationValidationResult ValidateFeatureFlagsFile(string path)
    {
        return ValidateRequiredJson(path, RequiredFeatureFlagProperties, root =>
        {
            var errors = new List<string>();
            if (!root.TryGetProperty("flags", out var flags) || flags.ValueKind != JsonValueKind.Array)
            {
                errors.Add("flags must be an array.");
                return errors;
            }

            foreach (var flag in flags.EnumerateArray())
            {
                if (!flag.TryGetProperty("key", out _))
                {
                    errors.Add("feature flag is missing key.");
                }

                if (!flag.TryGetProperty("defaultEnabled", out _))
                {
                    errors.Add("feature flag is missing defaultEnabled.");
                }
            }

            return errors;
        });
    }

    public IReadOnlyList<FeatureFlagEvaluation> EvaluateFeatureFlags(ProductLicenseTier tier)
    {
        return CreateDefaultPlan().FeatureFlags
            .Select(flag =>
            {
                var tierAllowed = flag.AllowedTiers.Contains(tier);
                var enabled = flag.DefaultEnabled && tierAllowed && flag.Stage != FeatureFlagStage.Off;
                var reason = enabled
                    ? $"Enabled for {tier}."
                    : !tierAllowed
                        ? $"Disabled because {tier} is not in the allowed tier list."
                        : flag.Stage == FeatureFlagStage.Off
                            ? "Disabled because the flag stage is Off."
                            : "Disabled by default.";
                return new FeatureFlagEvaluation(flag.Key, enabled, reason);
            })
            .ToList();
    }

    public SupportIssueDraft CreateSupportIssueDraft(SupportIssueCategory category, SupportSeverity severity)
    {
        var existing = CreateDefaultPlan().Feedback.IssueDrafts.FirstOrDefault(issue => issue.Category == category);
        if (existing is not null)
        {
            return existing with { Severity = severity };
        }

        return new SupportIssueDraft(
            Title: "AegisVM support request",
            Category: category,
            Severity: severity,
            UserPrompts: ["What were you trying to do?", "What happened?", "What did you expect?"],
            IncludeSupportBundleByDefault: true,
            RedactionNotes: ["Review logs and profile paths before sharing.", "Do not attach VM disks or ISO files."]);
    }

    private ProductizationValidationResult ValidateRequiredJson(
        string path,
        IReadOnlyList<string> requiredProperties,
        Func<JsonElement, IReadOnlyList<string>> additionalValidation)
    {
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
        {
            return new ProductizationValidationResult(path, false, ["File was not found."]);
        }

        try
        {
            using var stream = File.OpenRead(path);
            using var doc = JsonDocument.Parse(stream);
            if (doc.RootElement.ValueKind != JsonValueKind.Object)
            {
                errors.Add("Root must be a JSON object.");
            }

            foreach (var property in requiredProperties)
            {
                if (!doc.RootElement.TryGetProperty(property, out _))
                {
                    errors.Add($"Missing required property: {property}");
                }
            }

            errors.AddRange(additionalValidation(doc.RootElement));
        }
        catch (JsonException ex)
        {
            errors.Add($"Invalid JSON: {ex.Message}");
        }
        catch (IOException ex)
        {
            errors.Add($"Unable to read file: {ex.Message}");
        }

        return new ProductizationValidationResult(path, errors.Count == 0, errors);
    }
}
