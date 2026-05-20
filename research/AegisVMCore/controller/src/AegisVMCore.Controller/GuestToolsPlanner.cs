using System.Text;
using System.Text.Json;

namespace AegisVMCore.Controller;

public static class GuestToolsPlanner
{
    public static AegisGuestToolsPlan CreateDefaultPlan()
    {
        return new AegisGuestToolsPlan(
            "AegisVMCore Phase 13 guest tools and integration services",
            "aegisvmcore.guestTools.v0",
            CreateAgentPlan(),
            CreateChannelPlan(),
            new AegisGuestHeartbeatPolicy(
                Interval: TimeSpan.FromSeconds(5),
                Timeout: TimeSpan.FromSeconds(20),
                MissedHeartbeatLimit: 3,
                MarkUnresponsiveOnTimeout: true),
            CreateSharedFolders(),
            new AegisClipboardPolicy(
                AegisClipboardMode.Bidirectional,
                TextOnly: true,
                MaxPayloadBytes: 64 * 1024,
                RequireUserGesture: true,
                RedactPayloadsInLogs: true),
            new AegisTimeSyncPolicy(
                Enabled: true,
                MaxAllowedSkew: TimeSpan.FromSeconds(2),
                StepOnBoot: true,
                SlewDuringRuntime: true),
            CreatePowerCommands(),
            CreateGuestInfoReporting(),
            CreateProtocolRules(),
            CreateSecurityBoundary(),
            CreateUiIntegrationPlan(),
            CreateDiagnostics(),
            CreateKnownLimitations());
    }

    public static AegisGuestToolsSmokeResult RunSmokeTests()
    {
        var plan = CreateDefaultPlan();
        var sequencer = new GuestToolsMessageSequencer();
        var monitor = new GuestToolsHeartbeatMonitor();
        var messages = new List<AegisGuestToolsProtocolMessage>();
        var decisions = new List<AegisGuestToolsPolicyDecision>();
        var tests = new List<AegisGuestToolsTestResult>();
        var events = new List<AegisGuestToolsEvent>();

        messages.Add(sequencer.Create(
            AegisGuestToolsMessageKind.Hello,
            AegisGuestToolsDirection.GuestToHost,
            new Dictionary<string, object?>
            {
                ["agent"] = plan.Agent.AgentName,
                ["version"] = plan.Agent.Version,
                ["channel"] = plan.Channel.Channel.ToString()
            }));

        var heartbeat = new AegisGuestHeartbeat(
            messages[0].MessageId,
            GuestMonotonicTimeMs: 12050,
            plan.Agent.Version,
            DateTimeOffset.UtcNow);
        messages.Add(sequencer.Create(
            AegisGuestToolsMessageKind.Heartbeat,
            AegisGuestToolsDirection.GuestToHost,
            new Dictionary<string, object?>
            {
                ["guestMonotonicTimeMs"] = heartbeat.GuestMonotonicTimeMs,
                ["agentVersion"] = heartbeat.AgentVersion
            }));

        var guestInfo = new AegisGuestInfo(
            "linux",
            "Tiny Linux Lab",
            "6.x-research",
            "aegis-linux-lab",
            "10.42.0.100",
            "tiny-linux",
            new Dictionary<string, string>
            {
                ["phase"] = "13",
                ["agentTransport"] = "virtio-serial"
            });
        messages.Add(sequencer.Create(
            AegisGuestToolsMessageKind.GuestInfo,
            AegisGuestToolsDirection.GuestToHost,
            new Dictionary<string, object?>
            {
                ["osFamily"] = guestInfo.OsFamily,
                ["osName"] = guestInfo.OsName,
                ["hostname"] = guestInfo.Hostname,
                ["primaryIpAddress"] = guestInfo.PrimaryIpAddress
            }));

        messages.Add(sequencer.Create(
            AegisGuestToolsMessageKind.TimeSyncRequest,
            AegisGuestToolsDirection.HostToGuest,
            new Dictionary<string, object?>
            {
                ["hostUtc"] = DateTimeOffset.UtcNow,
                ["maxAllowedSkewMs"] = plan.TimeSync.MaxAllowedSkew.TotalMilliseconds
            }));

        messages.Add(sequencer.Create(
            AegisGuestToolsMessageKind.Shutdown,
            AegisGuestToolsDirection.HostToGuest,
            new Dictionary<string, object?>
            {
                ["command"] = AegisGuestPowerCommandKind.Shutdown.ToString(),
                ["timeoutSeconds"] = 30
            }));

        messages.Add(sequencer.Create(
            AegisGuestToolsMessageKind.Ack,
            AegisGuestToolsDirection.GuestToHost,
            new Dictionary<string, object?>
            {
                ["ackedKind"] = AegisGuestToolsMessageKind.Shutdown.ToString(),
                ["result"] = "accepted"
            }));

        tests.Add(new AegisGuestToolsTestResult(
            "message-sequence-is-monotonic",
            messages.Select(message => message.Sequence).SequenceEqual(Enumerable.Range(1, messages.Count).Select(value => (long)value)),
            $"Generated {messages.Count} ordered messages."));

        tests.Add(new AegisGuestToolsTestResult(
            "heartbeat-is-healthy",
            monitor.IsHealthy(heartbeat, plan.Heartbeat, DateTimeOffset.UtcNow),
            $"Heartbeat timeout is {plan.Heartbeat.Timeout.TotalSeconds:N0} seconds."));

        tests.Add(new AegisGuestToolsTestResult(
            "guest-info-reports-os-and-ip",
            !string.IsNullOrWhiteSpace(guestInfo.OsFamily) && !string.IsNullOrWhiteSpace(guestInfo.PrimaryIpAddress),
            $"{guestInfo.OsFamily} {guestInfo.PrimaryIpAddress}"));

        tests.Add(new AegisGuestToolsTestResult(
            "graceful-shutdown-acknowledged",
            messages.Any(message => message.Kind == AegisGuestToolsMessageKind.Ack &&
                                    message.Payload.TryGetValue("ackedKind", out var value) &&
                                    string.Equals(Convert.ToString(value), AegisGuestToolsMessageKind.Shutdown.ToString(), StringComparison.Ordinal)),
            "Guest acknowledged shutdown command."));

        var sharedFolder = plan.SharedFolders[0];
        var allowedRead = GuestToolsSecurityPolicy.ValidateSharedFolderPath(sharedFolder, "reports/notes.txt");
        var traversal = GuestToolsSecurityPolicy.ValidateSharedFolderPath(sharedFolder, "..\\secret.txt");
        decisions.Add(allowedRead);
        decisions.Add(traversal);

        tests.Add(new AegisGuestToolsTestResult(
            "shared-folder-valid-path-allowed",
            allowedRead.Result == AegisGuestToolsPolicyResult.Allowed,
            allowedRead.Detail));
        tests.Add(new AegisGuestToolsTestResult(
            "shared-folder-traversal-rejected",
            traversal.Result == AegisGuestToolsPolicyResult.Rejected,
            traversal.Detail));

        var clipboardAllowed = GuestToolsSecurityPolicy.ValidateClipboard(plan.Clipboard, "hello from host", isText: true, hasUserGesture: true);
        var clipboardTooLarge = GuestToolsSecurityPolicy.ValidateClipboard(plan.Clipboard, new string('x', plan.Clipboard.MaxPayloadBytes + 1), isText: true, hasUserGesture: true);
        var clipboardNoGesture = GuestToolsSecurityPolicy.ValidateClipboard(plan.Clipboard, "silent clipboard", isText: true, hasUserGesture: false);
        decisions.Add(clipboardAllowed);
        decisions.Add(clipboardTooLarge);
        decisions.Add(clipboardNoGesture);

        tests.Add(new AegisGuestToolsTestResult(
            "clipboard-text-allowed",
            clipboardAllowed.Result == AegisGuestToolsPolicyResult.Allowed,
            clipboardAllowed.Detail));
        tests.Add(new AegisGuestToolsTestResult(
            "clipboard-size-limit-enforced",
            clipboardTooLarge.Result == AegisGuestToolsPolicyResult.Rejected,
            clipboardTooLarge.Detail));
        tests.Add(new AegisGuestToolsTestResult(
            "clipboard-user-gesture-required",
            clipboardNoGesture.Result == AegisGuestToolsPolicyResult.Rejected,
            clipboardNoGesture.Detail));

        events.Add(CreateEvent("guest_tools.agent.hello", "info", new Dictionary<string, object?>
        {
            ["agent"] = plan.Agent.AgentName,
            ["version"] = plan.Agent.Version
        }));
        events.Add(CreateEvent("guest_tools.heartbeat.received", "debug", new Dictionary<string, object?>
        {
            ["timeoutSeconds"] = plan.Heartbeat.Timeout.TotalSeconds,
            ["healthy"] = monitor.IsHealthy(heartbeat, plan.Heartbeat, DateTimeOffset.UtcNow)
        }));
        events.Add(CreateEvent("guest_tools.guest_info.updated", "info", new Dictionary<string, object?>
        {
            ["osFamily"] = guestInfo.OsFamily,
            ["primaryIpAddress"] = guestInfo.PrimaryIpAddress
        }));
        events.Add(CreateEvent("guest_tools.power.shutdown_requested", "info", new Dictionary<string, object?>
        {
            ["requiresAck"] = true,
            ["timeoutSeconds"] = 30
        }));

        return new AegisGuestToolsSmokeResult(
            "AegisVMCore Phase 13 guest tools smoke",
            plan,
            messages,
            decisions,
            tests,
            events);
    }

    public static AegisGuestToolsEvent CreateSampleEvent()
    {
        return CreateEvent("guest_tools.heartbeat.received", "info", new Dictionary<string, object?>
        {
            ["vmId"] = "vm.linux-lab",
            ["agent"] = "aegis-guest-agent-linux",
            ["phase"] = "phase-13-harness"
        });
    }

    public static AegisGuestToolsConfigValidation ValidateConfigFile(string configPath)
    {
        var errors = new List<string>();
        if (!File.Exists(configPath))
        {
            return new AegisGuestToolsConfigValidation(configPath, false, ["Config file does not exist."]);
        }

        try
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(configPath));
            var root = doc.RootElement;
            Require(root, "schemaVersion", errors);
            Require(root, "vmId", errors);
            Require(root, "agent", errors);
            Require(root, "channel", errors);
            Require(root, "heartbeat", errors);
            Require(root, "sharedFolders", errors);
            Require(root, "clipboard", errors);
            Require(root, "timeSync", errors);
            Require(root, "powerCommands", errors);
            Require(root, "security", errors);

            if (root.TryGetProperty("schemaVersion", out var schema) &&
                schema.GetString() != "aegisvmcore.guestTools.v0")
            {
                errors.Add("schemaVersion must be aegisvmcore.guestTools.v0.");
            }
        }
        catch (Exception ex)
        {
            errors.Add(ex.Message);
        }

        return new AegisGuestToolsConfigValidation(configPath, errors.Count == 0, errors);
    }

    private static AegisGuestToolsAgentPlan CreateAgentPlan()
    {
        return new AegisGuestToolsAgentPlan(
            "aegis-guest-agent-linux",
            "0.1.0-research",
            [
                "tiny Linux initramfs guest",
                "Ubuntu-family Linux guest later",
                "Windows guest tools are research-only and out of Phase 13 scope"
            ],
            [
                AegisGuestToolsFeature.Heartbeat,
                AegisGuestToolsFeature.GuestInfo,
                AegisGuestToolsFeature.TimeSync,
                AegisGuestToolsFeature.GracefulPower,
                AegisGuestToolsFeature.ClipboardText,
                AegisGuestToolsFeature.SharedFolders,
                AegisGuestToolsFeature.GuestIpDetection,
                AegisGuestToolsFeature.OsDetection,
                AegisGuestToolsFeature.ScreenResizeResearch,
                AegisGuestToolsFeature.DragDropResearch
            ],
            "Guest-installed system service, never host-installed by the AegisVMCore harness.",
            [
                "Package a small Linux service binary after the virtual channel exists.",
                "Install only when the user opts into guest tools for a test VM.",
                "Run as a restricted guest user where possible.",
                "Expose only explicitly enabled features from the guest config.",
                "Write guest logs to the guest journal and host-side structured event stream."
            ]);
    }

    private static AegisGuestToolsChannelPlan CreateChannelPlan()
    {
        return new AegisGuestToolsChannelPlan(
            "guest-tools.virtio-serial0",
            AegisGuestToolsChannel.VirtioSerial,
            "/dev/virtio-ports/com.aegis.vm.guest_tools.0",
            "runtime/{vmId}/guest-tools/agent.sock",
            128,
            RequiresEncryption: false,
            [
                "Channel must not exist unless guest tools are enabled per VM.",
                "The host endpoint is scoped to the VM runtime folder.",
                "Every message must include messageId, kind, direction, sequence, and timestampUtc.",
                "If the channel stalls, mark guest tools unavailable but keep the VM running.",
                "Future vsock/shared-memory channels must implement the same envelope."
            ]);
    }

    private static IReadOnlyList<AegisSharedFolderDefinition> CreateSharedFolders()
    {
        return
        [
            new AegisSharedFolderDefinition(
                "aegis-share",
                "experiments/guest-tools/shared",
                "/mnt/aegis-share",
                AegisSharedFolderPermission.ReadOnly,
                Enabled: true,
                ReadOnlyByDefault: true,
                MaxTransferBytes: 64L * 1024L * 1024L,
                DeniedNamePatterns:
                [
                    "..",
                    ".ssh",
                    "AppData",
                    "Windows",
                    "System32"
                ])
        ];
    }

    private static IReadOnlyList<AegisGuestPowerCommandPlan> CreatePowerCommands()
    {
        return
        [
            new AegisGuestPowerCommandPlan(
                AegisGuestPowerCommandKind.Shutdown,
                "systemctl poweroff or /sbin/poweroff",
                TimeSpan.FromSeconds(30),
                RequiresAck: true,
                [
                    "If no ack arrives, keep the VM running and surface a warning.",
                    "Do not force power off from guest tools; forced stop belongs to VM lifecycle controls.",
                    "Log the request, ack, timeout, and final observed VM state."
                ]),
            new AegisGuestPowerCommandPlan(
                AegisGuestPowerCommandKind.Reboot,
                "systemctl reboot or /sbin/reboot",
                TimeSpan.FromSeconds(45),
                RequiresAck: true,
                [
                    "If no ack arrives, keep the VM running and surface a warning.",
                    "Track reboot start and first heartbeat after reboot.",
                    "Do not treat heartbeat loss during reboot as a crash until the reboot grace window expires."
                ])
        ];
    }

    private static IReadOnlyList<string> CreateGuestInfoReporting()
    {
        return
        [
            "Guest OS family, distribution ID, kernel version, hostname, primary IP, agent version, and uptime.",
            "Network data comes from guest-reported interfaces plus host networking observations.",
            "Screen resize support remains a research hint until a display device and guest graphics path exist.",
            "Guest information is advisory; host lifecycle state remains authoritative."
        ];
    }

    private static IReadOnlyList<string> CreateProtocolRules()
    {
        return
        [
            "Guest sends Hello before any feature messages are trusted.",
            "Each message has a monotonically increasing per-channel sequence number.",
            "Host commands require Ack or Error responses with the original command kind.",
            "Large payloads are never embedded in control messages; file transfer uses chunk descriptors.",
            "Clipboard payloads are text-only in Phase 13 and are redacted from logs.",
            "Unknown message kinds are ignored with a warning event instead of closing the VM."
        ];
    }

    private static AegisGuestToolsSecurityBoundary CreateSecurityBoundary()
    {
        return new AegisGuestToolsSecurityBoundary(
            RequiresExplicitPerVmEnablement: true,
            TrustRules:
            [
                "The guest agent is not trusted as host code.",
                "The host can request actions, but every guest response is validated as untrusted input.",
                "Guest tools failure must never crash or stop the VM.",
                "Guest tools must be disabled by default for untrusted lab VMs."
            ],
            PathRules:
            [
                "Shared folders are opt-in and scoped to explicit host paths.",
                "Reject absolute guest transfer paths and any traversal segment.",
                "Reject denied names before translating guest paths to host paths.",
                "Default shared folders to read-only until write semantics are audited."
            ],
            ClipboardRules:
            [
                "Clipboard sync is text-only in Phase 13.",
                "Clipboard sync requires visible UI enablement and a user gesture.",
                "Payload size is capped and payload content is not logged.",
                "Binary drag/drop is research-only until file transfer policy is complete."
            ],
            LoggingRules:
            [
                "Log metadata, command names, sizes, and decisions.",
                "Do not log clipboard payloads, file contents, or guest secrets.",
                "Correlate guest tools events with VM runtime ID and channel sequence.",
                "Surface policy rejections as warnings, not crashes."
            ]);
    }

    private static IReadOnlyList<string> CreateUiIntegrationPlan()
    {
        return
        [
            "VM detail page shows guest tools status: unavailable, starting, healthy, degraded, or timed out.",
            "Dashboard card shows guest IP and OS only when reported by the agent.",
            "Console toolbar includes graceful shutdown and reboot commands when the agent is healthy.",
            "Settings page exposes per-VM toggles for clipboard, shared folders, time sync, and heartbeat.",
            "Shared folder table shows host path, guest mount point, permission, last transfer, and policy warnings.",
            "Event timeline includes heartbeat loss, guest info updates, clipboard decisions, folder transfers, and power command acks.",
            "Advanced diagnostics page shows raw guest tools messages with payload redaction."
        ];
    }

    private static IReadOnlyList<string> CreateDiagnostics()
    {
        return
        [
            "guest_tools.channel.unavailable",
            "guest_tools.agent.hello",
            "guest_tools.heartbeat.received",
            "guest_tools.heartbeat.timeout",
            "guest_tools.guest_info.updated",
            "guest_tools.time_sync.requested",
            "guest_tools.time_sync.skew_too_large",
            "guest_tools.clipboard.blocked",
            "guest_tools.clipboard.synced",
            "guest_tools.shared_folder.path_rejected",
            "guest_tools.shared_folder.transfer_failed",
            "guest_tools.power.shutdown_requested",
            "guest_tools.power.reboot_requested",
            "guest_tools.command.ack",
            "guest_tools.command.error"
        ];
    }

    private static IReadOnlyList<string> CreateKnownLimitations()
    {
        return
        [
            "No guest package or system service is installed by Phase 13.",
            "The virtio-serial channel is modeled but not wired to real guest VM exits yet.",
            "Shared folders are a policy and protocol design, not a mounted filesystem implementation.",
            "Clipboard sync is text-only and modeled by smoke tests.",
            "Screen resize and drag/drop remain research notes until the display stack exists.",
            "Windows guest tools are intentionally deferred."
        ];
    }

    private static AegisGuestToolsEvent CreateEvent(string eventName, string severity, IReadOnlyDictionary<string, object?> fields)
    {
        return new AegisGuestToolsEvent(DateTimeOffset.UtcNow, "guest_tools", eventName, severity, fields);
    }

    private static void Require(JsonElement root, string propertyName, List<string> errors)
    {
        if (!root.TryGetProperty(propertyName, out _))
        {
            errors.Add($"Missing required property: {propertyName}.");
        }
    }
}

public sealed class GuestToolsMessageSequencer
{
    private long _sequence;

    public AegisGuestToolsProtocolMessage Create(
        AegisGuestToolsMessageKind kind,
        AegisGuestToolsDirection direction,
        IReadOnlyDictionary<string, object?> payload)
    {
        return new AegisGuestToolsProtocolMessage(
            Guid.NewGuid().ToString("n"),
            kind,
            direction,
            Interlocked.Increment(ref _sequence),
            DateTimeOffset.UtcNow,
            payload);
    }
}

public sealed class GuestToolsHeartbeatMonitor
{
    public bool IsHealthy(AegisGuestHeartbeat heartbeat, AegisGuestHeartbeatPolicy policy, DateTimeOffset nowUtc)
    {
        return nowUtc - heartbeat.HostReceivedUtc <= policy.Timeout;
    }
}

public static class GuestToolsSecurityPolicy
{
    public static AegisGuestToolsPolicyDecision ValidateSharedFolderPath(AegisSharedFolderDefinition folder, string guestRelativePath)
    {
        if (!folder.Enabled || folder.Permission == AegisSharedFolderPermission.Disabled)
        {
            return Reject("shared-folder-path", "Shared folder is disabled.");
        }

        if (string.IsNullOrWhiteSpace(guestRelativePath))
        {
            return Reject("shared-folder-path", "Guest path is empty.");
        }

        if (Path.IsPathFullyQualified(guestRelativePath) ||
            guestRelativePath.StartsWith("/", StringComparison.Ordinal) ||
            guestRelativePath.StartsWith("\\", StringComparison.Ordinal))
        {
            return Reject("shared-folder-path", "Guest path must be relative.");
        }

        var segments = guestRelativePath
            .Replace('\\', '/')
            .Split('/', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        if (segments.Any(segment => segment == "." || segment == ".."))
        {
            return Reject("shared-folder-path", "Guest path contains traversal segments.");
        }

        if (segments.Any(segment => folder.DeniedNamePatterns.Any(pattern => string.Equals(segment, pattern, StringComparison.OrdinalIgnoreCase))))
        {
            return Reject("shared-folder-path", "Guest path contains a denied name.");
        }

        return Allow("shared-folder-path", $"Guest path {guestRelativePath} is inside shared folder {folder.Id}.");
    }

    public static AegisGuestToolsPolicyDecision ValidateClipboard(AegisClipboardPolicy policy, string payload, bool isText, bool hasUserGesture)
    {
        if (policy.Mode == AegisClipboardMode.Disabled)
        {
            return Reject("clipboard", "Clipboard sync is disabled.");
        }

        if (policy.RequireUserGesture && !hasUserGesture)
        {
            return Reject("clipboard", "Clipboard sync requires a user gesture.");
        }

        if (policy.TextOnly && !isText)
        {
            return Reject("clipboard", "Binary clipboard payloads are blocked.");
        }

        var byteCount = Encoding.UTF8.GetByteCount(payload);
        if (byteCount > policy.MaxPayloadBytes)
        {
            return Reject("clipboard", $"Clipboard payload is {byteCount} bytes; limit is {policy.MaxPayloadBytes} bytes.");
        }

        return Allow("clipboard", $"Clipboard payload accepted with {byteCount} bytes.");
    }

    private static AegisGuestToolsPolicyDecision Allow(string name, string detail)
    {
        return new AegisGuestToolsPolicyDecision(name, AegisGuestToolsPolicyResult.Allowed, detail);
    }

    private static AegisGuestToolsPolicyDecision Reject(string name, string detail)
    {
        return new AegisGuestToolsPolicyDecision(name, AegisGuestToolsPolicyResult.Rejected, detail);
    }
}
