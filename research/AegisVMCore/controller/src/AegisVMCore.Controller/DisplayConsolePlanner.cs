using System.Text.Json;

namespace AegisVMCore.Controller;

public static class DisplayConsolePlanner
{
    private const uint DefaultWidth = 1024;
    private const uint DefaultHeight = 768;
    private const uint DefaultBytesPerPixel = 4;

    public static AegisDisplayConsolePlan CreateDefaultPlan()
    {
        return new AegisDisplayConsolePlan(
            "AegisVMCore Phase 15 display pipeline and console experience",
            "aegisvmcore.display.v0",
            CreateAdapterPlan(),
            CreateFramebuffer(DefaultWidth, DefaultHeight),
            CreateOutputs(),
            CreateHostRenderingPlan(),
            CreateInputCapturePlan(),
            AegisDisplayResizePolicy.GuestConfirms,
            CreateFallbackConsolePlan(),
            CreateMultiMonitorResearch(),
            CreateClipboardConsoleIntegration(),
            CreateDisplayDiagnostics(),
            CreateUiIntegrationPlan(),
            CreateCodingOrder(),
            CreateTestingChecklist(),
            CreateKnownLimitations());
    }

    public static AegisDisplayConsoleSmokeResult RunSmokeTests()
    {
        var plan = CreateDefaultPlan();
        var framebuffer = new FramebufferMemory(plan.Framebuffer);
        var inputQueue = new DisplayInputQueue(capacity: 8);
        var resizeController = new DisplayResizeController(minWidth: 640, minHeight: 480, maxWidth: 3840, maxHeight: 2160);
        var events = new List<AegisDisplayConsoleEvent>();
        var tests = new List<AegisDisplayConsoleTestResult>();
        var diagnostics = new List<AegisDisplayDiagnostic>();

        var fill = framebuffer.FillRectangle(new AegisDirtyRectangle(10, 20, 320, 180), color: 0xFF336699);
        var clipped = framebuffer.FillRectangle(new AegisDirtyRectangle(1000, 760, 100, 100), color: 0xFFE0E0E0);
        var rejected = framebuffer.FillRectangle(new AegisDirtyRectangle(DefaultWidth + 4, DefaultHeight + 4, 16, 16), color: 0xFFFFFFFF);

        tests.Add(new AegisDisplayConsoleTestResult(
            "framebuffer-size-is-aligned",
            plan.Framebuffer.StrideBytes == plan.Framebuffer.Width * plan.Framebuffer.BytesPerPixel &&
            plan.Framebuffer.LengthBytes == plan.Framebuffer.StrideBytes * plan.Framebuffer.Height,
            $"{plan.Framebuffer.Width}x{plan.Framebuffer.Height} stride={plan.Framebuffer.StrideBytes} length={plan.Framebuffer.LengthBytes}"));

        tests.Add(new AegisDisplayConsoleTestResult(
            "dirty-rectangle-recorded",
            fill.Accepted && framebuffer.DirtyRectangles.Count >= 1,
            fill.Message));

        tests.Add(new AegisDisplayConsoleTestResult(
            "dirty-rectangle-clipped",
            clipped.Accepted && clipped.Rectangle.Width == 24 && clipped.Rectangle.Height == 8,
            clipped.Message));

        tests.Add(new AegisDisplayConsoleTestResult(
            "out-of-bounds-dirty-rectangle-rejected",
            !rejected.Accepted,
            rejected.Message));

        var keyDown = inputQueue.Enqueue(AegisInputEventKind.KeyDown, new Dictionary<string, object?> { ["key"] = "A" });
        var pointerMove = inputQueue.Enqueue(AegisInputEventKind.PointerMove, new Dictionary<string, object?> { ["x"] = 120, ["y"] = 80 });
        var capture = inputQueue.Enqueue(AegisInputEventKind.CaptureChanged, new Dictionary<string, object?> { ["captured"] = true });
        _ = keyDown;
        _ = pointerMove;
        _ = capture;

        tests.Add(new AegisDisplayConsoleTestResult(
            "input-events-are-sequenced",
            inputQueue.Events.Select(input => input.Sequence).SequenceEqual([1L, 2L, 3L]),
            $"Queued {inputQueue.Events.Count} input events."));

        tests.Add(new AegisDisplayConsoleTestResult(
            "capture-release-shortcut-defined",
            plan.InputCapture.HasReleaseShortcut && !string.IsNullOrWhiteSpace(plan.InputCapture.ReleaseShortcut),
            plan.InputCapture.ReleaseShortcut));

        var acceptedResize = resizeController.Evaluate(new AegisScreenResizeRequest(
            Guid.NewGuid().ToString("n"),
            1280,
            720,
            AegisDisplayResizePolicy.GuestConfirms,
            DateTimeOffset.UtcNow,
            "window-resized"));
        var rejectedResize = resizeController.Evaluate(new AegisScreenResizeRequest(
            Guid.NewGuid().ToString("n"),
            120,
            90,
            AegisDisplayResizePolicy.GuestConfirms,
            DateTimeOffset.UtcNow,
            "too-small"));
        var resizeDecisions = new[] { acceptedResize, rejectedResize };

        tests.Add(new AegisDisplayConsoleTestResult(
            "resize-request-accepted-within-bounds",
            acceptedResize.Accepted,
            acceptedResize.Message));
        tests.Add(new AegisDisplayConsoleTestResult(
            "resize-request-rejected-outside-bounds",
            !rejectedResize.Accepted,
            rejectedResize.Message));

        diagnostics.AddRange(RunDiagnostics(plan, framebuffer, inputQueue));

        var bytesUploaded = framebuffer.DirtyRectangles.Aggregate(0UL, (total, rect) => total + (ulong)rect.Width * rect.Height * plan.Framebuffer.BytesPerPixel);
        var metrics = new AegisDisplayPerformanceMetrics(
            FramesPresented: 1,
            DirtyRectangles: (uint)framebuffer.DirtyRectangles.Count,
            BytesUploaded: bytesUploaded,
            AverageFrameTimeMs: 16.7,
            LastPresentLatencyMs: 4.2,
            EstimatedFramesPerSecond: 59.8);

        tests.Add(new AegisDisplayConsoleTestResult(
            "metrics-track-frame-and-upload",
            metrics.FramesPresented == 1 && metrics.BytesUploaded > 0,
            $"frames={metrics.FramesPresented} uploaded={metrics.BytesUploaded}"));

        tests.Add(new AegisDisplayConsoleTestResult(
            "fallback-console-enabled",
            plan.FallbackConsole.SerialEnabled && plan.FallbackConsole.TextModeFallback,
            $"{plan.FallbackConsole.SerialPort} fallback enabled."));

        events.Add(CreateEvent("display.framebuffer.updated", "debug", new Dictionary<string, object?>
        {
            ["dirtyRectangles"] = framebuffer.DirtyRectangles.Count,
            ["bytesUploaded"] = metrics.BytesUploaded
        }));
        events.Add(CreateEvent("display.input.captured", "info", new Dictionary<string, object?>
        {
            ["keyboard"] = plan.InputCapture.CaptureKeyboard,
            ["mouse"] = plan.InputCapture.CaptureMouse,
            ["releaseShortcut"] = plan.InputCapture.ReleaseShortcut
        }));
        events.Add(CreateEvent("display.resize.requested", "info", new Dictionary<string, object?>
        {
            ["width"] = 1280,
            ["height"] = 720,
            ["accepted"] = acceptedResize.Accepted
        }));
        events.Add(CreateEvent("display.console.fallback_available", "info", new Dictionary<string, object?>
        {
            ["serialPort"] = plan.FallbackConsole.SerialPort
        }));

        return new AegisDisplayConsoleSmokeResult(
            "AegisVMCore Phase 15 display console smoke",
            plan,
            framebuffer.DirtyRectangles,
            inputQueue.Events,
            resizeDecisions,
            diagnostics,
            metrics,
            tests,
            events);
    }

    public static AegisDisplayConsoleEvent CreateSampleEvent()
    {
        return CreateEvent("display.framebuffer.presented", "info", new Dictionary<string, object?>
        {
            ["vmId"] = "vm.display-lab",
            ["resolution"] = "1024x768",
            ["phase"] = "phase-15-harness"
        });
    }

    public static AegisDisplayConsoleConfigValidation ValidateConfigFile(string configPath)
    {
        var errors = new List<string>();
        if (!File.Exists(configPath))
        {
            return new AegisDisplayConsoleConfigValidation(configPath, false, ["Config file does not exist."]);
        }

        try
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(configPath));
            var root = doc.RootElement;
            Require(root, "schemaVersion", errors);
            Require(root, "vmId", errors);
            Require(root, "adapter", errors);
            Require(root, "framebuffer", errors);
            Require(root, "outputs", errors);
            Require(root, "rendering", errors);
            Require(root, "input", errors);
            Require(root, "resize", errors);
            Require(root, "fallbackConsole", errors);
            Require(root, "diagnostics", errors);

            if (root.TryGetProperty("schemaVersion", out var schema) &&
                schema.GetString() != "aegisvmcore.display.v0")
            {
                errors.Add("schemaVersion must be aegisvmcore.display.v0.");
            }
        }
        catch (Exception ex)
        {
            errors.Add(ex.Message);
        }

        return new AegisDisplayConsoleConfigValidation(configPath, errors.Count == 0, errors);
    }

    private static AegisVirtualDisplayAdapterPlan CreateAdapterPlan()
    {
        return new AegisVirtualDisplayAdapterPlan(
            "display0",
            AegisDisplayAdapterModel.RamFramebuffer,
            [
                AegisDisplayAdapterModel.UefiGopFramebuffer,
                AegisDisplayAdapterModel.BasicVgaFallback,
                AegisDisplayAdapterModel.VirtioGpu2D
            ],
            [
                "get-display-info",
                "create-2d-resource",
                "attach-backing",
                "set-scanout",
                "transfer-to-host-2d",
                "resource-flush",
                "cursor-update"
            ],
            [
                "Start with RAM framebuffer before virtio-gpu command processing.",
                "Enable virtio-gpu 2D only after framebuffer and resize paths are deterministic.",
                "Do not expose virgl, blob resources, or 3D contexts in Phase 15.",
                "Multi-monitor stays disabled until one scanout is stable."
            ],
            [
                "If framebuffer stalls, keep VM running and show fallback serial console.",
                "If resize is rejected, keep current mode and surface a warning.",
                "If host rendering fails, switch to software copy preview or serial fallback.",
                "Never reset the VM solely because the display path fails."
            ]);
    }

    private static AegisFramebufferDefinition CreateFramebuffer(uint width, uint height)
    {
        var stride = checked(width * DefaultBytesPerPixel);
        return new AegisFramebufferDefinition(
            "fb0",
            width,
            height,
            AegisFramebufferFormat.Bgra32,
            DefaultBytesPerPixel,
            stride,
            0xE0000000,
            checked((ulong)stride * height),
            GuestWritable: true,
            DirtyTrackingEnabled: true);
    }

    private static IReadOnlyList<AegisDisplayOutputDefinition> CreateOutputs()
    {
        return
        [
            new AegisDisplayOutputDefinition(
                "scanout0",
                0,
                Enabled: true,
                DefaultWidth,
                DefaultHeight,
                60,
                AegisDisplayScalingMode.Fit,
                "Synthetic EDID later; fixed mode list in Phase 15.")
        ];
    }

    private static AegisHostRenderingPipelinePlan CreateHostRenderingPlan()
    {
        return new AegisHostRenderingPipelinePlan(
            "Direct3D11 texture upload first; Direct3D12 later.",
            "Dirty rectangles copied from guest framebuffer into a dynamic 2D texture.",
            "Windowed swap chain presents on UI render tick; fullscreen uses borderless swap chain first.",
            [
                "Read dirty rectangle list from display device model.",
                "Validate rectangle bounds and pixel format.",
                "Copy dirty rectangles into a host-side staging buffer.",
                "Update host texture subresources.",
                "Render one textured quad into the console surface.",
                "Present with vsync by default and expose uncapped diagnostics mode later."
            ],
            [
                "Keep guest device emulation off the UI thread.",
                "Throttle presents when no dirty rectangles exist.",
                "Coalesce overlapping dirty rectangles before upload.",
                "Drop display frames under pressure rather than blocking vCPU exit handling."
            ],
            [
                "If texture upload fails, pause display updates and keep input/fallback console alive.",
                "If UI thread stalls, record present latency and dirty queue depth.",
                "If framebuffer format is unsupported, fall back to software conversion or serial console."
            ]);
    }

    private static AegisInputCapturePlan CreateInputCapturePlan()
    {
        return new AegisInputCapturePlan(
            CaptureKeyboard: true,
            CaptureMouse: true,
            AegisPointerMode.Absolute,
            HasReleaseShortcut: true,
            ReleaseShortcut: "RightCtrl",
            ClipboardAware: true,
            SafetyRules:
            [
                "Show visible capture state in the console chrome.",
                "Release capture on focus loss.",
                "Never intercept system secure attention outside an explicit Send Ctrl+Alt+Del command.",
                "Clipboard shortcuts route through guest tools policy when guest tools are enabled.",
                "Input injection is ordered and timestamped."
            ]);
    }

    private static AegisFallbackConsolePlan CreateFallbackConsolePlan()
    {
        return new AegisFallbackConsolePlan(
            SerialEnabled: true,
            SerialPort: "COM1",
            TextModeFallback: true,
            ActivationRules:
            [
                "Display device is missing.",
                "Framebuffer has not updated during boot timeout.",
                "Host renderer initialization failed.",
                "Guest is in early boot or debug mode."
            ],
            Diagnostics:
            [
                "display.fallback.serial_enabled",
                "display.fallback.text_mode",
                "display.fallback.no_framebuffer_updates",
                "display.fallback.renderer_failed"
            ]);
    }

    private static IReadOnlyList<string> CreateMultiMonitorResearch()
    {
        return
        [
            "Phase 15 supports one scanout in the executable model.",
            "Plan up to 16 scanouts for a future virtio-gpu style device contract.",
            "Each monitor needs its own EDID, mode list, dirty region queue, and resize state.",
            "Do not expose multi-monitor to guests until single-monitor resize and input mapping are stable."
        ];
    }

    private static IReadOnlyList<string> CreateClipboardConsoleIntegration()
    {
        return
        [
            "Console copy/paste actions should call guest tools clipboard policy when available.",
            "When guest tools are unavailable, paste can optionally inject keystrokes with a visible warning.",
            "Clipboard payloads remain text-only and redacted from logs in this phase.",
            "The display pipeline does not read clipboard content directly."
        ];
    }

    private static IReadOnlyList<string> CreateDisplayDiagnostics()
    {
        return
        [
            "display.framebuffer.created",
            "display.framebuffer.updated",
            "display.framebuffer.no_updates",
            "display.framebuffer.format_unsupported",
            "display.renderer.initialized",
            "display.renderer.upload_failed",
            "display.renderer.present_latency_high",
            "display.resize.requested",
            "display.resize.rejected",
            "display.input.captured",
            "display.input.released",
            "display.input.injected",
            "display.console.fullscreen_entered",
            "display.console.fullscreen_exited",
            "display.fallback.serial_enabled"
        ];
    }

    private static IReadOnlyList<string> CreateUiIntegrationPlan()
    {
        return
        [
            "VM detail page embeds the graphical console with a slim toolbar.",
            "Toolbar includes pause/resume, fullscreen, scaling, release capture, Send Ctrl+Alt+Del, and fallback console tabs.",
            "Console shows capture state and release shortcut.",
            "Scaling menu exposes native, fit, fill, stretch, and integer modes.",
            "Fullscreen uses borderless fullscreen first for reliable focus recovery.",
            "Diagnostics drawer shows resolution, frame rate, dirty rectangles, bytes uploaded, present latency, and fallback state.",
            "Serial/debug console remains available beside the graphical console."
        ];
    }

    private static IReadOnlyList<string> CreateCodingOrder()
    {
        return
        [
            "Add display console models and schema.",
            "Add framebuffer descriptor and bounds checks.",
            "Add dirty rectangle tracker.",
            "Add input event queue.",
            "Add resize request validator.",
            "Add fallback serial console model.",
            "Add display performance metrics.",
            "Add harness smoke tests.",
            "Add Direct3D11 texture upload prototype.",
            "Add WPF/WinUI host control experiment.",
            "Wire framebuffer updates from Linux boot experiment.",
            "Add Windows GOP framebuffer experiment.",
            "Add virtio-gpu 2D command research.",
            "Add fullscreen and capture polish.",
            "Add multi-monitor research only after one scanout is stable."
        ];
    }

    private static IReadOnlyList<string> CreateTestingChecklist()
    {
        return
        [
            "Display schema parses.",
            "Sample display config parses.",
            "Framebuffer size and stride are valid.",
            "Dirty rectangles are recorded.",
            "Dirty rectangles are clipped to framebuffer bounds.",
            "Out-of-bounds dirty rectangles are rejected.",
            "Input events are ordered.",
            "Capture release shortcut is defined.",
            "Resize accepts supported sizes.",
            "Resize rejects unsupported sizes.",
            "Performance metrics track frames and upload bytes.",
            "Fallback serial console is available.",
            "Production app remains isolated from AegisVMCore."
        ];
    }

    private static IReadOnlyList<string> CreateKnownLimitations()
    {
        return
        [
            "No real guest-visible display adapter is wired to VM exits yet.",
            "No Direct3D host renderer is implemented in Phase 15 code.",
            "virtio-gpu is a research target, not an active guest device.",
            "No virgl, Venus, DirectX guest driver, or 3D acceleration is included.",
            "Multi-monitor is documented but disabled.",
            "Clipboard-aware console integration depends on the Phase 13 guest tools layer.",
            "Keyboard/mouse injection is modeled but not connected to a running guest.",
            "No GPU passthrough, stealth behavior, or production backend replacement is included."
        ];
    }

    private static IReadOnlyList<AegisDisplayDiagnostic> RunDiagnostics(
        AegisDisplayConsolePlan plan,
        FramebufferMemory framebuffer,
        DisplayInputQueue inputQueue)
    {
        return
        [
            new AegisDisplayDiagnostic(
                "framebuffer-present",
                plan.Framebuffer.LengthBytes > 0 ? AegisDisplayDiagnosticStatus.Pass : AegisDisplayDiagnosticStatus.Fail,
                $"Framebuffer length is {plan.Framebuffer.LengthBytes} bytes."),
            new AegisDisplayDiagnostic(
                "dirty-tracking-enabled",
                plan.Framebuffer.DirtyTrackingEnabled ? AegisDisplayDiagnosticStatus.Pass : AegisDisplayDiagnosticStatus.Warning,
                plan.Framebuffer.DirtyTrackingEnabled ? "Dirty tracking is enabled." : "Dirty tracking is disabled."),
            new AegisDisplayDiagnostic(
                "input-queue-active",
                inputQueue.Events.Count > 0 ? AegisDisplayDiagnosticStatus.Pass : AegisDisplayDiagnosticStatus.Warning,
                $"Input events queued: {inputQueue.Events.Count}."),
            new AegisDisplayDiagnostic(
                "fallback-console-available",
                plan.FallbackConsole.SerialEnabled ? AegisDisplayDiagnosticStatus.Pass : AegisDisplayDiagnosticStatus.Fail,
                plan.FallbackConsole.SerialEnabled ? "Serial fallback is available." : "Serial fallback is disabled."),
            new AegisDisplayDiagnostic(
                "framebuffer-updated",
                framebuffer.DirtyRectangles.Count > 0 ? AegisDisplayDiagnosticStatus.Pass : AegisDisplayDiagnosticStatus.Warning,
                $"Dirty rectangles: {framebuffer.DirtyRectangles.Count}.")
        ];
    }

    private static AegisDisplayConsoleEvent CreateEvent(string eventName, string severity, IReadOnlyDictionary<string, object?> fields)
    {
        return new AegisDisplayConsoleEvent(DateTimeOffset.UtcNow, "display", eventName, severity, fields);
    }

    private static void Require(JsonElement root, string propertyName, List<string> errors)
    {
        if (!root.TryGetProperty(propertyName, out _))
        {
            errors.Add($"Missing required property: {propertyName}.");
        }
    }
}

public sealed record FramebufferUpdateResult(
    bool Accepted,
    AegisDirtyRectangle Rectangle,
    string Message);

public sealed class FramebufferMemory
{
    private readonly AegisFramebufferDefinition _definition;
    private readonly byte[] _bytes;
    private readonly List<AegisDirtyRectangle> _dirtyRectangles = [];

    public FramebufferMemory(AegisFramebufferDefinition definition)
    {
        if (definition.Width == 0 || definition.Height == 0 || definition.BytesPerPixel == 0)
        {
            throw new ArgumentException("Framebuffer dimensions and bytes-per-pixel must be non-zero.");
        }

        if (definition.StrideBytes < definition.Width * definition.BytesPerPixel)
        {
            throw new ArgumentException("Framebuffer stride is too small for the configured width and format.");
        }

        _definition = definition;
        _bytes = new byte[checked((int)definition.LengthBytes)];
    }

    public IReadOnlyList<AegisDirtyRectangle> DirtyRectangles => _dirtyRectangles;

    public FramebufferUpdateResult FillRectangle(AegisDirtyRectangle rectangle, uint color)
    {
        if (rectangle.Width == 0 || rectangle.Height == 0)
        {
            return new FramebufferUpdateResult(false, rectangle, "Dirty rectangle is empty.");
        }

        if (rectangle.X >= _definition.Width || rectangle.Y >= _definition.Height)
        {
            return new FramebufferUpdateResult(false, rectangle, "Dirty rectangle starts outside the framebuffer.");
        }

        var clippedWidth = Math.Min(rectangle.Width, _definition.Width - rectangle.X);
        var clippedHeight = Math.Min(rectangle.Height, _definition.Height - rectangle.Y);
        var clipped = rectangle with { Width = clippedWidth, Height = clippedHeight };
        var colorBytes = BitConverter.GetBytes(color);

        for (var y = 0U; y < clipped.Height; y++)
        {
            var rowOffset = checked((int)((clipped.Y + y) * _definition.StrideBytes + clipped.X * _definition.BytesPerPixel));
            for (var x = 0U; x < clipped.Width; x++)
            {
                var pixelOffset = checked(rowOffset + (int)(x * _definition.BytesPerPixel));
                Array.Copy(colorBytes, 0, _bytes, pixelOffset, (int)_definition.BytesPerPixel);
            }
        }

        _dirtyRectangles.Add(clipped);
        return new FramebufferUpdateResult(true, clipped, $"Dirty rectangle accepted: {clipped.Width}x{clipped.Height} at {clipped.X},{clipped.Y}.");
    }
}

public sealed class DisplayInputQueue
{
    private readonly List<AegisInputEvent> _events = [];
    private long _sequence;

    public DisplayInputQueue(int capacity)
    {
        if (capacity <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(capacity), "Input queue capacity must be positive.");
        }

        Capacity = capacity;
    }

    public int Capacity { get; }

    public IReadOnlyList<AegisInputEvent> Events => _events;

    public bool Enqueue(AegisInputEventKind kind, IReadOnlyDictionary<string, object?> fields)
    {
        if (_events.Count >= Capacity)
        {
            return false;
        }

        _events.Add(new AegisInputEvent(
            Guid.NewGuid().ToString("n"),
            kind,
            Interlocked.Increment(ref _sequence),
            DateTimeOffset.UtcNow,
            fields));
        return true;
    }
}

public sealed class DisplayResizeController
{
    private readonly uint _minWidth;
    private readonly uint _minHeight;
    private readonly uint _maxWidth;
    private readonly uint _maxHeight;

    public DisplayResizeController(uint minWidth, uint minHeight, uint maxWidth, uint maxHeight)
    {
        _minWidth = minWidth;
        _minHeight = minHeight;
        _maxWidth = maxWidth;
        _maxHeight = maxHeight;
    }

    public AegisScreenResizeDecision Evaluate(AegisScreenResizeRequest request)
    {
        if (request.Policy == AegisDisplayResizePolicy.Disabled)
        {
            return new AegisScreenResizeDecision(request.RequestId, false, "Resize policy is disabled.");
        }

        if (request.Width < _minWidth || request.Height < _minHeight)
        {
            return new AegisScreenResizeDecision(request.RequestId, false, $"Requested size {request.Width}x{request.Height} is below minimum {_minWidth}x{_minHeight}.");
        }

        if (request.Width > _maxWidth || request.Height > _maxHeight)
        {
            return new AegisScreenResizeDecision(request.RequestId, false, $"Requested size {request.Width}x{request.Height} exceeds maximum {_maxWidth}x{_maxHeight}.");
        }

        return new AegisScreenResizeDecision(request.RequestId, true, $"Resize request accepted for {request.Width}x{request.Height}.");
    }
}
