using System.Buffers.Binary;
using System.Text.Json;

namespace AegisVMCore.Controller;

public static class LinuxBootPlanner
{
    private const ushort BootFlag = 0xAA55;
    private const uint HdrSMagic = 0x53726448;

    private static readonly JsonSerializerOptions ConfigJsonOptions = new(JsonSerializerDefaults.Web);

    public static LinuxBootConfig CreateDefaultConfig()
    {
        return new LinuxBootConfig(
            "aegisvmcore.linuxBoot.v0",
            "x86-bzimage-direct",
            "",
            null,
            "console=ttyS0,115200 earlyprintk=serial,ttyS0,115200 panic=-1 init=/init",
            256,
            0x00007000,
            0x00010000,
            0x00100000,
            0x00020000,
            null,
            new LinuxSerialConfig(true, 0x03F8, 4, 115200),
            new LinuxTimerConfig("pit-minimal", PitEnabled: true, LocalApicTimerEnabled: false),
            EnablePanicCapture: true,
            StopOnTripleFault: true);
    }

    public static LinuxBootPlan CreatePlan(LinuxBootConfig? config, bool inspectKernel)
    {
        var resolved = config ?? CreateDefaultConfig();
        var inspection = inspectKernel && !string.IsNullOrWhiteSpace(resolved.KernelPath)
            ? InspectBzImage(resolved.KernelPath)
            : null;

        return new LinuxBootPlan(
            "AegisVMCore Phase 9 minimal Linux boot",
            resolved,
            inspection,
            CreateMemoryMap(resolved, inspection),
            CreateLoaderSteps(resolved),
            CreateRequiredHardware(resolved),
            CreateDiagnostics());
    }

    public static LinuxBootConfig LoadConfig(string path)
    {
        var json = File.ReadAllText(path);
        return JsonSerializer.Deserialize<LinuxBootConfig>(json, ConfigJsonOptions)
            ?? throw new InvalidOperationException("Linux boot config parsed to null.");
    }

    public static LinuxBootValidationResult ValidateConfigFile(string path)
    {
        var errors = new List<string>();
        var warnings = new List<string>();

        if (!File.Exists(path))
        {
            return new LinuxBootValidationResult(false, [$"Config file not found: {path}"], warnings);
        }

        LinuxBootConfig config;
        try
        {
            config = LoadConfig(path);
        }
        catch (Exception ex)
        {
            return new LinuxBootValidationResult(false, [$"Config parse failed: {ex.Message}"], warnings);
        }

        ValidateConfig(config, errors, warnings);

        if (!string.IsNullOrWhiteSpace(config.KernelPath))
        {
            var inspection = InspectBzImage(config.KernelPath);
            warnings.AddRange(inspection.Warnings);
            if (!inspection.Exists)
            {
                warnings.Add($"Kernel path does not exist on this host: {config.KernelPath}");
            }
            else if (!inspection.HasHdrSMagic)
            {
                errors.Add("Kernel image does not expose the Linux x86 HdrS boot protocol magic.");
            }
            else if (!inspection.IsBzImage)
            {
                errors.Add("Kernel image is not detected as a bzImage with LOAD_HIGH set.");
            }
        }
        else
        {
            errors.Add("kernelPath is required for a Linux boot experiment.");
        }

        if (!string.IsNullOrWhiteSpace(config.InitramfsPath) && !File.Exists(config.InitramfsPath))
        {
            warnings.Add($"Initramfs path does not exist on this host: {config.InitramfsPath}");
        }

        return new LinuxBootValidationResult(errors.Count == 0, errors, warnings);
    }

    public static BzImageInspectionResult InspectBzImage(string path)
    {
        var warnings = new List<string>();
        if (!File.Exists(path))
        {
            return new BzImageInspectionResult(path, false, 0, false, false, 0, 0, false, 0, 0, 0, 0, false, 0, 0, 0, 0, 0, warnings);
        }

        var bytes = File.ReadAllBytes(path);
        if (bytes.Length < 0x26C)
        {
            warnings.Add("File is too small to contain a complete modern Linux x86 setup header.");
        }

        var setupSectors = ReadByte(bytes, 0x1F1);
        if (setupSectors == 0)
        {
            setupSectors = 4;
        }

        var bootFlag = ReadUInt16(bytes, 0x1FE);
        var header = ReadUInt32(bytes, 0x202);
        var protocol = ReadUInt16(bytes, 0x206);
        var loadFlags = ReadByte(bytes, 0x211);
        var isBzImage = protocol >= 0x0200 && (loadFlags & 0x01) != 0;

        if (bootFlag != BootFlag)
        {
            warnings.Add("Boot flag 0xAA55 was not found at offset 0x1FE.");
        }

        if (header != HdrSMagic)
        {
            warnings.Add("HdrS magic was not found at offset 0x202.");
        }

        if (protocol < 0x0202)
        {
            warnings.Add("Protocol version is older than 2.02; AegisVMCore Phase 9 expects a modern bzImage.");
        }

        return new BzImageInspectionResult(
            path,
            true,
            bytes.LongLength,
            bootFlag == BootFlag,
            header == HdrSMagic,
            setupSectors,
            protocol,
            isBzImage,
            loadFlags,
            ReadUInt32(bytes, 0x214),
            ReadUInt32(bytes, 0x22C),
            ReadUInt32(bytes, 0x230),
            ReadByte(bytes, 0x234) != 0,
            ReadUInt32(bytes, 0x238),
            ReadUInt32(bytes, 0x248),
            ReadUInt32(bytes, 0x24C),
            ReadUInt64(bytes, 0x258),
            ReadUInt32(bytes, 0x260),
            warnings);
    }

    public static LinuxBootEvent CreateSampleBootEvent()
    {
        return new LinuxBootEvent(
            DateTimeOffset.UtcNow,
            "linux-loader",
            "info",
            "linux.bzimage.plan.created",
            "Phase 9 Linux boot plan was generated without entering guest mode.",
            new Dictionary<string, object?>
            {
                ["bootProtocol"] = "x86-bzimage-direct",
                ["serial"] = "ttyS0"
            });
    }

    private static void ValidateConfig(LinuxBootConfig config, List<string> errors, List<string> warnings)
    {
        if (config.SchemaVersion != "aegisvmcore.linuxBoot.v0")
        {
            errors.Add("schemaVersion must be aegisvmcore.linuxBoot.v0.");
        }

        if (config.BootProtocol != "x86-bzimage-direct")
        {
            errors.Add("bootProtocol must be x86-bzimage-direct for Phase 9.");
        }

        if (config.GuestMemoryMb < 128)
        {
            errors.Add("guestMemoryMb must be at least 128.");
        }

        if (config.GuestMemoryMb > 4096)
        {
            warnings.Add("guestMemoryMb is above the Phase 9 recommended limit of 4096.");
        }

        if (!config.KernelCommandLine.Contains("console=ttyS0", StringComparison.OrdinalIgnoreCase))
        {
            warnings.Add("kernelCommandLine should include console=ttyS0 for Phase 9 serial output.");
        }

        if (!config.Serial.Enabled)
        {
            warnings.Add("Serial is disabled; Phase 9 success depends on serial console output.");
        }
    }

    private static IReadOnlyList<LinuxMemoryRegion> CreateMemoryMap(LinuxBootConfig config, BzImageInspectionResult? inspection)
    {
        var guestBytes = (ulong)config.GuestMemoryMb * 1024UL * 1024UL;
        var initramfsBytes = !string.IsNullOrWhiteSpace(config.InitramfsPath) && File.Exists(config.InitramfsPath)
            ? (ulong)new FileInfo(config.InitramfsPath).Length
            : 32UL * 1024UL * 1024UL;
        var initramfsAddress = config.InitramfsLoadAddress ?? AlignDown(guestBytes - initramfsBytes - 0x200000, 0x200000);
        var setupLength = inspection is null ? 0x8000UL : ((ulong)inspection.SetupSectors + 1UL) * 512UL;

        return
        [
            new LinuxMemoryRegion("null-guard", 0x00000000, 0x00001000, "none", "Trap null access."),
            new LinuxMemoryRegion("boot-params-zero-page", config.BootParamsAddress, 0x00001000, "rw", "struct boot_params and setup header handoff."),
            new LinuxMemoryRegion("real-mode-setup", config.RealModeSetupAddress, AlignUp(setupLength, 0x1000), "rw", "Linux real-mode setup block copied from bzImage."),
            new LinuxMemoryRegion("kernel-command-line", config.CommandLineAddress, 0x00001000, "ro", "Null-terminated kernel command line."),
            new LinuxMemoryRegion("protected-mode-kernel", config.KernelLoadAddress, 0x04000000, "rx", "bzImage protected-mode payload loading window."),
            new LinuxMemoryRegion("initramfs", initramfsAddress, AlignUp(initramfsBytes, 0x1000), "ro", "Optional initramfs/initrd placement."),
            new LinuxMemoryRegion("isa-mmio-and-io", 0x000A0000, 0x00060000, "trap", "Legacy ranges and serial/PIT/PIC access traps."),
            new LinuxMemoryRegion("local-apic", 0xFEE00000, 0x00100000, "trap", "Local APIC MMIO placeholder."),
            new LinuxMemoryRegion("io-apic", 0xFEC00000, 0x00001000, "trap", "I/O APIC MMIO placeholder.")
        ];
    }

    private static IReadOnlyList<string> CreateLoaderSteps(LinuxBootConfig config)
    {
        return
        [
            "Inspect bzImage setup header at offsets 0x1F1, 0x1FE, 0x202, and 0x206.",
            "Reject non-bzImage kernels for Phase 9.",
            $"Copy setup sectors to 0x{config.RealModeSetupAddress:X}.",
            $"Copy protected-mode kernel payload to 0x{config.KernelLoadAddress:X}.",
            $"Write boot_params zero page at 0x{config.BootParamsAddress:X}.",
            $"Write null-terminated command line at 0x{config.CommandLineAddress:X}.",
            "If initramfs exists, place it near the top of guest RAM and set ramdisk fields.",
            "Configure one vCPU with Linux boot protocol entry state.",
            "Enable serial console capture on COM1.",
            "Run until serial output, panic, HLT, triple fault, or unhandled MMIO/I/O exit."
        ];
    }

    private static IReadOnlyList<string> CreateRequiredHardware(LinuxBootConfig config)
    {
        return
        [
            $"16550-compatible serial COM1 at I/O 0x{config.Serial.IoBase:X}, IRQ {config.Serial.Irq}.",
            "Minimal PIT channel 0 behavior for early timer calibration.",
            "PIC compatibility or enough interrupt routing to deliver timer/serial interrupts.",
            "Local APIC discovery and traps, even if one-vCPU mode starts conservative.",
            "E820 memory map in boot_params.",
            "Panic/failure capture from serial text and VM-exit stream."
        ];
    }

    private static IReadOnlyList<string> CreateDiagnostics()
    {
        return
        [
            "linux.kernel.missing",
            "linux.bzimage.invalid",
            "linux.command_line.too_long",
            "linux.initramfs.missing",
            "linux.serial.no_output",
            "linux.unhandled_io_port",
            "linux.unhandled_mmio",
            "linux.timer.calibration_timeout",
            "linux.kernel_panic",
            "linux.triple_fault"
        ];
    }

    private static byte ReadByte(byte[] bytes, int offset)
    {
        return offset < bytes.Length ? bytes[offset] : (byte)0;
    }

    private static ushort ReadUInt16(byte[] bytes, int offset)
    {
        return offset + 2 <= bytes.Length ? BinaryPrimitives.ReadUInt16LittleEndian(bytes.AsSpan(offset, 2)) : (ushort)0;
    }

    private static uint ReadUInt32(byte[] bytes, int offset)
    {
        return offset + 4 <= bytes.Length ? BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(offset, 4)) : 0;
    }

    private static ulong ReadUInt64(byte[] bytes, int offset)
    {
        return offset + 8 <= bytes.Length ? BinaryPrimitives.ReadUInt64LittleEndian(bytes.AsSpan(offset, 8)) : 0;
    }

    private static ulong AlignUp(ulong value, ulong alignment)
    {
        return (value + alignment - 1) & ~(alignment - 1);
    }

    private static ulong AlignDown(ulong value, ulong alignment)
    {
        return value & ~(alignment - 1);
    }
}

