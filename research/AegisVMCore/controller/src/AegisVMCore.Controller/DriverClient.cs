using System.ComponentModel;
using System.Buffers.Binary;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;

namespace AegisVMCore.Controller;

public sealed class DriverClient : IDisposable
{
    private const uint GenericRead = 0x80000000;
    private const uint GenericWrite = 0x40000000;
    private const uint OpenExisting = 3;
    private const uint FileAttributeNormal = 0x80;

    private readonly SafeFileHandle _handle;

    private DriverClient(SafeFileHandle handle)
    {
        _handle = handle;
    }

    public static bool IsDriverDevicePresent()
    {
        using var handle = CreateFile(
            AegisVmCoreConstants.DevicePath,
            GenericRead | GenericWrite,
            0,
            IntPtr.Zero,
            OpenExisting,
            FileAttributeNormal,
            IntPtr.Zero);

        return !handle.IsInvalid;
    }

    public static DriverClient Open()
    {
        var handle = CreateFile(
            AegisVmCoreConstants.DevicePath,
            GenericRead | GenericWrite,
            0,
            IntPtr.Zero,
            OpenExisting,
            FileAttributeNormal,
            IntPtr.Zero);

        if (handle.IsInvalid)
        {
            throw new Win32Exception(Marshal.GetLastWin32Error(), "Unable to open the AegisVMCore driver device.");
        }

        return new DriverClient(handle);
    }

    public AegisDriverVersion QueryVersion()
    {
        var output = SendIoctl(AegisVmCoreConstants.IoctlGetVersion, null, 128, "AEGIS_IOCTL_GET_VERSION");

        if (output.BytesReturned < 16)
        {
            throw new InvalidOperationException("AegisVMCore returned a truncated version response.");
        }

        var abiMajor = ReadUInt32(output.Buffer, 8);
        var abiMinor = ReadUInt32(output.Buffer, 12);
        var flags = ReadUInt32(output.Buffer, 16);
        var buildTag = Encoding.ASCII.GetString(output.Buffer, 20, Math.Min(64, output.Buffer.Length - 20)).TrimEnd('\0', ' ');

        return new AegisDriverVersion(abiMajor, abiMinor, flags, buildTag);
    }

    public AegisDriverHostCapabilities QueryDriverHostCapabilities()
    {
        var output = SendIoctl(AegisVmCoreConstants.IoctlQueryHostCaps, null, 128, "AEGIS_IOCTL_QUERY_HOST_CAPS");
        if (output.BytesReturned < 32)
        {
            throw new InvalidOperationException("AegisVMCore returned a truncated host capability response.");
        }

        return new AegisDriverHostCapabilities(
            ReadUInt32(output.Buffer, 8),
            ReadUInt32(output.Buffer, 12) != 0,
            ReadUInt32(output.Buffer, 16) != 0,
            ReadUInt32(output.Buffer, 20) != 0,
            ReadUInt32(output.Buffer, 24) != 0,
            ReadUInt32(output.Buffer, 28) != 0);
    }

    public byte[] ReadTelemetry(int bytes = 4096)
    {
        return SendIoctl(AegisVmCoreConstants.IoctlReadTelemetry, null, bytes, "AEGIS_IOCTL_READ_TELEMETRY").Buffer;
    }

    public AegisLabVmInfo CreateLabVm(uint guestMemoryBytes)
    {
        var input = new byte[16];
        WriteUInt32(input, 0, 16);
        WriteUInt32(input, 4, 1);
        WriteUInt32(input, 8, guestMemoryBytes);

        var output = SendIoctl(AegisVmCoreConstants.IoctlLabCreateVm, input, 64, "AEGIS_IOCTL_LAB_CREATE_VM").Buffer;
        return new AegisLabVmInfo(
            ReadUInt64(output, 8),
            ReadUInt32(output, 16),
            ReadUInt32(output, 20),
            ReadUInt64(output, 24),
            ReadUInt64(output, 32),
            ReadInt32(output, 40));
    }

    public void DestroyLabVm(ulong vmHandle)
    {
        var input = new byte[24];
        WriteUInt32(input, 0, 24);
        WriteUInt32(input, 4, 1);
        WriteUInt64(input, 8, vmHandle);
        _ = SendIoctl(AegisVmCoreConstants.IoctlLabDestroyVm, input, 1, "AEGIS_IOCTL_LAB_DESTROY_VM");
    }

    public AegisLabVcpuInfo CreateLabVcpu(ulong vmHandle)
    {
        var input = new byte[24];
        WriteUInt32(input, 0, 24);
        WriteUInt32(input, 4, 1);
        WriteUInt64(input, 8, vmHandle);

        var output = SendIoctl(AegisVmCoreConstants.IoctlLabCreateVcpu, input, 160, "AEGIS_IOCTL_LAB_CREATE_VCPU").Buffer;
        return new AegisLabVcpuInfo(
            ReadUInt64(output, 8),
            ReadUInt64(output, 16),
            ReadUInt32(output, 24),
            ReadRegisters(output, 32),
            ReadInt32(output, 136));
    }

    public void LoadTinyGuest(ulong vmHandle, TinyGuestProgram program)
    {
        if (program.Bytes.Length > AegisVmCoreConstants.LabMaxGuestCodeBytes)
        {
            throw new ArgumentOutOfRangeException(nameof(program), "Tiny guest program exceeds the lab max guest code size.");
        }

        var input = new byte[32 + AegisVmCoreConstants.LabMaxGuestCodeBytes];
        WriteUInt32(input, 0, (uint)input.Length);
        WriteUInt32(input, 4, 1);
        WriteUInt64(input, 8, vmHandle);
        WriteUInt64(input, 16, program.LoadRip);
        WriteUInt32(input, 24, (uint)program.Bytes.Length);
        program.Bytes.CopyTo(input.AsSpan(32));

        _ = SendIoctl(AegisVmCoreConstants.IoctlLabLoadGuest, input, 1, "AEGIS_IOCTL_LAB_LOAD_GUEST");
    }

    public AegisLabRunResult RunLabVcpu(ulong vmHandle, ulong vcpuHandle, uint maxExits)
    {
        var input = new byte[32];
        WriteUInt32(input, 0, 32);
        WriteUInt32(input, 4, 1);
        WriteUInt64(input, 8, vmHandle);
        WriteUInt64(input, 16, vcpuHandle);
        WriteUInt32(input, 24, maxExits);

        var output = SendIoctl(AegisVmCoreConstants.IoctlLabRunVcpu, input, 192, "AEGIS_IOCTL_LAB_RUN_VCPU").Buffer;
        return new AegisLabRunResult(
            ReadUInt64(output, 8),
            ReadUInt64(output, 16),
            ReadUInt32(output, 24),
            ReadUInt32(output, 28),
            ReadUInt64(output, 32),
            ReadUInt64(output, 40),
            ReadRegisters(output, 48),
            ReadInt32(output, 152));
    }

    public AegisLabRegisters ReadLabRegisters(ulong vmHandle, ulong vcpuHandle)
    {
        var input = new byte[24];
        WriteUInt32(input, 0, 24);
        WriteUInt32(input, 4, 1);
        WriteUInt64(input, 8, vmHandle);
        WriteUInt64(input, 16, vcpuHandle);

        var output = SendIoctl(AegisVmCoreConstants.IoctlLabReadRegisters, input, 160, "AEGIS_IOCTL_LAB_READ_REGISTERS").Buffer;
        return ReadRegisters(output, 24);
    }

    public void Dispose()
    {
        _handle.Dispose();
    }

    private IoctlOutput SendIoctl(uint code, byte[]? input, int outputSize, string operation)
    {
        var output = new byte[Math.Max(outputSize, 1)];
        var ok = DeviceIoControl(
            _handle,
            code,
            input,
            input?.Length ?? 0,
            output,
            output.Length,
            out var bytesReturned,
            IntPtr.Zero);

        if (!ok)
        {
            throw new Win32Exception(Marshal.GetLastWin32Error(), $"{operation} failed.");
        }

        return new IoctlOutput(output, bytesReturned);
    }

    private static AegisLabRegisters ReadRegisters(byte[] buffer, int offset)
    {
        return new AegisLabRegisters(
            ReadUInt64(buffer, offset),
            ReadUInt64(buffer, offset + 8),
            ReadUInt64(buffer, offset + 16),
            ReadUInt64(buffer, offset + 24),
            ReadUInt64(buffer, offset + 32),
            ReadUInt64(buffer, offset + 40),
            ReadUInt64(buffer, offset + 48),
            ReadUInt64(buffer, offset + 56),
            ReadUInt64(buffer, offset + 64),
            ReadUInt64(buffer, offset + 72),
            ReadUInt64(buffer, offset + 80),
            ReadUInt64(buffer, offset + 88),
            ReadUInt64(buffer, offset + 96));
    }

    private static uint ReadUInt32(byte[] buffer, int offset)
    {
        return BinaryPrimitives.ReadUInt32LittleEndian(buffer.AsSpan(offset, 4));
    }

    private static int ReadInt32(byte[] buffer, int offset)
    {
        return BinaryPrimitives.ReadInt32LittleEndian(buffer.AsSpan(offset, 4));
    }

    private static ulong ReadUInt64(byte[] buffer, int offset)
    {
        return BinaryPrimitives.ReadUInt64LittleEndian(buffer.AsSpan(offset, 8));
    }

    private static void WriteUInt32(byte[] buffer, int offset, uint value)
    {
        BinaryPrimitives.WriteUInt32LittleEndian(buffer.AsSpan(offset, 4), value);
    }

    private static void WriteUInt64(byte[] buffer, int offset, ulong value)
    {
        BinaryPrimitives.WriteUInt64LittleEndian(buffer.AsSpan(offset, 8), value);
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern SafeFileHandle CreateFile(
        string lpFileName,
        uint dwDesiredAccess,
        uint dwShareMode,
        IntPtr lpSecurityAttributes,
        uint dwCreationDisposition,
        uint dwFlagsAndAttributes,
        IntPtr hTemplateFile);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool DeviceIoControl(
        SafeFileHandle hDevice,
        uint dwIoControlCode,
        byte[]? lpInBuffer,
        int nInBufferSize,
        byte[] lpOutBuffer,
        int nOutBufferSize,
        out int lpBytesReturned,
        IntPtr lpOverlapped);

    private sealed record IoctlOutput(byte[] Buffer, int BytesReturned);
}
