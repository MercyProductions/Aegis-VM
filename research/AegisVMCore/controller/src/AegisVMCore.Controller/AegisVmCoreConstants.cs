namespace AegisVMCore.Controller;

public static class AegisVmCoreConstants
{
    public const string DevicePath = @"\\.\AegisVMCore";
    public const string DefaultServiceName = "AegisVMCore";
    public const uint AbiMajor = 0;
    public const uint AbiMinor = 7;
    public const int LabMaxGuestCodeBytes = 256;
    public const uint LabDefaultGuestMemoryBytes = 0x10000;
    public const ulong LabDefaultGuestRip = 0x1000;

    private const uint DeviceType = 0x8000;
    private const uint MethodBuffered = 0;
    private const uint FileAnyAccess = 0;

    public static readonly uint IoctlGetVersion = CtlCode(0x801);
    public static readonly uint IoctlQueryHostCaps = CtlCode(0x802);
    public static readonly uint IoctlInitializeVirtualization = CtlCode(0x803);
    public static readonly uint IoctlShutdownVirtualization = CtlCode(0x804);
    public static readonly uint IoctlReadTelemetry = CtlCode(0x805);
    public static readonly uint IoctlLabCreateVm = CtlCode(0x806);
    public static readonly uint IoctlLabDestroyVm = CtlCode(0x807);
    public static readonly uint IoctlLabCreateVcpu = CtlCode(0x808);
    public static readonly uint IoctlLabLoadGuest = CtlCode(0x809);
    public static readonly uint IoctlLabRunVcpu = CtlCode(0x80A);
    public static readonly uint IoctlLabReadRegisters = CtlCode(0x80B);

    private static uint CtlCode(uint function)
    {
        return (DeviceType << 16) | (FileAnyAccess << 14) | (function << 2) | MethodBuffered;
    }
}
