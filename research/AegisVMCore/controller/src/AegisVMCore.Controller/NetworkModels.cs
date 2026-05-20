namespace AegisVMCore.Controller;

public enum AegisNetworkMode
{
    Nat,
    HostOnly,
    IsolatedLab
}

public enum AegisVirtualNicModel
{
    VirtioNet,
    E1000Research,
    AegisSynthetic
}

public enum AegisPacketDirection
{
    GuestToHost,
    HostToGuest
}

public enum AegisPacketProtocol
{
    Ethernet,
    Arp,
    Ipv4,
    Icmp,
    Udp,
    Tcp,
    Dhcp,
    Dns
}

public enum AegisPacketStatus
{
    Queued,
    Delivered,
    Dropped,
    Rejected
}

public enum AegisPortForwardProtocol
{
    Tcp,
    Udp
}

public enum AegisNetworkHealthStatus
{
    Pass,
    Warning,
    Fail
}

public sealed record AegisVirtualNicDefinition(
    string Id,
    AegisVirtualNicModel Model,
    AegisNetworkMode Mode,
    string MacAddress,
    uint Mtu,
    uint QueueDepth,
    bool DhcpEnabled,
    bool DnsForwardingEnabled,
    bool TrafficLoggingEnabled);

public sealed record AegisNetworkRange(
    string Id,
    AegisNetworkMode Mode,
    string Cidr,
    string GatewayAddress,
    string DhcpStart,
    string DhcpEnd,
    bool AllowsInternetEgress);

public sealed record AegisPortForwardRule(
    string Id,
    AegisPortForwardProtocol Protocol,
    string HostAddress,
    ushort HostPort,
    string GuestAddress,
    ushort GuestPort,
    bool Enabled,
    string Notes);

public sealed record AegisPacketDescriptor(
    string PacketId,
    AegisPacketDirection Direction,
    AegisPacketProtocol Protocol,
    string Source,
    string Destination,
    int ByteLength,
    DateTimeOffset TimestampUtc);

public sealed record AegisPacketResult(
    string PacketId,
    AegisPacketStatus Status,
    string Message);

public sealed record AegisNatAdapterPlan(
    string Id,
    string HostInterfacePolicy,
    string GuestSubnet,
    string TranslationPolicy,
    IReadOnlyList<string> SafetyRules);

public sealed record AegisHostOnlyAdapterPlan(
    string Id,
    string HostAddress,
    string GuestSubnet,
    bool InternetEgressAllowed,
    IReadOnlyList<string> SafetyRules);

public sealed record AegisIsolatedNetworkPlan(
    string Id,
    string GuestSubnet,
    bool CrossVmAllowed,
    bool HostServicesAllowed,
    IReadOnlyList<string> SafetyRules);

public sealed record AegisDhcpPlan(
    bool Enabled,
    string ServerAddress,
    string LeaseRangeStart,
    string LeaseRangeEnd,
    TimeSpan LeaseDuration,
    IReadOnlyList<string> Options);

public sealed record AegisDnsForwardingPlan(
    bool Enabled,
    string GuestResolverAddress,
    IReadOnlyList<string> UpstreamPolicy,
    IReadOnlyList<string> BlockRules);

public sealed record AegisNetworkHealthCheck(
    string Name,
    AegisNetworkHealthStatus Status,
    string Detail);

public sealed record AegisNetworkPlan(
    string Name,
    string SchemaVersion,
    AegisNetworkMode DefaultMode,
    IReadOnlyList<AegisVirtualNicDefinition> Nics,
    IReadOnlyList<AegisNetworkRange> Networks,
    AegisNatAdapterPlan Nat,
    AegisHostOnlyAdapterPlan HostOnly,
    AegisIsolatedNetworkPlan IsolatedLab,
    AegisDhcpPlan Dhcp,
    AegisDnsForwardingPlan Dns,
    IReadOnlyList<AegisPortForwardRule> PortForwards,
    IReadOnlyList<string> PacketQueueRules,
    IReadOnlyList<string> Diagnostics,
    IReadOnlyList<string> UiSettingsPlan,
    IReadOnlyList<string> KnownLimitations);

public sealed record AegisNetworkEvent(
    DateTimeOffset TimestampUtc,
    string Component,
    string EventName,
    string Severity,
    IReadOnlyDictionary<string, object?> Fields);

public sealed record AegisNetworkTestResult(
    string Name,
    bool Passed,
    string Detail);

public sealed record AegisNetworkSmokeResult(
    string Name,
    AegisNetworkPlan Plan,
    IReadOnlyList<AegisPacketResult> PacketResults,
    IReadOnlyList<AegisNetworkHealthCheck> HealthChecks,
    IReadOnlyList<AegisNetworkTestResult> Tests,
    IReadOnlyList<AegisNetworkEvent> Events)
{
    public bool Passed =>
        Tests.All(test => test.Passed) &&
        HealthChecks.All(check => check.Status is AegisNetworkHealthStatus.Pass or AegisNetworkHealthStatus.Warning);
}

