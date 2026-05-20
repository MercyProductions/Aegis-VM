namespace AegisVMCore.Controller;

public enum AegisGuestToolsChannel
{
    VirtioSerial,
    VsockResearch,
    SharedMemoryResearch
}

public enum AegisGuestToolsMessageKind
{
    Hello,
    Heartbeat,
    GuestInfo,
    TimeSyncRequest,
    TimeSyncResponse,
    ClipboardOffer,
    ClipboardData,
    SharedFolderList,
    SharedFolderRead,
    SharedFolderWrite,
    Shutdown,
    Reboot,
    ScreenResizeHint,
    DragDropOffer,
    Ack,
    Error
}

public enum AegisGuestToolsDirection
{
    HostToGuest,
    GuestToHost
}

public enum AegisGuestToolsFeature
{
    Heartbeat,
    GuestInfo,
    TimeSync,
    GracefulPower,
    ClipboardText,
    SharedFolders,
    GuestIpDetection,
    OsDetection,
    ScreenResizeResearch,
    DragDropResearch
}

public enum AegisSharedFolderPermission
{
    Disabled,
    ReadOnly,
    ReadWrite
}

public enum AegisClipboardMode
{
    Disabled,
    HostToGuest,
    GuestToHost,
    Bidirectional
}

public enum AegisGuestPowerCommandKind
{
    Shutdown,
    Reboot
}

public enum AegisGuestToolsPolicyResult
{
    Allowed,
    Rejected
}

public sealed record AegisGuestToolsChannelPlan(
    string Id,
    AegisGuestToolsChannel Channel,
    string GuestDevicePath,
    string HostEndpoint,
    uint QueueDepth,
    bool RequiresEncryption,
    IReadOnlyList<string> FailureRules);

public sealed record AegisGuestToolsAgentPlan(
    string AgentName,
    string Version,
    IReadOnlyList<string> SupportedGuests,
    IReadOnlyList<AegisGuestToolsFeature> Features,
    string InstallScope,
    IReadOnlyList<string> InstallerSteps);

public sealed record AegisGuestHeartbeatPolicy(
    TimeSpan Interval,
    TimeSpan Timeout,
    int MissedHeartbeatLimit,
    bool MarkUnresponsiveOnTimeout);

public sealed record AegisGuestHeartbeat(
    string MessageId,
    long GuestMonotonicTimeMs,
    string AgentVersion,
    DateTimeOffset HostReceivedUtc);

public sealed record AegisGuestInfo(
    string OsFamily,
    string OsName,
    string KernelVersion,
    string Hostname,
    string? PrimaryIpAddress,
    string? DistroId,
    IReadOnlyDictionary<string, string> Tags);

public sealed record AegisGuestToolsProtocolMessage(
    string MessageId,
    AegisGuestToolsMessageKind Kind,
    AegisGuestToolsDirection Direction,
    long Sequence,
    DateTimeOffset TimestampUtc,
    IReadOnlyDictionary<string, object?> Payload);

public sealed record AegisSharedFolderDefinition(
    string Id,
    string HostPath,
    string GuestMountPoint,
    AegisSharedFolderPermission Permission,
    bool Enabled,
    bool ReadOnlyByDefault,
    long MaxTransferBytes,
    IReadOnlyList<string> DeniedNamePatterns);

public sealed record AegisClipboardPolicy(
    AegisClipboardMode Mode,
    bool TextOnly,
    int MaxPayloadBytes,
    bool RequireUserGesture,
    bool RedactPayloadsInLogs);

public sealed record AegisTimeSyncPolicy(
    bool Enabled,
    TimeSpan MaxAllowedSkew,
    bool StepOnBoot,
    bool SlewDuringRuntime);

public sealed record AegisGuestPowerCommandPlan(
    AegisGuestPowerCommandKind Kind,
    string GuestCommand,
    TimeSpan Timeout,
    bool RequiresAck,
    IReadOnlyList<string> FallbackRules);

public sealed record AegisGuestToolsSecurityBoundary(
    bool RequiresExplicitPerVmEnablement,
    IReadOnlyList<string> TrustRules,
    IReadOnlyList<string> PathRules,
    IReadOnlyList<string> ClipboardRules,
    IReadOnlyList<string> LoggingRules);

public sealed record AegisGuestToolsPlan(
    string Name,
    string SchemaVersion,
    AegisGuestToolsAgentPlan Agent,
    AegisGuestToolsChannelPlan Channel,
    AegisGuestHeartbeatPolicy Heartbeat,
    IReadOnlyList<AegisSharedFolderDefinition> SharedFolders,
    AegisClipboardPolicy Clipboard,
    AegisTimeSyncPolicy TimeSync,
    IReadOnlyList<AegisGuestPowerCommandPlan> PowerCommands,
    IReadOnlyList<string> GuestInfoReporting,
    IReadOnlyList<string> ProtocolRules,
    AegisGuestToolsSecurityBoundary Security,
    IReadOnlyList<string> UiIntegrationPlan,
    IReadOnlyList<string> Diagnostics,
    IReadOnlyList<string> KnownLimitations);

public sealed record AegisGuestToolsPolicyDecision(
    string Name,
    AegisGuestToolsPolicyResult Result,
    string Detail);

public sealed record AegisGuestToolsEvent(
    DateTimeOffset TimestampUtc,
    string Component,
    string EventName,
    string Severity,
    IReadOnlyDictionary<string, object?> Fields);

public sealed record AegisGuestToolsTestResult(
    string Name,
    bool Passed,
    string Detail);

public sealed record AegisGuestToolsConfigValidation(
    string Path,
    bool Success,
    IReadOnlyList<string> Errors);

public sealed record AegisGuestToolsSmokeResult(
    string Name,
    AegisGuestToolsPlan Plan,
    IReadOnlyList<AegisGuestToolsProtocolMessage> Messages,
    IReadOnlyList<AegisGuestToolsPolicyDecision> PolicyDecisions,
    IReadOnlyList<AegisGuestToolsTestResult> Tests,
    IReadOnlyList<AegisGuestToolsEvent> Events)
{
    public bool Passed => Tests.All(test => test.Passed);
}
