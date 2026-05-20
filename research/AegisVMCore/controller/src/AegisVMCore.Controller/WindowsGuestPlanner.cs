using System.Text.Json;

namespace AegisVMCore.Controller;

public static class WindowsGuestPlanner
{
    public static AegisWindowsGuestCompatibilityPlan CreateDefaultPlan()
    {
        return new AegisWindowsGuestCompatibilityPlan(
            "AegisVMCore Phase 14 Windows guest compatibility research",
            "aegisvmcore.windowsGuest.v0",
            [
                AegisWindowsGuestTarget.WindowsPe,
                AegisWindowsGuestTarget.Windows10,
                AegisWindowsGuestTarget.Windows11,
                AegisWindowsGuestTarget.WindowsServer
            ],
            CreateChecklist(),
            CreateUefiBootConfig(),
            CreateAcpiPlan(),
            CreateInterruptTimerPlan(),
            CreateHypervEnlightenmentPlan(),
            CreateStoragePlan(),
            CreateNetworkPlan(),
            CreateDisplayPlan(),
            CreateBootLoggingStrategy(),
            CreateBugCheckCapturePlan(),
            CreateRequiredVirtualHardware(),
            CreateCodingOrder(),
            CreateTestingChecklist(),
            CreateKnownBlockers());
    }

    public static AegisWindowsGuestSmokeResult RunSmokeTests()
    {
        var plan = CreateDefaultPlan();
        var tests = new List<AegisWindowsGuestTestResult>();
        var events = new List<AegisWindowsGuestEvent>();

        tests.Add(new AegisWindowsGuestTestResult(
            "checklist-covers-required-categories",
            RequiredCategories().All(category => plan.Checklist.Any(item => string.Equals(item.Category, category, StringComparison.OrdinalIgnoreCase))),
            $"Checklist has {plan.Checklist.Count} items."));

        tests.Add(new AegisWindowsGuestTestResult(
            "uefi-boot-manager-path-defined",
            plan.Uefi.FirmwareMode == AegisWindowsFirmwareMode.UefiOnly &&
            plan.Uefi.BootManagerPath.Contains("bootmgfw.efi", StringComparison.OrdinalIgnoreCase),
            plan.Uefi.BootManagerPath));

        var requiredTables = new[] { "RSDP", "XSDT", "FADT", "DSDT", "MADT", "HPET", "MCFG", "SSDT" };
        tests.Add(new AegisWindowsGuestTestResult(
            "acpi-required-tables-listed",
            requiredTables.All(signature => plan.Acpi.Tables.Any(table => string.Equals(table.Signature, signature, StringComparison.OrdinalIgnoreCase))),
            string.Join(", ", plan.Acpi.Tables.Select(table => table.Signature))));

        tests.Add(new AegisWindowsGuestTestResult(
            "xapic-first-x2apic-gated",
            plan.InterruptsAndTimers.InitialInterruptMode == AegisWindowsInterruptMode.XApicFirst &&
            plan.InterruptsAndTimers.ResearchModes.Contains(AegisWindowsInterruptMode.X2ApicResearch),
            $"Initial={plan.InterruptsAndTimers.InitialInterruptMode}; research={string.Join(",", plan.InterruptsAndTimers.ResearchModes)}"));

        tests.Add(new AegisWindowsGuestTestResult(
            "storage-has-bootable-fallback",
            plan.Storage.InitialModel == AegisWindowsStorageControllerModel.AhciSataFallback &&
            plan.Storage.BootableWithoutExtraDriver,
            $"{plan.Storage.InitialModel}: {plan.Storage.DriverRequirement}"));

        tests.Add(new AegisWindowsGuestTestResult(
            "network-optional-for-first-boot",
            plan.Network.NetworkOptionalForFirstBoot &&
            plan.Network.CompatibilityRules.Any(rule => rule.Contains("optional", StringComparison.OrdinalIgnoreCase)),
            $"{plan.Network.InitialModel}: optional={plan.Network.NetworkOptionalForFirstBoot}"));

        tests.Add(new AegisWindowsGuestTestResult(
            "display-has-gop-framebuffer-fallback",
            plan.Display.InitialModel == AegisWindowsDisplayAdapterModel.UefiGopFramebuffer &&
            plan.Display.CompatibilityRules.Any(rule => rule.Contains("basic display", StringComparison.OrdinalIgnoreCase)),
            plan.Display.ResolutionPolicy));

        tests.Add(new AegisWindowsGuestTestResult(
            "boot-logging-captures-bugcheck-path",
            plan.BootLogging.KernelDebugOptions.Any(option => option.Contains("BCDEdit", StringComparison.OrdinalIgnoreCase)) &&
            plan.BugCheckCapture.CapturedFields.Any(field => field.Contains("bug check code", StringComparison.OrdinalIgnoreCase)),
            "Boot logging and bugcheck fields are modeled."));

        tests.Add(new AegisWindowsGuestTestResult(
            "hyperv-enlightenments-disabled-until-baseline-boots",
            !plan.HypervEnlightenments.AdvertiseHvVendorInitially &&
            plan.HypervEnlightenments.GatingRules.Count > 0,
            "HV#1 is gated behind baseline boot stability."));

        events.Add(CreateEvent("windows_guest.compatibility.plan_created", "info", new Dictionary<string, object?>
        {
            ["targets"] = plan.TargetOrder.Select(target => target.ToString()).ToArray(),
            ["checklistItems"] = plan.Checklist.Count
        }));
        events.Add(CreateEvent("windows_guest.uefi.configured", "info", new Dictionary<string, object?>
        {
            ["firmwareMode"] = plan.Uefi.FirmwareMode.ToString(),
            ["secureBootMode"] = plan.Uefi.SecureBootMode.ToString(),
            ["bootManagerPath"] = plan.Uefi.BootManagerPath
        }));
        events.Add(CreateEvent("windows_guest.acpi.validation_planned", "info", new Dictionary<string, object?>
        {
            ["tables"] = plan.Acpi.Tables.Select(table => table.Signature).ToArray()
        }));
        events.Add(CreateEvent("windows_guest.failure_capture.planned", "info", new Dictionary<string, object?>
        {
            ["signals"] = plan.BugCheckCapture.DetectionSignals.Count,
            ["fields"] = plan.BugCheckCapture.CapturedFields.Count
        }));

        return new AegisWindowsGuestSmokeResult(
            "AegisVMCore Phase 14 Windows guest compatibility smoke",
            plan,
            tests,
            events);
    }

    public static AegisWindowsGuestEvent CreateSampleEvent()
    {
        return CreateEvent("windows_guest.boot.stage", "info", new Dictionary<string, object?>
        {
            ["vmId"] = "vm.windows-lab",
            ["stage"] = AegisWindowsBootStage.BootManager.ToString(),
            ["phase"] = "phase-14-harness"
        });
    }

    public static AegisWindowsGuestConfigValidation ValidateConfigFile(string configPath)
    {
        var errors = new List<string>();
        if (!File.Exists(configPath))
        {
            return new AegisWindowsGuestConfigValidation(configPath, false, ["Config file does not exist."]);
        }

        try
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(configPath));
            var root = doc.RootElement;
            Require(root, "schemaVersion", errors);
            Require(root, "vmId", errors);
            Require(root, "targetGuest", errors);
            Require(root, "uefi", errors);
            Require(root, "acpi", errors);
            Require(root, "interruptsAndTimers", errors);
            Require(root, "storage", errors);
            Require(root, "network", errors);
            Require(root, "display", errors);
            Require(root, "bootDiagnostics", errors);
            Require(root, "failureCapture", errors);

            if (root.TryGetProperty("schemaVersion", out var schema) &&
                schema.GetString() != "aegisvmcore.windowsGuest.v0")
            {
                errors.Add("schemaVersion must be aegisvmcore.windowsGuest.v0.");
            }
        }
        catch (Exception ex)
        {
            errors.Add(ex.Message);
        }

        return new AegisWindowsGuestConfigValidation(configPath, errors.Count == 0, errors);
    }

    private static IReadOnlyList<string> RequiredCategories()
    {
        return
        [
            "uefi",
            "acpi",
            "interrupts",
            "timers",
            "storage",
            "network",
            "display",
            "diagnostics",
            "failure-capture"
        ];
    }

    private static IReadOnlyList<AegisWindowsCompatibilityChecklistItem> CreateChecklist()
    {
        return
        [
            Pass("uefi.boot-manager", "uefi", "UEFI firmware can reach Windows Boot Manager.", "Track bootmgfw.efi load attempt and EFI status."),
            Warning("uefi.secure-boot", "uefi", "Secure Boot and TPM are required for a realistic Windows 11 path.", "Disabled for early research; enable only after OVMF variables and TPM model are stable."),
            Pass("acpi.tables", "acpi", "RSDP, XSDT, FADT, DSDT, MADT, HPET, MCFG, and SSDT are declared.", "Validate checksums and revision-specific fields before guest entry."),
            Pass("interrupts.xapic", "interrupts", "xAPIC-compatible interrupt routing exists before x2APIC research.", "Start with conservative APIC behavior and log interrupt storms."),
            Pass("timers.baseline", "timers", "ACPI PM timer, HPET, LAPIC timer, and TSC policy are modeled.", "Detect timer calibration hangs and unexpected TSC changes."),
            Pass("storage.ahci", "storage", "AHCI/SATA fallback exists for first installer boot.", "Use virtio storage only with explicit driver ISO and install path."),
            Warning("network.optional", "network", "Networking is optional for first boot and driver-dependent later.", "Start without networking or use fallback adapter before virtio-net."),
            Pass("display.gop", "display", "UEFI GOP/basic framebuffer fallback exists.", "Capture blank-screen and mode-set failures."),
            Pass("diagnostics.boot", "diagnostics", "Firmware, boot manager, serial, bootlog, and kernel debug plans are defined.", "Correlate host event timeline with guest boot stages."),
            Pass("failure.bsod", "failure-capture", "Bugcheck and boot-loop capture fields are defined.", "Capture stop code, parameters, stage, and recent device events.")
        ];
    }

    private static AegisWindowsUefiBootConfig CreateUefiBootConfig()
    {
        return new AegisWindowsUefiBootConfig(
            AegisWindowsFirmwareMode.UefiOnly,
            "firmware/ovmf/OVMF_CODE.fd",
            "runtime/{vmId}/firmware/OVMF_VARS.fd",
            AegisWindowsSecureBootMode.DisabledForEarlyResearch,
            RequiresTpmForWindows11Research: true,
            "\\EFI\\Microsoft\\Boot\\bootmgfw.efi",
            [
                "GetTime",
                "SetTime",
                "ResetSystem",
                "GetVariable",
                "SetVariable",
                "GetMemoryMap",
                "ExitBootServices",
                "LoadImage",
                "StartImage"
            ],
            [
                "EFI loaded image protocol",
                "EFI device path protocol",
                "EFI graphics output protocol",
                "EFI block IO protocol",
                "EFI simple file system protocol",
                "EFI simple text input protocol",
                "EFI simple text output protocol"
            ],
            [
                "Log firmware entry and exit status.",
                "Log EFI memory map digest before ExitBootServices.",
                "Log selected boot device and Windows Boot Manager path.",
                "Log every firmware reset request."
            ]);
    }

    private static AegisWindowsAcpiValidationPlan CreateAcpiPlan()
    {
        return new AegisWindowsAcpiValidationPlan(
            [
                Table("RSDP", true, "ACPI root pointer must be discoverable from UEFI configuration table.", "Windows loader cannot find ACPI root."),
                Table("XSDT", true, "Must point to all required system description tables with valid checksums.", "Windows ACPI parser fails early."),
                Table("FADT", true, "Must expose fixed ACPI control data, PM timer policy, reset register, and DSDT pointer.", "Power/reset/timer behavior is undefined."),
                Table("DSDT", true, "Namespace must describe motherboard devices, PCI root, power button, and fixed resources.", "PnP enumeration or power management fails."),
                Table("MADT", true, "Must describe local APICs, IOAPICs, and interrupt overrides accurately.", "Interrupt routing fails or boot hangs."),
                Table("HPET", true, "Must match timer device implementation when HPET is exposed.", "Timer calibration may hang."),
                Table("MCFG", true, "Required when PCI Express enhanced configuration is exposed.", "PCI enumeration may fall back or fail."),
                Table("SSDT", false, "Use for optional synthetic devices after base tables are stable.", "Optional device-specific features fail.")
            ],
            [
                "Expose a single PCI root first.",
                "Avoid laptop battery and modern standby objects in early desktop VM profile.",
                "Use deterministic device names and hardware IDs.",
                "Keep AML minimal and auditable."
            ],
            [
                "Validate every table checksum.",
                "Validate every table length before exposing it to the guest.",
                "Generate a stable ACPI table digest for boot diagnostics.",
                "Reject configs that expose unsupported timer or interrupt resources."
            ],
            [
                "Expose _OSC only after PCIe native control behavior is understood.",
                "Do not claim control for features the virtual PCI bus cannot implement.",
                "Log _OSC support and control masks when implemented."
            ]);
    }

    private static AegisWindowsInterruptTimerCompatibilityPlan CreateInterruptTimerPlan()
    {
        return new AegisWindowsInterruptTimerCompatibilityPlan(
            AegisWindowsInterruptMode.XApicFirst,
            [
                AegisWindowsInterruptMode.X2ApicResearch,
                AegisWindowsInterruptMode.HypervSynicResearch
            ],
            [
                AegisWindowsTimerSource.AcpiPmTimer,
                AegisWindowsTimerSource.Hpet,
                AegisWindowsTimerSource.LocalApicTimer,
                AegisWindowsTimerSource.TscDeadlineResearch,
                AegisWindowsTimerSource.HypervSyntheticTimerResearch
            ],
            [
                "Start with xAPIC and IOAPIC routing before x2APIC.",
                "Keep timer frequency and interrupt injection deterministic.",
                "Do not expose synthetic timers until the HV#1 CPUID and MSR surface is implemented.",
                "Add boot option experiments for x2APIC and platform tick only in disposable guests."
            ],
            [
                "windows_guest.interrupt.unhandled",
                "windows_guest.interrupt.storm",
                "windows_guest.timer.calibration_timeout",
                "windows_guest.timer.drift",
                "windows_guest.apic.eoi_missing"
            ]);
    }

    private static AegisWindowsHypervEnlightenmentPlan CreateHypervEnlightenmentPlan()
    {
        return new AegisWindowsHypervEnlightenmentPlan(
            AdvertiseHvVendorInitially: false,
            CandidateFeatures:
            [
                "HV#1 CPUID vendor interface",
                "Hypercall page",
                "Reference TSC page",
                "Synthetic interrupt controller",
                "Synthetic timers",
                "Relaxed timing",
                "VP runtime counters"
            ],
            GatingRules:
            [
                "Do not advertise HV#1 until baseline Windows PE or installer boot works without it.",
                "Implement CPUID leaves before exposing any Hyper-V MSRs.",
                "Expose one enlightenment at a time with boot trace comparison.",
                "Disable an enlightenment automatically after a repeatable bugcheck or boot hang."
            ],
            Diagnostics:
            [
                "windows_guest.hyperv.cpuid_advertised",
                "windows_guest.hyperv.msr_read",
                "windows_guest.hyperv.msr_write",
                "windows_guest.hyperv.hypercall",
                "windows_guest.hyperv.enlightenment_disabled"
            ]);
    }

    private static AegisWindowsStorageCompatibilityPlan CreateStoragePlan()
    {
        return new AegisWindowsStorageCompatibilityPlan(
            AegisWindowsStorageControllerModel.AhciSataFallback,
            BootableWithoutExtraDriver: true,
            "AHCI/SATA fallback should boot Windows installer with inbox drivers; virtio-scsi requires a driver ISO.",
            "Attach virtio-win ISO only when testing virtio storage. Do not require it for first boot.",
            [
                "Use AHCI/SATA for the first Windows PE and installer boot target.",
                "Keep virtio-scsi and virtio-blk as performance tracks after driver ISO handling is reliable.",
                "Log every storage command, timeout, reset, flush, and sense/status result.",
                "Never expose a virtual disk as both AHCI and virtio simultaneously."
            ],
            [
                "Installer does not see a disk.",
                "Boot Manager returns inaccessible boot device.",
                "Storage command timeout during PnP.",
                "Guest writes stop without flush completion.",
                "Bugcheck 0x7B INACCESSIBLE_BOOT_DEVICE."
            ]);
    }

    private static AegisWindowsNetworkCompatibilityPlan CreateNetworkPlan()
    {
        return new AegisWindowsNetworkCompatibilityPlan(
            AegisWindowsNetworkAdapterModel.E1000Fallback,
            NetworkOptionalForFirstBoot: true,
            "Network should be absent or fallback-model first; virtio-net requires a Windows driver.",
            [
                "Networking is optional for first boot.",
                "Do not block Windows boot on networking.",
                "Start with no NIC or one fallback NIC until storage and display are stable.",
                "Use virtio-net only with explicit driver ISO and device ID compatibility review.",
                "Log DHCP, link status, device reset, and packet queue errors separately."
            ],
            [
                "Unknown network device in Device Manager.",
                "No link state after driver install.",
                "DHCP timeout.",
                "Network interrupt storm.",
                "NDIS driver load failure."
            ]);
    }

    private static AegisWindowsDisplayFallbackPlan CreateDisplayPlan()
    {
        return new AegisWindowsDisplayFallbackPlan(
            AegisWindowsDisplayAdapterModel.UefiGopFramebuffer,
            "Expose a conservative GOP framebuffer first, then keep a basic display path after ExitBootServices.",
            [
                "Windows setup must have a basic display path before any accelerated graphics research.",
                "Use fixed low-resolution modes first: 1024x768 and 1280x720.",
                "Log mode sets, framebuffer address, stride, format, and dirty-region updates.",
                "Treat virtio-gpu and DirectX-backed synthetic display as later research tracks."
            ],
            [
                "Firmware output works but Windows display goes blank.",
                "Mode set request uses unsupported pixel format.",
                "Framebuffer address conflicts with RAM or MMIO map.",
                "Setup UI appears but input/display update path stalls."
            ]);
    }

    private static AegisWindowsBootLoggingStrategy CreateBootLoggingStrategy()
    {
        return new AegisWindowsBootLoggingStrategy(
            FirmwareLogs:
            [
                "Firmware entry timestamp.",
                "EFI memory map digest.",
                "Boot device and boot file path.",
                "ExitBootServices status.",
                "ResetSystem reason."
            ],
            BootManagerLogs:
            [
                "Windows Boot Manager path.",
                "BCD store presence.",
                "Selected boot entry.",
                "Winload handoff marker when observable."
            ],
            KernelDebugOptions:
            [
                "BCDEdit bootlog can create %WINDIR%\\Ntbtlog.txt in prepared guests.",
                "BCDEdit /debug can enable kernel debugging for a selected boot entry in prepared lab images.",
                "EMS/serial output is a research option for server-style guests.",
                "Host logs should correlate guest debug settings with VM runtime ID."
            ],
            GuestArtifacts:
            [
                "%WINDIR%\\Ntbtlog.txt when bootlog is enabled.",
                "MEMORY.DMP or minidump when crash dumps are configured.",
                "Setup logs from Windows PE or installer media.",
                "Guest event logs after first successful boot."
            ],
            HostCorrelationFields:
            [
                "vmId",
                "bootAttemptId",
                "firmwareDigest",
                "acpiDigest",
                "deviceModelVersion",
                "lastBootStage",
                "lastVmExitReason",
                "lastDeviceEvent"
            ]);
    }

    private static AegisWindowsBugCheckCapturePlan CreateBugCheckCapturePlan()
    {
        return new AegisWindowsBugCheckCapturePlan(
            DetectionSignals:
            [
                "Guest writes bugcheck text to display or serial diagnostics.",
                "Guest stops with repeated shutdown/triple-fault pattern.",
                "Guest creates dump artifact after reboot.",
                "Host detects boot-loop stage regression.",
                "Kernel debugger connection reports stop code in prepared lab images."
            ],
            CapturedFields:
            [
                "bug check code",
                "bug check parameter 1",
                "bug check parameter 2",
                "bug check parameter 3",
                "bug check parameter 4",
                "last boot stage",
                "last VM exit reason",
                "last ACPI table digest",
                "recent storage events",
                "recent interrupt/timer events"
            ],
            DumpStrategy:
            [
                "Prefer guest-created dumps after the storage stack is reliable.",
                "Do not scrape arbitrary guest memory by default.",
                "Keep host crash bundles metadata-first unless the user enables a dedicated debug mode.",
                "Use WinDbg analysis outside the hypervisor path."
            ],
            SafetyRules:
            [
                "Do not auto-retry a boot loop indefinitely.",
                "Stop after a configured failure count and preserve logs.",
                "Never hide or bypass Windows driver-signing or security failures.",
                "Do not implement stealth or anti-detection behavior."
            ]);
    }

    private static IReadOnlyList<string> CreateRequiredVirtualHardware()
    {
        return
        [
            "x86_64 CPU model with stable CPUID policy.",
            "UEFI firmware with persistent variable store.",
            "ACPI RSDP/XSDT/FADT/DSDT/MADT/HPET/MCFG tables.",
            "SMBIOS table.",
            "xAPIC and IOAPIC routing.",
            "ACPI PM timer, HPET, LAPIC timer, and stable TSC policy.",
            "PCI root bus and config space.",
            "AHCI/SATA storage controller for first boot.",
            "Optional virtio-scsi or virtio-blk with driver ISO later.",
            "Optional fallback network adapter; virtio-net later with driver ISO.",
            "UEFI GOP framebuffer and basic display path.",
            "PS/2 or USB HID input research path.",
            "Power button and reset behavior.",
            "Serial or debug output path for diagnostics."
        ];
    }

    private static IReadOnlyList<string> CreateCodingOrder()
    {
        return
        [
            "Add Windows guest compatibility models and schema.",
            "Add UEFI/OVMF config validation for Windows boot settings.",
            "Add ACPI table manifest generator and checksum validator.",
            "Add MADT interrupt topology validator.",
            "Add timer exposure validator for ACPI PM timer, HPET, and LAPIC timer.",
            "Add AHCI/SATA boot-device compatibility model.",
            "Add basic GOP framebuffer mode manifest.",
            "Add Windows boot stage event model.",
            "Add bugcheck/failure capture event model.",
            "Add Windows PE boot experiment before full installer boot.",
            "Add Windows installer boot experiment with AHCI disk.",
            "Add virtio driver ISO attachment research.",
            "Add Hyper-V enlightenment experiments one feature at a time.",
            "Add Windows 11 TPM/Secure Boot research after Windows 10/PE path is stable."
        ];
    }

    private static IReadOnlyList<string> CreateTestingChecklist()
    {
        return
        [
            "Windows guest schema parses.",
            "Sample Windows guest config parses.",
            "Required compatibility checklist categories are present.",
            "UEFI boot manager path is defined.",
            "Required ACPI tables are listed.",
            "xAPIC-first and x2APIC-gated plan is present.",
            "AHCI/SATA fallback is bootable without additional driver ISO.",
            "Networking is optional for first boot.",
            "UEFI GOP/basic display fallback is present.",
            "Boot logging and bugcheck capture fields are present.",
            "Hyper-V enlightenments are disabled until baseline boot works.",
            "Production app remains isolated from AegisVMCore."
        ];
    }

    private static IReadOnlyList<string> CreateKnownBlockers()
    {
        return
        [
            "Windows is sensitive to ACPI, APIC, timer, PCI, storage, and reset correctness.",
            "Windows 11 compatibility needs Secure Boot and TPM research after baseline boot.",
            "Virtio storage and network require Windows drivers and driver-signing compatibility.",
            "Hyper-V enlightenments require a precise HV#1 CPUID/MSR/hypercall surface.",
            "A blank display after ExitBootServices can hide a working boot path without serial/kernel diagnostics.",
            "Bugcheck capture is limited until guest dump storage and debug settings are configured.",
            "No GPU passthrough, advanced graphics acceleration, stealth behavior, or production QEMU replacement is included."
        ];
    }

    private static AegisWindowsAcpiTableRequirement Table(string signature, bool required, string validationRule, string failureImpact)
    {
        return new AegisWindowsAcpiTableRequirement(signature, required, [validationRule], failureImpact);
    }

    private static AegisWindowsCompatibilityChecklistItem Pass(string id, string category, string requirement, string diagnostic)
    {
        return new AegisWindowsCompatibilityChecklistItem(id, category, AegisWindowsCompatibilityStatus.Pass, requirement, diagnostic);
    }

    private static AegisWindowsCompatibilityChecklistItem Warning(string id, string category, string requirement, string diagnostic)
    {
        return new AegisWindowsCompatibilityChecklistItem(id, category, AegisWindowsCompatibilityStatus.Warning, requirement, diagnostic);
    }

    private static AegisWindowsGuestEvent CreateEvent(string eventName, string severity, IReadOnlyDictionary<string, object?> fields)
    {
        return new AegisWindowsGuestEvent(DateTimeOffset.UtcNow, "windows_guest", eventName, severity, fields);
    }

    private static void Require(JsonElement root, string propertyName, List<string> errors)
    {
        if (!root.TryGetProperty(propertyName, out _))
        {
            errors.Add($"Missing required property: {propertyName}.");
        }
    }
}
