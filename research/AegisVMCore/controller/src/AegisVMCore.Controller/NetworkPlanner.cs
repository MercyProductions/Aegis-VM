namespace AegisVMCore.Controller;

public static class NetworkPlanner
{
    public static AegisNetworkPlan CreateDefaultPlan()
    {
        return new AegisNetworkPlan(
            "AegisVMCore Phase 12 basic networking",
            "aegisvmcore.network.v0",
            AegisNetworkMode.Nat,
            CreateNics(),
            CreateNetworks(),
            CreateNatPlan(),
            CreateHostOnlyPlan(),
            CreateIsolatedPlan(),
            CreateDhcpPlan(),
            CreateDnsPlan(),
            CreatePortForwards(),
            CreatePacketQueueRules(),
            CreateDiagnostics(),
            CreateUiSettingsPlan(),
            CreateKnownLimitations());
    }

    public static AegisNetworkSmokeResult RunSmokeTests()
    {
        var plan = CreateDefaultPlan();
        var queue = new VirtualPacketQueue(capacity: 4);
        var packetResults = new List<AegisPacketResult>();
        var events = new List<AegisNetworkEvent>();
        var tests = new List<AegisNetworkTestResult>();
        var healthChecks = new List<AegisNetworkHealthCheck>();

        var discover = CreatePacket(AegisPacketDirection.GuestToHost, AegisPacketProtocol.Dhcp, "00:16:3E:12:00:01", "ff:ff:ff:ff:ff:ff", 342);
        var offer = CreatePacket(AegisPacketDirection.HostToGuest, AegisPacketProtocol.Dhcp, "10.42.0.1", "10.42.0.100", 342);
        var dns = CreatePacket(AegisPacketDirection.GuestToHost, AegisPacketProtocol.Dns, "10.42.0.100:53000", "10.42.0.1:53", 96);
        var tcp = CreatePacket(AegisPacketDirection.GuestToHost, AegisPacketProtocol.Tcp, "10.42.0.100:42312", "93.184.216.34:80", 74);

        packetResults.Add(queue.Enqueue(discover));
        packetResults.Add(queue.Enqueue(offer));
        packetResults.Add(queue.Enqueue(dns));
        packetResults.Add(queue.Enqueue(tcp));
        var overflow = queue.Enqueue(CreatePacket(AegisPacketDirection.GuestToHost, AegisPacketProtocol.Icmp, "10.42.0.100", "1.1.1.1", 84));
        packetResults.Add(overflow);

        tests.Add(new AegisNetworkTestResult(
            "packet-queue-capacity-enforced",
            overflow.Status == AegisPacketStatus.Dropped,
            overflow.Message));

        var delivered = new List<AegisPacketDescriptor>();
        while (queue.TryDequeue(out var packet))
        {
            delivered.Add(packet);
            events.Add(CreatePacketEvent("network.packet.delivered", "debug", packet));
        }

        tests.Add(new AegisNetworkTestResult(
            "packet-queue-delivers-in-order",
            delivered.Select(packet => packet.PacketId).SequenceEqual([discover.PacketId, offer.PacketId, dns.PacketId, tcp.PacketId]),
            $"Delivered {delivered.Count} packets."));

        tests.Add(new AegisNetworkTestResult(
            "dhcp-offer-modeled",
            delivered.Any(packet => packet.Protocol == AegisPacketProtocol.Dhcp && packet.Direction == AegisPacketDirection.HostToGuest),
            "DHCP discover/offer path is represented."));

        var natResult = NetworkPolicy.EvaluateEgress(AegisNetworkMode.Nat, "93.184.216.34:80");
        tests.Add(new AegisNetworkTestResult(
            "nat-egress-allowed",
            natResult.Status == AegisPacketStatus.Delivered,
            natResult.Message));

        var isolatedResult = NetworkPolicy.EvaluateEgress(AegisNetworkMode.IsolatedLab, "93.184.216.34:80");
        tests.Add(new AegisNetworkTestResult(
            "isolated-egress-blocked",
            isolatedResult.Status == AegisPacketStatus.Rejected,
            isolatedResult.Message));

        var duplicateForwards = PortForwardValidator.FindConflicts(plan.PortForwards).ToArray();
        tests.Add(new AegisNetworkTestResult(
            "port-forward-rules-have-no-conflicts",
            duplicateForwards.Length == 0,
            duplicateForwards.Length == 0 ? "No host port conflicts detected." : string.Join("; ", duplicateForwards)));

        healthChecks.AddRange(RunHealthChecks(plan));
        events.Add(CreateEvent("network.health.completed", "info", new Dictionary<string, object?>
        {
            ["checks"] = healthChecks.Count,
            ["warnings"] = healthChecks.Count(check => check.Status == AegisNetworkHealthStatus.Warning),
            ["failures"] = healthChecks.Count(check => check.Status == AegisNetworkHealthStatus.Fail)
        }));

        return new AegisNetworkSmokeResult(
            "AegisVMCore Phase 12 network smoke",
            plan,
            packetResults,
            healthChecks,
            tests,
            events);
    }

    public static AegisNetworkEvent CreateSampleEvent()
    {
        return CreateEvent("network.packet.queued", "info", new Dictionary<string, object?>
        {
            ["nicId"] = "net0",
            ["mode"] = AegisNetworkMode.Nat.ToString(),
            ["protocol"] = AegisPacketProtocol.Dhcp.ToString(),
            ["phase"] = "phase-12-harness"
        });
    }

    private static IReadOnlyList<AegisVirtualNicDefinition> CreateNics()
    {
        return
        [
            new AegisVirtualNicDefinition(
                "net0",
                AegisVirtualNicModel.VirtioNet,
                AegisNetworkMode.Nat,
                "02:AE:12:00:00:01",
                1500,
                256,
                DhcpEnabled: true,
                DnsForwardingEnabled: true,
                TrafficLoggingEnabled: true)
        ];
    }

    private static IReadOnlyList<AegisNetworkRange> CreateNetworks()
    {
        return
        [
            new AegisNetworkRange("nat.default", AegisNetworkMode.Nat, "10.42.0.0/24", "10.42.0.1", "10.42.0.100", "10.42.0.200", AllowsInternetEgress: true),
            new AegisNetworkRange("hostonly.default", AegisNetworkMode.HostOnly, "10.43.0.0/24", "10.43.0.1", "10.43.0.100", "10.43.0.200", AllowsInternetEgress: false),
            new AegisNetworkRange("lab.default", AegisNetworkMode.IsolatedLab, "10.44.0.0/24", "10.44.0.1", "10.44.0.100", "10.44.0.200", AllowsInternetEgress: false)
        ];
    }

    private static AegisNatAdapterPlan CreateNatPlan()
    {
        return new AegisNatAdapterPlan(
            "nat.default",
            "Explicit host adapter selection later; no automatic mutation of Windows networking in Phase 12.",
            "10.42.0.0/24",
            "Guest private IPv4 translated through a usermode NAT adapter or future service.",
            [
                "NAT must be opt-in per VM.",
                "No promiscuous host capture.",
                "Outbound traffic is logged by flow summary, not by payload by default.",
                "Inbound traffic requires explicit port forwarding rules."
            ]);
    }

    private static AegisHostOnlyAdapterPlan CreateHostOnlyPlan()
    {
        return new AegisHostOnlyAdapterPlan(
            "hostonly.default",
            "10.43.0.1",
            "10.43.0.0/24",
            InternetEgressAllowed: false,
            [
                "Host-only mode permits guest-to-host and host-to-guest lab traffic.",
                "No internet egress.",
                "No LAN bridge.",
                "Host services must be explicit in diagnostics and UI."
            ]);
    }

    private static AegisIsolatedNetworkPlan CreateIsolatedPlan()
    {
        return new AegisIsolatedNetworkPlan(
            "lab.default",
            "10.44.0.0/24",
            CrossVmAllowed: true,
            HostServicesAllowed: false,
            [
                "No host network access.",
                "No internet egress.",
                "Only VMs attached to the same lab network can communicate.",
                "Use for malware labs, destructive tests, and repeatable integration tests."
            ]);
    }

    private static AegisDhcpPlan CreateDhcpPlan()
    {
        return new AegisDhcpPlan(
            Enabled: true,
            ServerAddress: "10.42.0.1",
            LeaseRangeStart: "10.42.0.100",
            LeaseRangeEnd: "10.42.0.200",
            LeaseDuration: TimeSpan.FromHours(12),
            Options:
            [
                "router=10.42.0.1 for NAT mode",
                "dns=10.42.0.1 when DNS forwarding is enabled",
                "domain=aegis.local",
                "mtu=1500"
            ]);
    }

    private static AegisDnsForwardingPlan CreateDnsPlan()
    {
        return new AegisDnsForwardingPlan(
            Enabled: true,
            GuestResolverAddress: "10.42.0.1",
            UpstreamPolicy:
            [
                "Use host resolver by default.",
                "Allow explicit upstream override later.",
                "Cache only positive responses in future implementation."
            ],
            BlockRules:
            [
                "Block forwarding in isolated lab mode.",
                "Log NXDOMAIN and timeout summaries.",
                "Do not log full DNS payloads unless verbose diagnostics are enabled."
            ]);
    }

    private static IReadOnlyList<AegisPortForwardRule> CreatePortForwards()
    {
        return
        [
            new AegisPortForwardRule("ssh-dev", AegisPortForwardProtocol.Tcp, "127.0.0.1", 2222, "10.42.0.100", 22, Enabled: false, "Optional SSH access to Linux guest."),
            new AegisPortForwardRule("http-dev", AegisPortForwardProtocol.Tcp, "127.0.0.1", 8080, "10.42.0.100", 80, Enabled: false, "Optional web service test.")
        ];
    }

    private static IReadOnlyList<string> CreatePacketQueueRules()
    {
        return
        [
            "Start with one TX queue and one RX queue per virtual NIC.",
            "Every packet gets an ID, direction, protocol, source, destination, byte length, timestamp, and delivery result.",
            "Drop on queue overflow with a structured diagnostic.",
            "Do not inspect payloads by default; log headers and flow summaries.",
            "Multi-queue and offload support wait until single-queue behavior is predictable."
        ];
    }

    private static IReadOnlyList<string> CreateDiagnostics()
    {
        return
        [
            "network.nic.missing",
            "network.nic.queue_full",
            "network.packet.dropped",
            "network.dhcp.timeout",
            "network.dns.timeout",
            "network.nat.unavailable",
            "network.hostonly.unavailable",
            "network.isolated.egress_blocked",
            "network.port_forward.conflict",
            "network.port_forward.bind_failed",
            "network.adapter.permission_denied",
            "network.connection.reset"
        ];
    }

    private static IReadOnlyList<string> CreateUiSettingsPlan()
    {
        return
        [
            "Per-VM network mode selector: NAT, host-only, isolated lab.",
            "Virtual NIC model selector, initially virtio-net research only.",
            "MAC address field with regenerate button.",
            "DHCP toggle and visible lease range.",
            "DNS forwarding toggle and upstream policy summary.",
            "Port forwarding table with protocol, host port, guest IP, guest port, enabled flag.",
            "Traffic logging level: off, flow summary, verbose lab diagnostics.",
            "Health panel for DHCP, DNS, NAT, port binding, and queue drops."
        ];
    }

    private static IReadOnlyList<string> CreateKnownLimitations()
    {
        return
        [
            "No Windows host networking changes are made by Phase 12 harness commands.",
            "No real packet driver, TAP adapter, WFP callout, or Hyper-V switch integration exists yet.",
            "NAT, DHCP, DNS, and port forwarding are design models and smoke-test simulations.",
            "Virtio-net is the preferred research target, but no guest-visible virtqueue implementation is wired yet.",
            "No advanced Windows guest support, GPU passthrough, production integration, or stealth behavior is included."
        ];
    }

    private static IReadOnlyList<AegisNetworkHealthCheck> RunHealthChecks(AegisNetworkPlan plan)
    {
        var checks = new List<AegisNetworkHealthCheck>();
        checks.Add(new AegisNetworkHealthCheck(
            "nic-present",
            plan.Nics.Count > 0 ? AegisNetworkHealthStatus.Pass : AegisNetworkHealthStatus.Fail,
            plan.Nics.Count > 0 ? "At least one virtual NIC is configured." : "No virtual NIC is configured."));
        checks.Add(new AegisNetworkHealthCheck(
            "dhcp-configured",
            plan.Dhcp.Enabled ? AegisNetworkHealthStatus.Pass : AegisNetworkHealthStatus.Warning,
            plan.Dhcp.Enabled ? $"DHCP range {plan.Dhcp.LeaseRangeStart}-{plan.Dhcp.LeaseRangeEnd}." : "DHCP is disabled."));
        checks.Add(new AegisNetworkHealthCheck(
            "dns-forwarding-policy",
            plan.Dns.Enabled ? AegisNetworkHealthStatus.Pass : AegisNetworkHealthStatus.Warning,
            plan.Dns.Enabled ? "DNS forwarding is modeled for NAT mode." : "DNS forwarding is disabled."));
        checks.Add(new AegisNetworkHealthCheck(
            "port-forward-conflicts",
            PortForwardValidator.FindConflicts(plan.PortForwards).Any() ? AegisNetworkHealthStatus.Fail : AegisNetworkHealthStatus.Pass,
            "Port forward host bindings are unique."));
        checks.Add(new AegisNetworkHealthCheck(
            "isolated-egress-policy",
            plan.Networks.Single(network => network.Mode == AegisNetworkMode.IsolatedLab).AllowsInternetEgress
                ? AegisNetworkHealthStatus.Fail
                : AegisNetworkHealthStatus.Pass,
            "Isolated lab network blocks internet egress."));
        return checks;
    }

    private static AegisPacketDescriptor CreatePacket(AegisPacketDirection direction, AegisPacketProtocol protocol, string source, string destination, int byteLength)
    {
        return new AegisPacketDescriptor(
            Guid.NewGuid().ToString("n"),
            direction,
            protocol,
            source,
            destination,
            byteLength,
            DateTimeOffset.UtcNow);
    }

    private static AegisNetworkEvent CreatePacketEvent(string eventName, string severity, AegisPacketDescriptor packet)
    {
        return CreateEvent(eventName, severity, new Dictionary<string, object?>
        {
            ["packetId"] = packet.PacketId,
            ["direction"] = packet.Direction.ToString(),
            ["protocol"] = packet.Protocol.ToString(),
            ["source"] = packet.Source,
            ["destination"] = packet.Destination,
            ["bytes"] = packet.ByteLength
        });
    }

    private static AegisNetworkEvent CreateEvent(string eventName, string severity, IReadOnlyDictionary<string, object?> fields)
    {
        return new AegisNetworkEvent(DateTimeOffset.UtcNow, "network", eventName, severity, fields);
    }
}

public sealed class VirtualPacketQueue
{
    private readonly Queue<AegisPacketDescriptor> _packets = new();

    public VirtualPacketQueue(int capacity)
    {
        if (capacity <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(capacity), "Queue capacity must be positive.");
        }

        Capacity = capacity;
    }

    public int Capacity { get; }

    public int Count => _packets.Count;

    public AegisPacketResult Enqueue(AegisPacketDescriptor packet)
    {
        if (_packets.Count >= Capacity)
        {
            return new AegisPacketResult(packet.PacketId, AegisPacketStatus.Dropped, "Packet queue is full.");
        }

        _packets.Enqueue(packet);
        return new AegisPacketResult(packet.PacketId, AegisPacketStatus.Queued, "Packet queued.");
    }

    public bool TryDequeue(out AegisPacketDescriptor packet)
    {
        if (_packets.Count == 0)
        {
            packet = default!;
            return false;
        }

        packet = _packets.Dequeue();
        return true;
    }
}

public static class NetworkPolicy
{
    public static AegisPacketResult EvaluateEgress(AegisNetworkMode mode, string destination)
    {
        var packetId = Guid.NewGuid().ToString("n");
        return mode switch
        {
            AegisNetworkMode.Nat => new AegisPacketResult(packetId, AegisPacketStatus.Delivered, $"NAT mode allows controlled outbound flow to {destination}."),
            AegisNetworkMode.HostOnly => new AegisPacketResult(packetId, AegisPacketStatus.Rejected, "Host-only mode blocks internet egress."),
            AegisNetworkMode.IsolatedLab => new AegisPacketResult(packetId, AegisPacketStatus.Rejected, "Isolated lab mode blocks host and internet egress."),
            _ => new AegisPacketResult(packetId, AegisPacketStatus.Rejected, "Unknown network mode.")
        };
    }
}

public static class PortForwardValidator
{
    public static IEnumerable<string> FindConflicts(IEnumerable<AegisPortForwardRule> rules)
    {
        return rules
            .Where(rule => rule.Enabled)
            .GroupBy(rule => $"{rule.Protocol}:{rule.HostAddress}:{rule.HostPort}")
            .Where(group => group.Count() > 1)
            .Select(group => $"Duplicate host binding {group.Key}.");
    }
}

