namespace AegisVM.Backends;

public sealed class BackendWorkspace
{
    public BackendWorkspace(string rootDirectory)
    {
        RootDirectory = rootDirectory;
        VmDirectory = Path.Combine(rootDirectory, "vms");
        RuntimeDirectory = Path.Combine(rootDirectory, "runtime");
        LogDirectory = Path.Combine(rootDirectory, "logs");
    }

    public string RootDirectory { get; }
    public string VmDirectory { get; }
    public string RuntimeDirectory { get; }
    public string LogDirectory { get; }

    public string GetVmRoot(Guid vmId) => Path.Combine(VmDirectory, vmId.ToString("N"));
    public string GetVmDiskDirectory(Guid vmId) => Path.Combine(GetVmRoot(vmId), "disks");
    public string GetVmConfigDirectory(Guid vmId) => Path.Combine(GetVmRoot(vmId), "config");
    public string GetVmRuntimeDirectory(Guid vmId) => Path.Combine(RuntimeDirectory, vmId.ToString("N"));

    public void EnsureCreated(Guid? vmId = null)
    {
        Directory.CreateDirectory(RootDirectory);
        Directory.CreateDirectory(VmDirectory);
        Directory.CreateDirectory(RuntimeDirectory);
        Directory.CreateDirectory(LogDirectory);

        if (vmId is null)
        {
            return;
        }

        Directory.CreateDirectory(GetVmRoot(vmId.Value));
        Directory.CreateDirectory(GetVmDiskDirectory(vmId.Value));
        Directory.CreateDirectory(GetVmConfigDirectory(vmId.Value));
        Directory.CreateDirectory(GetVmRuntimeDirectory(vmId.Value));
    }
}

