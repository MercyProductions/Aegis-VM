using AegisVM.Core;

namespace AegisVM.Host;

public sealed class NetworkDiagnosticsReport
{
    public Guid VmId { get; set; }
    public string VmName { get; set; } = string.Empty;
    public NetworkMode Mode { get; set; } = NetworkMode.Nat;
    public string NetworkProfileName { get; set; } = string.Empty;
    public NetworkAdapterModel AdapterModel { get; set; } = NetworkAdapterModel.E1000;
    public bool DhcpEnabled { get; set; }
    public bool DnsEnabled { get; set; }
    public DateTimeOffset CheckedAt { get; set; } = DateTimeOffset.UtcNow;
    public List<NetworkDiagnosticItem> Items { get; set; } = [];

    public DiagnosticStatus OverallStatus
    {
        get
        {
            if (Items.Any(item => item.Status == DiagnosticStatus.Fail))
            {
                return DiagnosticStatus.Fail;
            }

            if (Items.Any(item => item.Status == DiagnosticStatus.Warning))
            {
                return DiagnosticStatus.Warning;
            }

            return Items.Count == 0 ? DiagnosticStatus.Unknown : DiagnosticStatus.Pass;
        }
    }
}

public sealed class NetworkDiagnosticItem
{
    public DiagnosticStatus Status { get; set; } = DiagnosticStatus.Unknown;
    public string Code { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string Recovery { get; set; } = string.Empty;
}
