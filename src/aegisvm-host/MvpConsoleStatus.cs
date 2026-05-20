using AegisVM.Core;

namespace AegisVM.Host;

public sealed class MvpConsoleStatus
{
    public Guid VmId { get; set; }
    public string BackendId { get; set; } = "mock";
    public ConsoleDisplayMode Mode { get; set; } = ConsoleDisplayMode.ExternalWindow;
    public VmPowerState State { get; set; } = VmPowerState.Stopped;
    public string Status { get; set; } = "No console status has been collected.";
    public string Detail { get; set; } = string.Empty;
    public bool IsExternalDisplayExpected { get; set; }
    public bool IsHeadless { get; set; }
    public bool IsFullscreenRequested { get; set; }
    public bool HasDisplayError { get; set; }
    public string DisplayError { get; set; } = string.Empty;
    public int? ProcessId { get; set; }
    public int? MonitorPort { get; set; }
    public string RuntimeDirectory { get; set; } = string.Empty;
    public string QemuLogPath { get; set; } = string.Empty;
    public string SerialLogPath { get; set; } = string.Empty;
    public string QemuLogTail { get; set; } = string.Empty;
    public string SerialLogTail { get; set; } = string.Empty;
}
