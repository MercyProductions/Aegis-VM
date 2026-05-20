namespace AegisVMCore.Controller;

public enum AegisDisplayAdapterModel
{
    RamFramebuffer,
    VirtioGpu2D,
    UefiGopFramebuffer,
    BasicVgaFallback
}

public enum AegisFramebufferFormat
{
    Bgra32,
    Rgba32,
    Xrgb32
}

public enum AegisDisplayModeKind
{
    Windowed,
    Fullscreen,
    BorderlessFullscreen
}

public enum AegisDisplayScalingMode
{
    Integer,
    Fit,
    Fill,
    Stretch,
    Native
}

public enum AegisPointerMode
{
    Absolute,
    Relative,
    CapturedRelative
}

public enum AegisInputEventKind
{
    KeyDown,
    KeyUp,
    PointerMove,
    PointerButtonDown,
    PointerButtonUp,
    PointerWheel,
    CaptureChanged,
    CtrlAltDel
}

public enum AegisDisplayResizePolicy
{
    Disabled,
    HostSuggests,
    GuestConfirms,
    ImmediateForResearch
}

public enum AegisDisplayDiagnosticStatus
{
    Pass,
    Warning,
    Fail
}

public sealed record AegisFramebufferDefinition(
    string Id,
    uint Width,
    uint Height,
    AegisFramebufferFormat Format,
    uint BytesPerPixel,
    uint StrideBytes,
    ulong GuestPhysicalAddress,
    ulong LengthBytes,
    bool GuestWritable,
    bool DirtyTrackingEnabled);

public sealed record AegisDirtyRectangle(
    uint X,
    uint Y,
    uint Width,
    uint Height);

public sealed record AegisDisplayOutputDefinition(
    string Id,
    uint ScanoutIndex,
    bool Enabled,
    uint Width,
    uint Height,
    uint RefreshRateHz,
    AegisDisplayScalingMode ScalingMode,
    string EdidPolicy);

public sealed record AegisVirtualDisplayAdapterPlan(
    string Id,
    AegisDisplayAdapterModel InitialModel,
    IReadOnlyList<AegisDisplayAdapterModel> FallbackModels,
    IReadOnlyList<string> SupportedCommands,
    IReadOnlyList<string> FeatureGates,
    IReadOnlyList<string> FailureRules);

public sealed record AegisHostRenderingPipelinePlan(
    string Backend,
    string UploadStrategy,
    string PresentStrategy,
    IReadOnlyList<string> RenderSteps,
    IReadOnlyList<string> ThreadingRules,
    IReadOnlyList<string> FailureRules);

public sealed record AegisInputCapturePlan(
    bool CaptureKeyboard,
    bool CaptureMouse,
    AegisPointerMode PointerMode,
    bool HasReleaseShortcut,
    string ReleaseShortcut,
    bool ClipboardAware,
    IReadOnlyList<string> SafetyRules);

public sealed record AegisInputEvent(
    string EventId,
    AegisInputEventKind Kind,
    long Sequence,
    DateTimeOffset TimestampUtc,
    IReadOnlyDictionary<string, object?> Fields);

public sealed record AegisScreenResizeRequest(
    string RequestId,
    uint Width,
    uint Height,
    AegisDisplayResizePolicy Policy,
    DateTimeOffset TimestampUtc,
    string Reason);

public sealed record AegisScreenResizeDecision(
    string RequestId,
    bool Accepted,
    string Message);

public sealed record AegisFallbackConsolePlan(
    bool SerialEnabled,
    string SerialPort,
    bool TextModeFallback,
    IReadOnlyList<string> ActivationRules,
    IReadOnlyList<string> Diagnostics);

public sealed record AegisDisplayPerformanceMetrics(
    uint FramesPresented,
    uint DirtyRectangles,
    ulong BytesUploaded,
    double AverageFrameTimeMs,
    double LastPresentLatencyMs,
    double EstimatedFramesPerSecond);

public sealed record AegisDisplayDiagnostic(
    string Name,
    AegisDisplayDiagnosticStatus Status,
    string Detail);

public sealed record AegisDisplayConsolePlan(
    string Name,
    string SchemaVersion,
    AegisVirtualDisplayAdapterPlan Adapter,
    AegisFramebufferDefinition Framebuffer,
    IReadOnlyList<AegisDisplayOutputDefinition> Outputs,
    AegisHostRenderingPipelinePlan HostRendering,
    AegisInputCapturePlan InputCapture,
    AegisDisplayResizePolicy ResizePolicy,
    AegisFallbackConsolePlan FallbackConsole,
    IReadOnlyList<string> MultiMonitorResearch,
    IReadOnlyList<string> ClipboardConsoleIntegration,
    IReadOnlyList<string> DisplayDiagnostics,
    IReadOnlyList<string> UiIntegrationPlan,
    IReadOnlyList<string> CodingOrder,
    IReadOnlyList<string> TestingChecklist,
    IReadOnlyList<string> KnownLimitations);

public sealed record AegisDisplayConsoleEvent(
    DateTimeOffset TimestampUtc,
    string Component,
    string EventName,
    string Severity,
    IReadOnlyDictionary<string, object?> Fields);

public sealed record AegisDisplayConsoleTestResult(
    string Name,
    bool Passed,
    string Detail);

public sealed record AegisDisplayConsoleConfigValidation(
    string Path,
    bool Success,
    IReadOnlyList<string> Errors);

public sealed record AegisDisplayConsoleSmokeResult(
    string Name,
    AegisDisplayConsolePlan Plan,
    IReadOnlyList<AegisDirtyRectangle> DirtyRectangles,
    IReadOnlyList<AegisInputEvent> InputEvents,
    IReadOnlyList<AegisScreenResizeDecision> ResizeDecisions,
    IReadOnlyList<AegisDisplayDiagnostic> Diagnostics,
    AegisDisplayPerformanceMetrics Metrics,
    IReadOnlyList<AegisDisplayConsoleTestResult> Tests,
    IReadOnlyList<AegisDisplayConsoleEvent> Events)
{
    public bool Passed =>
        Tests.All(test => test.Passed) &&
        Diagnostics.All(diagnostic => diagnostic.Status is AegisDisplayDiagnosticStatus.Pass or AegisDisplayDiagnosticStatus.Warning);
}
