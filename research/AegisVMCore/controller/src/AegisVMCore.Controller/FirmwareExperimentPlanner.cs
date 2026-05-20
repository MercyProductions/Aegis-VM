using System.Text.Json;
using System.Text.Json.Serialization;

namespace AegisVMCore.Controller;

public static class FirmwareExperimentPlanner
{
    private static readonly JsonSerializerOptions ConfigJsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public static FirmwareExperimentPlan CreateDefaultPlan()
    {
        var memory = new[]
        {
            new FirmwareMemoryRegion("null-guard", FirmwareMemoryRegionKind.Reserved, 0x00000000, 0x00001000, "none", "Catch null references and low-memory mistakes."),
            new FirmwareMemoryRegion("low-ram", FirmwareMemoryRegionKind.Ram, 0x00001000, 0x0009F000, "rw", "Conventional low memory below EBDA/VGA legacy ranges."),
            new FirmwareMemoryRegion("legacy-hole", FirmwareMemoryRegionKind.Reserved, 0x000A0000, 0x00060000, "trap", "Legacy VGA/option ROM area; reserved for later device modeling."),
            new FirmwareMemoryRegion("main-ram", FirmwareMemoryRegionKind.Ram, 0x00100000, 0x1FF00000, "rwx-initial", "Initial RAM region for firmware and loader experiments."),
            new FirmwareMemoryRegion("acpi-tables", FirmwareMemoryRegionKind.Acpi, 0x1FF00000, 0x00020000, "ro", "RSDP/XSDT/FADT/MADT/MCFG placement research."),
            new FirmwareMemoryRegion("pci-mmio", FirmwareMemoryRegionKind.PciMmio, 0xE0000000, 0x10000000, "trap", "PCI enhanced configuration/MMIO aperture placeholder."),
            new FirmwareMemoryRegion("local-apic", FirmwareMemoryRegionKind.Apic, 0xFEE00000, 0x00100000, "trap", "Local APIC MMIO range placeholder."),
            new FirmwareMemoryRegion("io-apic", FirmwareMemoryRegionKind.Apic, 0xFEC00000, 0x00001000, "trap", "I/O APIC MMIO range placeholder."),
            new FirmwareMemoryRegion("firmware-rom", FirmwareMemoryRegionKind.FirmwareRom, 0xFFF00000, 0x00100000, "rx", "Top-of-4GB reset-vector firmware mapping research.")
        };

        var devices = new[]
        {
            new FirmwareDeviceRequirement("reset-vector firmware mapping", "firmware", "UEFI entry", "design", ["Map OVMF code read-only and provide a private vars image later."]),
            new FirmwareDeviceRequirement("serial debug port", "diagnostics", "early logs", "planned", ["Prefer COM1 and debug I/O 0xE9 for first firmware traces."]),
            new FirmwareDeviceRequirement("ACPI RSDP/XSDT/FADT", "firmware tables", "OS handoff", "research", ["Needed before real OS boot attempts."]),
            new FirmwareDeviceRequirement("MADT/local APIC", "interrupts", "multiprocessor/interrupt discovery", "research", ["Start with one vCPU and a conservative MADT."]),
            new FirmwareDeviceRequirement("PIT/HPET or paravirtual timer", "timers", "firmware waits and OS timing", "research", ["Implement the smallest deterministic timer model first."]),
            new FirmwareDeviceRequirement("PCI root complex", "bus", "boot device discovery", "research", ["Needed for standard firmware device enumeration."]),
            new FirmwareDeviceRequirement("boot block device", "storage", "installer/media boot", "not-yet", ["Do not add disk emulation in Phase 8."]),
            new FirmwareDeviceRequirement("framebuffer", "display", "firmware UI", "not-yet", ["Prefer serial diagnostics before graphics."])
        };

        var roadmap = new[]
        {
            "Validate firmware code and variable-store paths.",
            "Create firmware memory map without entering guest.",
            "Map OVMF code as read-only guest physical memory.",
            "Create a private writable variables image per experiment.",
            "Seed vCPU reset state for firmware entry.",
            "Add serial/debug I/O logging.",
            "Add minimal ACPI table generation.",
            "Add APIC and timer traps.",
            "Attempt firmware entry only after tiny guest execution is stable.",
            "Stop at firmware checkpoint logs, not OS boot."
        };

        var diagnostics = new[]
        {
            "firmware.file.missing",
            "firmware.vars.not_writable",
            "memory.map.overlap",
            "acpi.rsdp.missing",
            "apic.mmio.unhandled",
            "timer.access.unhandled",
            "pci.config.unhandled",
            "firmware.reset_vector.invalid",
            "firmware.triple_fault",
            "firmware.no_debug_output"
        };

        var config = new FirmwareExperimentConfig(
            "aegisvmcore.firmware.v0",
            FirmwareBootMode.Uefi,
            "",
            null,
            null,
            512,
            "aegis-q35-research",
            ["cdrom"],
            EnableSerialLog: true,
            EnableDebugIoPort: true,
            ReadOnlyFirmwareCode: true);

        return new FirmwareExperimentPlan(
            "AegisVMCore Phase 8 firmware experiment",
            FirmwareBootMode.Uefi,
            memory,
            devices,
            roadmap,
            diagnostics,
            config);
    }

    public static FirmwareValidationResult ValidateConfigFile(string path)
    {
        var errors = new List<string>();
        var warnings = new List<string>();

        if (!File.Exists(path))
        {
            return new FirmwareValidationResult(false, [$"Config file not found: {path}"], warnings);
        }

        FirmwareExperimentConfig? config;
        try
        {
            var json = File.ReadAllText(path);
            config = JsonSerializer.Deserialize<FirmwareExperimentConfig>(json, ConfigJsonOptions);
        }
        catch (Exception ex)
        {
            return new FirmwareValidationResult(false, [$"Config parse failed: {ex.Message}"], warnings);
        }

        if (config is null)
        {
            return new FirmwareValidationResult(false, ["Config parsed to null."], warnings);
        }

        if (config.SchemaVersion != "aegisvmcore.firmware.v0")
        {
            errors.Add("schemaVersion must be aegisvmcore.firmware.v0.");
        }

        if (config.BootMode == FirmwareBootMode.Uefi && string.IsNullOrWhiteSpace(config.FirmwareCodePath))
        {
            errors.Add("UEFI experiments require firmwareCodePath.");
        }

        if (!string.IsNullOrWhiteSpace(config.FirmwareCodePath) && !File.Exists(config.FirmwareCodePath))
        {
            warnings.Add($"Firmware code path does not exist on this host: {config.FirmwareCodePath}");
        }

        if (!string.IsNullOrWhiteSpace(config.FirmwareVarsTemplatePath) && !File.Exists(config.FirmwareVarsTemplatePath))
        {
            warnings.Add($"Firmware variables template path does not exist on this host: {config.FirmwareVarsTemplatePath}");
        }

        if (config.GuestMemoryMb < 128)
        {
            errors.Add("guestMemoryMb must be at least 128 for firmware research.");
        }

        if (config.GuestMemoryMb > 4096)
        {
            warnings.Add("guestMemoryMb is above the Phase 8 recommended limit of 4096.");
        }

        if (config.BootDevices.Count == 0)
        {
            errors.Add("At least one boot device must be listed.");
        }

        return new FirmwareValidationResult(errors.Count == 0, errors, warnings);
    }

    public static FirmwareBootEvent CreateSampleBootEvent()
    {
        return new FirmwareBootEvent(
            DateTimeOffset.UtcNow,
            "firmware-plan",
            "info",
            "firmware.memory_map.created",
            "Phase 8 firmware memory map was generated for review.",
            new Dictionary<string, object?>
            {
                ["bootMode"] = "UEFI",
                ["machineModel"] = "aegis-q35-research"
            });
    }
}
