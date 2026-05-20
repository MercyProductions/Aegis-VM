using System.Text;

namespace AegisVMCore.Controller;

public static class VirtualHardwarePlanner
{
    public static VirtualMotherboardPlan CreateDefaultPlan()
    {
        var devices = new List<VirtualDeviceDescriptor>
        {
            new(
                "motherboard.aegis-minimal",
                "Aegis minimal virtual motherboard",
                VirtualDeviceKind.Motherboard,
                VirtualDeviceStatus.Planned,
                [],
                [],
                ["Owns machine reset policy", "Owns device registry", "Owns global diagnostic event stream"],
                ["Root container for Linux Phase 10 device model"],
                ["motherboard.registry.required_devices"]),
            new(
                "serial.com1",
                "16550-compatible COM1 serial console",
                VirtualDeviceKind.Serial,
                VirtualDeviceStatus.HarnessModel,
                [new VirtualAddressRange(VirtualAddressSpace.Pio, 0x03F8, 8, "COM1 registers")],
                [new VirtualInterruptLine("pic.primary", 4, "serial.com1", "edge")],
                ["Polled TX", "Line status register", "Guest panic text capture"],
                ["console=ttyS0", "earlyprintk=serial", "panic capture"],
                ["serial.write_byte", "serial.line_status", "serial.panic_scan"]),
            new(
                "timer.pit",
                "i8254-compatible PIT minimal timer",
                VirtualDeviceKind.Timer,
                VirtualDeviceStatus.Planned,
                [new VirtualAddressRange(VirtualAddressSpace.Pio, 0x0040, 4, "PIT channels and command")],
                [new VirtualInterruptLine("pic.primary", 0, "timer.pit", "edge")],
                ["Channel 0 periodic tick", "Calibration-safe reads", "No high precision mode yet"],
                ["Linux early timer calibration", "scheduler tick bootstrap"],
                ["timer.pit.program_channel0", "timer.pit.irq0_delivery"]),
            new(
                "interrupt.pic",
                "8259 PIC compatibility pair",
                VirtualDeviceKind.InterruptController,
                VirtualDeviceStatus.Planned,
                [
                    new VirtualAddressRange(VirtualAddressSpace.Pio, 0x0020, 2, "Primary PIC command/data"),
                    new VirtualAddressRange(VirtualAddressSpace.Pio, 0x00A0, 2, "Secondary PIC command/data")
                ],
                [],
                ["IRQ mask registers", "EOI handling", "Cascade line modeling"],
                ["Early x86 Linux interrupt path", "serial IRQ4", "timer IRQ0"],
                ["pic.mask_unmask_irq", "pic.eoi", "pic.cascade"]),
            new(
                "interrupt.local-apic",
                "Local APIC trap model",
                VirtualDeviceKind.InterruptController,
                VirtualDeviceStatus.Planned,
                [new VirtualAddressRange(VirtualAddressSpace.Mmio, 0xFEE00000, 0x100000, "Local APIC MMIO")],
                [],
                ["APIC ID", "Spurious vector register", "Timer placeholder"],
                ["Linux APIC discovery", "one-vCPU interrupt delivery"],
                ["apic.read_id", "apic.write_spurious_vector"]),
            new(
                "interrupt.io-apic",
                "I/O APIC trap model",
                VirtualDeviceKind.InterruptController,
                VirtualDeviceStatus.Planned,
                [new VirtualAddressRange(VirtualAddressSpace.Mmio, 0xFEC00000, 0x1000, "I/O APIC MMIO")],
                [],
                ["Redirection table placeholder", "IRQ source mapping"],
                ["MADT compatibility", "future PCI interrupt routing"],
                ["ioapic.read_version", "ioapic.route_irq"]),
            new(
                "acpi.minimal",
                "Minimal ACPI table producer",
                VirtualDeviceKind.Acpi,
                VirtualDeviceStatus.Planned,
                [],
                [],
                ["RSDP", "XSDT", "FADT", "MADT", "DSDT shell", "HPET table placeholder"],
                ["CPU discovery", "interrupt controller discovery", "timer discovery"],
                ["acpi.checksum", "acpi.madt_contains_apic", "acpi.fadt_boot_flags"]),
            new(
                "pci.root",
                "PCI host bridge and config access",
                VirtualDeviceKind.PciHostBridge,
                VirtualDeviceStatus.Planned,
                [
                    new VirtualAddressRange(VirtualAddressSpace.Pio, 0x0CF8, 4, "PCI config address"),
                    new VirtualAddressRange(VirtualAddressSpace.Pio, 0x0CFC, 4, "PCI config data")
                ],
                [],
                ["Bus 0", "32 device slots", "Function 0 first", "No hotplug"],
                ["Future virtio block enumeration", "stable PCI config reads"],
                ["pci.config_read_vendor", "pci.invalid_device_returns_ff"]),
            new(
                "block.ramdisk0",
                "Early read-only block design target",
                VirtualDeviceKind.Block,
                VirtualDeviceStatus.ResearchOnly,
                [],
                [],
                ["Read-only sectors", "Fixed 512-byte logical sectors", "No writeback cache"],
                ["Future rootfs handoff after serial-only boot works"],
                ["block.read_sector0", "block.bounds_check"]),
            new(
                "virtio.blk0",
                "Virtio block PCI research target",
                VirtualDeviceKind.Virtio,
                VirtualDeviceStatus.ResearchOnly,
                [],
                [new VirtualInterruptLine("ioapic", 5, "virtio.blk0", "level")],
                ["Virtqueue split ring research", "PCI transport research", "No production disk writes"],
                ["Linux virtio_blk driver research", "future root block device"],
                ["virtio.feature_negotiation", "virtio.queue_notify", "virtio.read_request"])
        };

        return new VirtualMotherboardPlan(
            "AegisVMCore Phase 10 minimal virtual hardware",
            "aegisvmcore.virtualHardware.v0",
            "aegis-minimal-x86_64",
            devices,
            CreateAcpiTables(),
            CreatePciFunctions(),
            CreateInterruptRouting(),
            CreateTimerPolicy(),
            CreateBlockDevicePlan(),
            CreateDiagnostics(),
            CreateKnownLimitations());
    }

    public static VirtualHardwareTestSuiteResult RunSmokeTests()
    {
        var plan = CreateDefaultPlan();
        var registry = new VirtualDeviceRegistry(plan.Devices);
        var tests = new List<VirtualHardwareTestResult>();
        var events = new List<VirtualHardwareEvent>();

        var overlaps = registry.FindOverlaps().ToArray();
        tests.Add(new VirtualHardwareTestResult(
            "address-ranges-do-not-overlap",
            overlaps.Length == 0,
            overlaps.Length == 0 ? "No PIO/MMIO overlaps detected." : string.Join("; ", overlaps)));

        var required = new[] { "serial.com1", "timer.pit", "interrupt.pic", "interrupt.local-apic", "interrupt.io-apic", "acpi.minimal", "pci.root" };
        var missing = required.Where(id => plan.Devices.All(device => device.Id != id)).ToArray();
        tests.Add(new VirtualHardwareTestResult(
            "linux-required-devices-present",
            missing.Length == 0,
            missing.Length == 0 ? "All Phase 10 Linux-required devices are present." : $"Missing: {string.Join(", ", missing)}"));

        var serialRoute = registry.Route(new VirtualBusAccess(VirtualAddressSpace.Pio, 0x03F8, 1, VirtualAccessKind.Write, (byte)'A'));
        tests.Add(new VirtualHardwareTestResult(
            "pio-dispatch-routes-com1",
            serialRoute.Result == VirtualRouteResultKind.Handled && serialRoute.DeviceId == "serial.com1",
            serialRoute.Message));

        var unknownRoute = registry.Route(new VirtualBusAccess(VirtualAddressSpace.Pio, 0x0BAD, 1, VirtualAccessKind.Read, 0));
        tests.Add(new VirtualHardwareTestResult(
            "unknown-pio-is-unhandled",
            unknownRoute.Result == VirtualRouteResultKind.Unhandled,
            unknownRoute.Message));

        var serial = new Serial16550HarnessDevice("serial.com1");
        events.Add(serial.Write(0, (byte)'O'));
        events.Add(serial.Write(0, (byte)'K'));
        events.Add(serial.Write(0, (byte)'\n'));
        var lineStatus = serial.Read(5);
        tests.Add(new VirtualHardwareTestResult(
            "serial-captures-output",
            serial.TransmittedText == "OK\n" && lineStatus == 0x60,
            $"Serial text={serial.TransmittedText.Replace("\n", "\\n", StringComparison.Ordinal)} LSR=0x{lineStatus:X2}."));

        var panic = VirtualHardwareDiagnostics.CaptureGuestFailure("Kernel panic - not syncing: VFS: Unable to mount root fs");
        tests.Add(new VirtualHardwareTestResult(
            "guest-panic-capture",
            panic.Detected && panic.Code == "linux.kernel_panic",
            panic.MatchedText ?? "No panic marker detected."));

        events.Add(CreateSampleEvent());
        return new VirtualHardwareTestSuiteResult("AegisVMCore Phase 10 virtual hardware smoke", tests, events);
    }

    public static VirtualHardwareEvent CreateSampleEvent()
    {
        return new VirtualHardwareEvent(
            DateTimeOffset.UtcNow,
            "serial.com1",
            "aegisvmcore.device.serial.write",
            "info",
            new Dictionary<string, object?>
            {
                ["port"] = "0x3F8",
                ["bytes"] = 1,
                ["phase"] = "phase-10-harness"
            });
    }

    private static IReadOnlyList<VirtualAcpiTablePlan> CreateAcpiTables()
    {
        return
        [
            new VirtualAcpiTablePlan("RSDP", "Root pointer for ACPI discovery.", "controller", true),
            new VirtualAcpiTablePlan("XSDT", "64-bit ACPI table index.", "controller", true),
            new VirtualAcpiTablePlan("FADT", "Fixed ACPI description and boot flags.", "controller", true),
            new VirtualAcpiTablePlan("MADT", "Local APIC and I/O APIC discovery.", "controller", true),
            new VirtualAcpiTablePlan("DSDT", "Minimal namespace shell with no complex devices.", "controller", false),
            new VirtualAcpiTablePlan("HPET", "Placeholder for later high precision timer support.", "controller", false)
        ];
    }

    private static IReadOnlyList<VirtualPciFunctionPlan> CreatePciFunctions()
    {
        return
        [
            new VirtualPciFunctionPlan("00:00.0", 0x1AF4, 0x1100, "0600", "Aegis PCI host bridge placeholder", []),
            new VirtualPciFunctionPlan("00:04.0", 0x1AF4, 0x1042, "0100", "Virtio block non-transitional research function", ["BAR0: common config", "BAR1: notify", "BAR2: ISR", "BAR4: device config"])
        ];
    }

    private static IReadOnlyList<string> CreateInterruptRouting()
    {
        return
        [
            "IRQ0: PIT channel 0 -> primary PIC -> vCPU interrupt injection",
            "IRQ4: COM1 serial -> primary PIC -> vCPU interrupt injection",
            "IRQ5: future virtio block -> I/O APIC redirection entry",
            "Start with PIC compatibility; move PCI devices to I/O APIC routing after serial and PIT are stable."
        ];
    }

    private static IReadOnlyList<string> CreateTimerPolicy()
    {
        return
        [
            "PIT channel 0 is the first required timer.",
            "Local APIC timer remains trapped until APIC discovery is stable.",
            "HPET table is documentation-only until Linux PIT calibration succeeds.",
            "Timer ticks must be deterministic in the harness before any performance tuning."
        ];
    }

    private static IReadOnlyList<string> CreateBlockDevicePlan()
    {
        return
        [
            "Phase 10 starts with read-only sector semantics.",
            "Do not expose a writable production disk to AegisVMCore yet.",
            "Virtio block is the research target after serial, PIT, PIC, ACPI, and PCI config reads are stable.",
            "First bootable root storage should be a tiny disposable image with explicit bounds checks."
        ];
    }

    private static IReadOnlyList<string> CreateDiagnostics()
    {
        return
        [
            "device.registry.overlap",
            "device.pio.unhandled",
            "device.mmio.unhandled",
            "device.serial.no_output",
            "device.serial.kernel_panic",
            "device.timer.calibration_timeout",
            "device.interrupt.lost_irq",
            "device.acpi.bad_checksum",
            "device.pci.config_fault",
            "device.block.bounds_violation",
            "device.virtio.feature_rejected"
        ];
    }

    private static IReadOnlyList<string> CreateKnownLimitations()
    {
        return
        [
            "This is a host-side harness model, not a production device emulator.",
            "Serial TX and line status are modeled; full 16550 interrupt behavior is not complete.",
            "PIT/PIC/APIC behavior is planned but not wired to real guest entry.",
            "ACPI tables are a plan only; byte-level AML/table generation is future work.",
            "PCI config routing is modeled, but no guest-visible config space is generated yet.",
            "Virtio block is research-only and must remain read-only until snapshot and crash-safety rules exist."
        ];
    }
}

public sealed class VirtualDeviceRegistry
{
    private readonly IReadOnlyList<VirtualDeviceDescriptor> _devices;

    public VirtualDeviceRegistry(IReadOnlyList<VirtualDeviceDescriptor> devices)
    {
        _devices = devices;
    }

    public VirtualBusRouteResult Route(VirtualBusAccess access)
    {
        var match = _devices
            .SelectMany(device => device.AddressRanges.Select(range => new { device, range }))
            .FirstOrDefault(candidate => candidate.range.Space == access.Space &&
                                         access.Address >= candidate.range.Base &&
                                         access.Address + access.Width <= candidate.range.Base + candidate.range.Length);

        if (match is null)
        {
            return new VirtualBusRouteResult(
                VirtualRouteResultKind.Unhandled,
                null,
                "none",
                $"{access.Space} 0x{access.Address:X} width {access.Width} has no registered handler.");
        }

        return new VirtualBusRouteResult(
            VirtualRouteResultKind.Handled,
            match.device.Id,
            $"{match.device.Id}.{access.Space.ToString().ToLowerInvariant()}",
            $"{access.Space} 0x{access.Address:X} routed to {match.device.Id}.");
    }

    public IEnumerable<string> FindOverlaps()
    {
        var ranges = _devices
            .SelectMany(device => device.AddressRanges.Select(range => new { device.Id, range }))
            .OrderBy(item => item.range.Space)
            .ThenBy(item => item.range.Base)
            .ToArray();

        for (var i = 0; i < ranges.Length; i++)
        {
            for (var j = i + 1; j < ranges.Length; j++)
            {
                if (ranges[i].range.Space != ranges[j].range.Space)
                {
                    break;
                }

                var leftEnd = ranges[i].range.Base + ranges[i].range.Length;
                if (ranges[j].range.Base >= leftEnd)
                {
                    break;
                }

                yield return $"{ranges[i].Id}:{ranges[i].range.Name} overlaps {ranges[j].Id}:{ranges[j].range.Name}.";
            }
        }
    }
}

public sealed class Serial16550HarnessDevice
{
    private readonly string _deviceId;
    private readonly byte[] _registers = new byte[8];
    private readonly List<byte> _transmitBuffer = [];
    private ushort _divisor = 1;

    public Serial16550HarnessDevice(string deviceId)
    {
        _deviceId = deviceId;
        _registers[5] = 0x60;
    }

    public string TransmittedText => Encoding.ASCII.GetString(_transmitBuffer.ToArray());

    public VirtualHardwareEvent Write(byte offset, byte value)
    {
        var normalized = (byte)(offset & 0x07);
        var dlab = (_registers[3] & 0x80) != 0;

        if (dlab && normalized <= 1)
        {
            _divisor = normalized == 0
                ? (ushort)((_divisor & 0xFF00) | value)
                : (ushort)((_divisor & 0x00FF) | (value << 8));
        }
        else if (normalized == 0)
        {
            _transmitBuffer.Add(value);
        }
        else
        {
            _registers[normalized] = value;
        }

        return new VirtualHardwareEvent(
            DateTimeOffset.UtcNow,
            _deviceId,
            "aegisvmcore.device.serial.write",
            "debug",
            new Dictionary<string, object?>
            {
                ["offset"] = normalized,
                ["value"] = value,
                ["divisor"] = _divisor,
                ["textLength"] = _transmitBuffer.Count
            });
    }

    public byte Read(byte offset)
    {
        var normalized = (byte)(offset & 0x07);
        var dlab = (_registers[3] & 0x80) != 0;

        if (dlab && normalized == 0)
        {
            return (byte)(_divisor & 0x00FF);
        }

        if (dlab && normalized == 1)
        {
            return (byte)((_divisor >> 8) & 0x00FF);
        }

        return normalized == 5 ? (byte)0x60 : _registers[normalized];
    }
}

public static class VirtualHardwareDiagnostics
{
    private static readonly (string Code, string Marker, string Severity)[] FailureMarkers =
    [
        ("linux.kernel_panic", "Kernel panic", "error"),
        ("linux.kernel_oops", "Oops:", "error"),
        ("linux.kernel_bug", "BUG:", "error"),
        ("linux.mount_failure", "Unable to mount root fs", "error"),
        ("linux.init_missing", "No working init found", "error")
    ];

    public static GuestFailureCapture CaptureGuestFailure(string serialText)
    {
        foreach (var (code, marker, severity) in FailureMarkers)
        {
            if (serialText.Contains(marker, StringComparison.OrdinalIgnoreCase))
            {
                return new GuestFailureCapture(true, code, marker, severity);
            }
        }

        return new GuestFailureCapture(false, null, null, "info");
    }
}

