using AegisVM.Core;

namespace AegisVM.Host;

public sealed class SnapshotIntegrityReport
{
    public Guid VmId { get; set; }
    public Guid SnapshotId { get; set; }
    public string SnapshotName { get; set; } = string.Empty;
    public DiagnosticStatus Status { get; set; } = DiagnosticStatus.Unknown;
    public DateTimeOffset CheckedAt { get; set; } = DateTimeOffset.UtcNow;
    public List<string> Messages { get; set; } = [];

    public string Summary => Messages.Count == 0
        ? Status.ToString()
        : $"{Status}: {string.Join(" ", Messages)}";
}
