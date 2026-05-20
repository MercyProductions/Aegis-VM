using AegisVM.Core;

namespace AegisVM.Host;

public enum ReleasePackagingKind
{
    MsixInstaller,
    PortableZip,
    DeveloperFolder
}

public enum ReleaseInstallScope
{
    PerUser,
    PerMachineFuture
}

public enum ReleaseChannel
{
    Dev,
    Alpha,
    Beta,
    Stable,
    LongTermSupport
}

public enum ReleaseDependencyKind
{
    WindowsVersion,
    DotNetRuntime,
    QemuSystem,
    QemuImg,
    UefiFirmware,
    WindowsFeature,
    SigningCertificate,
    DriverPackageFuture
}

public enum ReleaseRequirementLevel
{
    Required,
    Recommended,
    Optional,
    FutureGated
}

public enum ReleaseUpdatePolicy
{
    Manual,
    NotifyOnly,
    AppInstallerOnLaunch,
    InAppPromptFuture
}

public sealed record ReleaseArtifactPlan(
    string Id,
    ReleasePackagingKind Kind,
    ReleaseInstallScope Scope,
    string OutputPattern,
    IReadOnlyList<string> RequiredFiles,
    IReadOnlyList<string> ExcludedPaths,
    IReadOnlyList<string> ValidationRules);

public sealed record PortableModeLayoutPlan(
    string MarkerFile,
    string DataRoot,
    IReadOnlyList<string> Directories,
    IReadOnlyList<string> Rules);

public sealed record FirstRunSetupStep(
    string Id,
    string Title,
    bool Required,
    IReadOnlyList<string> Actions);

public sealed record ReleaseDependencyPlan(
    string Id,
    ReleaseDependencyKind Kind,
    ReleaseRequirementLevel Requirement,
    string Probe,
    string RecoveryAction,
    bool MayInstallAutomatically);

public sealed record BackendDependencyPlan(
    string BackendId,
    IReadOnlyList<ReleaseDependencyPlan> Dependencies,
    IReadOnlyList<string> LocatorOrder,
    IReadOnlyList<string> InstallRules);

public sealed record ReleaseUpdateChannelPlan(
    ReleaseChannel Channel,
    ReleaseUpdatePolicy Policy,
    string ManifestUri,
    bool AllowsRollback,
    IReadOnlyList<string> SafetyRules);

public sealed record ConfigMigrationStepPlan(
    int FromSchema,
    int ToSchema,
    string Id,
    bool BackupBeforeRun,
    IReadOnlyList<string> TransformRules,
    IReadOnlyList<string> ValidationRules);

public sealed record SupportBundlePlan(
    string Id,
    IReadOnlyList<string> IncludedFolders,
    IReadOnlyList<string> ExcludedGlobs,
    IReadOnlyList<string> RedactionRules,
    bool UploadAllowedByDefault);

public sealed record SigningChecklistItem(
    string Id,
    string Scope,
    bool RequiredForStable,
    string Evidence);

public sealed record UninstallCleanupStep(
    string Id,
    bool DefaultEnabled,
    bool DeletesUserData,
    string Description);

public sealed record ReleaseReadinessPlan(
    string ProductName,
    string SchemaVersion,
    string AppVersion,
    ReleaseChannel DefaultChannel,
    IReadOnlyList<ReleaseArtifactPlan> Artifacts,
    PortableModeLayoutPlan PortableLayout,
    IReadOnlyList<FirstRunSetupStep> FirstRunSteps,
    BackendDependencyPlan BackendDependencies,
    IReadOnlyList<ReleaseUpdateChannelPlan> UpdateChannels,
    IReadOnlyList<ConfigMigrationStepPlan> ConfigMigrations,
    SupportBundlePlan SupportBundle,
    IReadOnlyList<SigningChecklistItem> SigningChecklist,
    IReadOnlyList<UninstallCleanupStep> UninstallFlow,
    IReadOnlyList<string> CodingOrder,
    IReadOnlyList<string> TestingChecklist,
    IReadOnlyList<string> KnownBlockers);

public sealed record ReleaseReadinessCheck(
    string Name,
    DiagnosticStatus Status,
    string Detail);

public sealed record ReleaseReadinessReport(
    DateTimeOffset TimestampUtc,
    string AppVersion,
    IReadOnlyList<ReleaseReadinessCheck> Checks)
{
    public DiagnosticStatus OverallStatus
    {
        get
        {
            if (Checks.Any(check => check.Status == DiagnosticStatus.Fail))
            {
                return DiagnosticStatus.Fail;
            }

            if (Checks.Any(check => check.Status == DiagnosticStatus.Warning))
            {
                return DiagnosticStatus.Warning;
            }

            return Checks.Count == 0 ? DiagnosticStatus.Unknown : DiagnosticStatus.Pass;
        }
    }
}

public sealed record ReleaseManifestValidation(
    string Path,
    bool Success,
    IReadOnlyList<string> Errors);

public sealed record SupportBundleResult(
    bool Success,
    string Path,
    string Message,
    IReadOnlyList<string> IncludedFiles);
