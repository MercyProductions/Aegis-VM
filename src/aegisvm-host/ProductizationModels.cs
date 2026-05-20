namespace AegisVM.Host;

public enum ProductLicenseTier
{
    Community,
    Pro,
    Workstation,
    Enterprise,
    Internal
}

public enum ProductLicenseState
{
    Unlicensed,
    Trial,
    Valid,
    Expired,
    Invalid,
    GracePeriod,
    OfflineValid
}

public enum ProductLicenseValidationMode
{
    OfflineSignedToken,
    OnlineAccount,
    ManualKey,
    EnterpriseLicenseFile
}

public enum FeatureFlagStage
{
    Off,
    Internal,
    Beta,
    PublicPreview,
    Stable
}

public enum FeatureRolloutScope
{
    AllUsers,
    LicenseTier,
    ReleaseChannel,
    MachineId,
    UserId
}

public enum SupportIssueCategory
{
    Install,
    Licensing,
    Backend,
    VmLaunch,
    Snapshot,
    Networking,
    Display,
    Performance,
    Crash,
    Documentation,
    FeatureRequest
}

public enum SupportSeverity
{
    Low,
    Normal,
    High,
    Critical
}

public sealed record ProductTierFeature(
    string Id,
    string Name,
    bool Included,
    string Limit);

public sealed record ProductTierDefinition(
    ProductLicenseTier Tier,
    string DisplayName,
    string IntendedUser,
    IReadOnlyList<ProductTierFeature> Features,
    IReadOnlyList<string> SupportPolicy);

public sealed record LicenseValidationPlan(
    ProductLicenseValidationMode Mode,
    bool RequiresNetwork,
    bool AllowsGracePeriod,
    TimeSpan GracePeriod,
    IReadOnlyList<string> ValidationSteps,
    IReadOnlyList<string> FailureHandling);

public sealed record ProductLicenseStatus(
    ProductLicenseState State,
    ProductLicenseTier Tier,
    string Subject,
    DateTimeOffset? ExpiresUtc,
    IReadOnlyList<string> EnabledFeatures,
    IReadOnlyList<string> Warnings);

public sealed record FeatureFlagDefinition(
    string Key,
    string Description,
    bool DefaultEnabled,
    FeatureFlagStage Stage,
    FeatureRolloutScope Scope,
    IReadOnlyList<ProductLicenseTier> AllowedTiers,
    IReadOnlyList<string> SafetyRules);

public sealed record FeatureFlagEvaluation(
    string Key,
    bool Enabled,
    string Reason);

public sealed record DocumentationPagePlan(
    string Id,
    string Title,
    string Path,
    string Audience,
    IReadOnlyList<string> Sections);

public sealed record TroubleshootingArticlePlan(
    string Id,
    string Title,
    IReadOnlyList<string> Symptoms,
    IReadOnlyList<string> Checks,
    IReadOnlyList<string> Fixes,
    IReadOnlyList<string> EscalationData);

public sealed record SupportIssueDraft(
    string Title,
    SupportIssueCategory Category,
    SupportSeverity Severity,
    IReadOnlyList<string> UserPrompts,
    bool IncludeSupportBundleByDefault,
    IReadOnlyList<string> RedactionNotes);

public sealed record FeedbackFlowPlan(
    IReadOnlyList<SupportIssueDraft> IssueDrafts,
    IReadOnlyList<string> SubmissionChannels,
    IReadOnlyList<string> PrivacyRules);

public sealed record ReleaseNoteItem(
    string Version,
    string Channel,
    DateTimeOffset ReleaseDateUtc,
    IReadOnlyList<string> Highlights,
    IReadOnlyList<string> Fixes,
    IReadOnlyList<string> BreakingChanges,
    IReadOnlyList<string> KnownIssues);

public sealed record ProductizationPlan(
    string ProductName,
    string SchemaVersion,
    IReadOnlyList<ProductTierDefinition> Tiers,
    IReadOnlyList<LicenseValidationPlan> LicenseValidation,
    IReadOnlyList<FeatureFlagDefinition> FeatureFlags,
    IReadOnlyList<DocumentationPagePlan> Documentation,
    IReadOnlyList<TroubleshootingArticlePlan> Troubleshooting,
    FeedbackFlowPlan Feedback,
    IReadOnlyList<ReleaseNoteItem> ReleaseNotes,
    IReadOnlyList<string> UiIntegrationPlan,
    IReadOnlyList<string> CodingOrder,
    IReadOnlyList<string> TestingChecklist,
    IReadOnlyList<string> KnownLimitations);

public sealed record ProductizationValidationResult(
    string Path,
    bool Success,
    IReadOnlyList<string> Errors);
