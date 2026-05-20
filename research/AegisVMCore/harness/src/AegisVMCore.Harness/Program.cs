using System.Text.Json;
using System.Text.Json.Serialization;
using AegisVMCore.Controller;

var root = FindResearchRoot(AppContext.BaseDirectory);
var runId = Guid.NewGuid().ToString("n")[..12];
var logger = JsonlLogWriter.CreateDefault(root, runId);

try
{
    var command = args.FirstOrDefault()?.ToLowerInvariant() ?? "help";

    return command switch
    {
        "diagnostics" => await RunDiagnosticsAsync(logger, runId),
        "schema-check" => await RunSchemaCheckAsync(root, logger, runId),
        "write-sample-log" => await WriteSampleLogAsync(logger, runId),
        "driver-version" => await RunDriverVersionAsync(logger, runId),
        "driver-caps" => await RunDriverCapsAsync(logger, runId),
        "driver-telemetry" => await RunDriverTelemetryAsync(logger, runId),
        "tiny-guest-plan" => await RunTinyGuestPlanAsync(logger, runId),
        "lab-smoke" => await RunLabSmokeAsync(args.Skip(1).ToArray(), logger, runId),
        "firmware-plan" => await RunFirmwarePlanAsync(logger, runId),
        "firmware-schema-check" => await RunFirmwareSchemaCheckAsync(root, args.Skip(1).ToArray(), logger, runId),
        "boot-event-sample" => await RunBootEventSampleAsync(logger, runId),
        "linux-boot-plan" => await RunLinuxBootPlanAsync(args.Skip(1).ToArray(), logger, runId),
        "linux-schema-check" => await RunLinuxSchemaCheckAsync(root, args.Skip(1).ToArray(), logger, runId),
        "inspect-bzimage" or "linux-inspect-bzimage" => await RunInspectBzImageAsync(args.Skip(1).ToArray(), logger, runId),
        "linux-boot-event-sample" => await RunLinuxBootEventSampleAsync(logger, runId),
        "hardware-plan" or "virtual-hardware-plan" => await RunVirtualHardwarePlanAsync(logger, runId),
        "hardware-schema-check" or "virtual-hardware-schema-check" => await RunVirtualHardwareSchemaCheckAsync(root, args.Skip(1).ToArray(), logger, runId),
        "hardware-smoke" or "virtual-hardware-smoke" => await RunVirtualHardwareSmokeAsync(logger, runId),
        "device-event-sample" => await RunDeviceEventSampleAsync(logger, runId),
        "storage-plan" => await RunStoragePlanAsync(logger, runId),
        "storage-schema-check" => await RunStorageSchemaCheckAsync(root, args.Skip(1).ToArray(), logger, runId),
        "storage-smoke" => await RunStorageSmokeAsync(logger, runId),
        "storage-event-sample" => await RunStorageEventSampleAsync(logger, runId),
        "network-plan" => await RunNetworkPlanAsync(logger, runId),
        "network-schema-check" => await RunNetworkSchemaCheckAsync(root, args.Skip(1).ToArray(), logger, runId),
        "network-smoke" => await RunNetworkSmokeAsync(logger, runId),
        "network-event-sample" => await RunNetworkEventSampleAsync(logger, runId),
        "guest-tools-plan" => await RunGuestToolsPlanAsync(logger, runId),
        "guest-tools-schema-check" => await RunGuestToolsSchemaCheckAsync(root, args.Skip(1).ToArray(), logger, runId),
        "guest-tools-smoke" => await RunGuestToolsSmokeAsync(logger, runId),
        "guest-tools-event-sample" => await RunGuestToolsEventSampleAsync(logger, runId),
        "windows-guest-plan" => await RunWindowsGuestPlanAsync(logger, runId),
        "windows-guest-schema-check" => await RunWindowsGuestSchemaCheckAsync(root, args.Skip(1).ToArray(), logger, runId),
        "windows-guest-smoke" => await RunWindowsGuestSmokeAsync(logger, runId),
        "windows-guest-event-sample" => await RunWindowsGuestEventSampleAsync(logger, runId),
        "display-plan" => await RunDisplayPlanAsync(logger, runId),
        "display-schema-check" => await RunDisplaySchemaCheckAsync(root, args.Skip(1).ToArray(), logger, runId),
        "display-smoke" => await RunDisplaySmokeAsync(logger, runId),
        "display-event-sample" => await RunDisplayEventSampleAsync(logger, runId),
        "reliability-plan" => await RunReliabilityPlanAsync(logger, runId),
        "reliability-schema-check" => await RunReliabilitySchemaCheckAsync(root, args.Skip(1).ToArray(), logger, runId),
        "reliability-smoke" => await RunReliabilitySmokeAsync(logger, runId),
        "reliability-event-sample" => await RunReliabilityEventSampleAsync(logger, runId),
        "load-unload" => await RunLoadUnloadAsync(args.Skip(1).ToArray(), logger, runId),
        "help" or "--help" or "-h" => PrintHelp(),
        _ => UnknownCommand(command)
    };
}
catch (Exception ex)
{
    await logger.WriteAsync(Event(runId, "harness", "aegisvmcore.harness.failed", "error", new Dictionary<string, object?>
    {
        ["error"] = ex.Message,
        ["type"] = ex.GetType().FullName
    }));

    Console.Error.WriteLine(ex.Message);
    return 1;
}

static async Task<int> RunDiagnosticsAsync(JsonlLogWriter logger, string runId)
{
    var report = await HostDiagnostics.CollectAsync();
    await logger.WriteAsync(Event(runId, "harness", "aegisvmcore.harness.diagnostics", "info", new Dictionary<string, object?>
    {
        ["report"] = report
    }));

    Console.WriteLine(JsonSerializer.Serialize(report, IndentedJson()));
    Console.WriteLine($"Log: {logger.PathOnDisk}");
    return 0;
}

static async Task<int> RunSchemaCheckAsync(string root, JsonlLogWriter logger, string runId)
{
    var requiredFiles = new[]
    {
        "README.md",
        "specs/aegisvmcore-driver-ioctl.md",
        "specs/aegisvmcore-adapter-contract.md",
        "specs/aegisvmcore-telemetry-events.md",
        "specs/aegisvmcore-firmware-config.schema.json",
        "specs/aegisvmcore-linux-boot.schema.json",
        "specs/aegisvmcore-virtual-hardware.schema.json",
        "specs/aegisvmcore-storage.schema.json",
        "specs/aegisvmcore-network.schema.json",
        "specs/aegisvmcore-guest-tools.schema.json",
        "specs/aegisvmcore-windows-guest.schema.json",
        "specs/aegisvmcore-display.schema.json",
        "specs/aegisvmcore-reliability.schema.json",
        "docs/test-harness-plan.md",
        "docs/driver-usermode-boundary.md",
        "docs/phase-10/01-updated-architecture.md",
        "docs/phase-11/01-storage-architecture.md",
        "docs/phase-12/01-networking-architecture.md",
        "docs/phase-13/01-guest-tools-architecture.md",
        "docs/phase-14/01-windows-support-roadmap.md",
        "docs/phase-15/01-display-architecture.md",
        "docs/phase-16/01-profiling-architecture.md"
    };

    var missing = requiredFiles
        .Select(path => Path.Combine(root, path.Replace('/', Path.DirectorySeparatorChar)))
        .Where(path => !File.Exists(path))
        .ToArray();

    await logger.WriteAsync(Event(runId, "harness", "aegisvmcore.harness.schema_check", missing.Length == 0 ? "info" : "error", new Dictionary<string, object?>
    {
        ["missing"] = missing
    }));

    if (missing.Length > 0)
    {
        Console.Error.WriteLine("Missing required research files:");
        foreach (var path in missing)
        {
            Console.Error.WriteLine(path);
        }

        return 2;
    }

    Console.WriteLine("AegisVMCore research contract files are present.");
    Console.WriteLine($"Log: {logger.PathOnDisk}");
    return 0;
}

static async Task<int> WriteSampleLogAsync(JsonlLogWriter logger, string runId)
{
    await logger.WriteAsync(Event(runId, "harness", "aegisvmcore.harness.sample", "info", new Dictionary<string, object?>
    {
        ["message"] = "Sample AegisVMCore harness event."
    }));

    Console.WriteLine($"Wrote sample log: {logger.PathOnDisk}");
    return 0;
}

static async Task<int> RunDriverVersionAsync(JsonlLogWriter logger, string runId)
{
    if (!DriverClient.IsDriverDevicePresent())
    {
        await logger.WriteAsync(Event(runId, "controller", "aegisvmcore.driver.not_loaded", "warning", new Dictionary<string, object?>
        {
            ["devicePath"] = AegisVmCoreConstants.DevicePath
        }));

        Console.Error.WriteLine("AegisVMCore driver device is not present.");
        Console.WriteLine($"Log: {logger.PathOnDisk}");
        return 2;
    }

    using var client = DriverClient.Open();
    var version = client.QueryVersion();
    await logger.WriteAsync(Event(runId, "controller", "aegisvmcore.driver.version", "info", new Dictionary<string, object?>
    {
        ["version"] = version
    }));

    Console.WriteLine(JsonSerializer.Serialize(version, IndentedJson()));
    Console.WriteLine($"Log: {logger.PathOnDisk}");
    return 0;
}

static async Task<int> RunDriverCapsAsync(JsonlLogWriter logger, string runId)
{
    if (!DriverClient.IsDriverDevicePresent())
    {
        await logger.WriteAsync(Event(runId, "controller", "aegisvmcore.driver.not_loaded", "warning", new Dictionary<string, object?>
        {
            ["devicePath"] = AegisVmCoreConstants.DevicePath
        }));

        Console.Error.WriteLine("AegisVMCore driver device is not present.");
        Console.WriteLine($"Log: {logger.PathOnDisk}");
        return 2;
    }

    using var client = DriverClient.Open();
    var caps = client.QueryDriverHostCapabilities();
    await logger.WriteAsync(Event(runId, "controller", "aegisvmcore.driver.caps", "info", new Dictionary<string, object?>
    {
        ["caps"] = caps
    }));

    Console.WriteLine(JsonSerializer.Serialize(caps, IndentedJson()));
    Console.WriteLine($"Log: {logger.PathOnDisk}");
    return 0;
}

static async Task<int> RunDriverTelemetryAsync(JsonlLogWriter logger, string runId)
{
    if (!DriverClient.IsDriverDevicePresent())
    {
        await logger.WriteAsync(Event(runId, "controller", "aegisvmcore.driver.not_loaded", "warning", new Dictionary<string, object?>
        {
            ["devicePath"] = AegisVmCoreConstants.DevicePath
        }));

        Console.Error.WriteLine("AegisVMCore driver device is not present.");
        Console.WriteLine($"Log: {logger.PathOnDisk}");
        return 2;
    }

    using var client = DriverClient.Open();
    var telemetry = client.ReadTelemetry();
    await logger.WriteAsync(Event(runId, "controller", "aegisvmcore.driver.telemetry_read", "info", new Dictionary<string, object?>
    {
        ["bytes"] = telemetry.Length
    }));

    Console.WriteLine($"Read {telemetry.Length} telemetry bytes.");
    Console.WriteLine($"Log: {logger.PathOnDisk}");
    return 0;
}

static async Task<int> RunTinyGuestPlanAsync(JsonlLogWriter logger, string runId)
{
    var program = TinyGuestPrograms.CpuidOutHlt();
    await logger.WriteAsync(Event(runId, "harness", "aegisvmcore.lab.tiny_guest_plan", "info", new Dictionary<string, object?>
    {
        ["name"] = program.Name,
        ["loadRip"] = program.LoadRip,
        ["bytes"] = Convert.ToHexString(program.Bytes)
    }));

    Console.WriteLine($"Tiny guest: {program.Name}");
    Console.WriteLine($"Load RIP: 0x{program.LoadRip:X}");
    Console.WriteLine($"Bytes: {Convert.ToHexString(program.Bytes)}");
    foreach (var instruction in program.Instructions)
    {
        Console.WriteLine($"  {instruction}");
    }
    Console.WriteLine($"Log: {logger.PathOnDisk}");
    return 0;
}

static async Task<int> RunLabSmokeAsync(string[] args, JsonlLogWriter logger, string runId)
{
    var allowGuestRun = args.Contains("--allow-guest-run", StringComparer.OrdinalIgnoreCase);
    if (!allowGuestRun)
    {
        await logger.WriteAsync(Event(runId, "harness", "aegisvmcore.lab.guest_run_not_confirmed", "warning", new Dictionary<string, object?>
        {
            ["requiredFlag"] = "--allow-guest-run"
        }));

        Console.Error.WriteLine("lab-smoke requires --allow-guest-run so guest-entry intent is explicit.");
        Console.WriteLine("Normal Phase 7 skeleton builds still report UnsafeGateClosed instead of entering guest mode.");
        Console.WriteLine($"Log: {logger.PathOnDisk}");
        return 2;
    }

    if (!DriverClient.IsDriverDevicePresent())
    {
        await logger.WriteAsync(Event(runId, "controller", "aegisvmcore.driver.not_loaded", "warning", new Dictionary<string, object?>
        {
            ["devicePath"] = AegisVmCoreConstants.DevicePath
        }));

        Console.Error.WriteLine("AegisVMCore driver device is not present.");
        Console.WriteLine($"Log: {logger.PathOnDisk}");
        return 2;
    }

    using var client = DriverClient.Open();
    var program = TinyGuestPrograms.CpuidOutHlt();
    AegisLabVmInfo? vm = null;

    try
    {
        vm = client.CreateLabVm(AegisVmCoreConstants.LabDefaultGuestMemoryBytes);
        var vcpu = client.CreateLabVcpu(vm.VmHandle);
        client.LoadTinyGuest(vm.VmHandle, program);
        var run = client.RunLabVcpu(vm.VmHandle, vcpu.VcpuHandle, maxExits: 8);
        var registers = client.ReadLabRegisters(vm.VmHandle, vcpu.VcpuHandle);

        await logger.WriteAsync(Event(runId, "harness", "aegisvmcore.lab.smoke", "info", new Dictionary<string, object?>
        {
            ["vm"] = vm,
            ["vcpu"] = vcpu,
            ["run"] = run,
            ["registers"] = registers
        }));

        Console.WriteLine(JsonSerializer.Serialize(new { vm, vcpu, run, registers }, IndentedJson()));
        Console.WriteLine($"Log: {logger.PathOnDisk}");
        return run.NativeStatus == 0 ? 0 : 3;
    }
    finally
    {
        if (vm is not null)
        {
            client.DestroyLabVm(vm.VmHandle);
        }
    }
}

static async Task<int> RunFirmwarePlanAsync(JsonlLogWriter logger, string runId)
{
    var plan = FirmwareExperimentPlanner.CreateDefaultPlan();
    await logger.WriteAsync(Event(runId, "harness", "aegisvmcore.firmware.plan", "info", new Dictionary<string, object?>
    {
        ["plan"] = plan
    }));

    Console.WriteLine(JsonSerializer.Serialize(plan, IndentedJson()));
    Console.WriteLine($"Log: {logger.PathOnDisk}");
    return 0;
}

static async Task<int> RunFirmwareSchemaCheckAsync(string root, string[] args, JsonlLogWriter logger, string runId)
{
    var schemaPath = Path.Combine(root, "specs", "aegisvmcore-firmware-config.schema.json");
    try
    {
        using var schemaDoc = JsonDocument.Parse(File.ReadAllText(schemaPath));
        if (!schemaDoc.RootElement.TryGetProperty("title", out _))
        {
            throw new InvalidOperationException("Firmware schema is missing title.");
        }
    }
    catch (Exception ex)
    {
        await logger.WriteAsync(Event(runId, "harness", "aegisvmcore.firmware.schema_invalid", "error", new Dictionary<string, object?>
        {
            ["schemaPath"] = schemaPath,
            ["error"] = ex.Message
        }));
        Console.Error.WriteLine($"Firmware schema invalid: {ex.Message}");
        return 1;
    }

    var configPath = GetOption(args, "--config");
    if (configPath is null)
    {
        await logger.WriteAsync(Event(runId, "harness", "aegisvmcore.firmware.schema_check", "info", new Dictionary<string, object?>
        {
            ["schemaPath"] = schemaPath
        }));
        Console.WriteLine($"Firmware schema parses: {schemaPath}");
        Console.WriteLine($"Log: {logger.PathOnDisk}");
        return 0;
    }

    var validation = FirmwareExperimentPlanner.ValidateConfigFile(configPath);
    await logger.WriteAsync(Event(runId, "harness", "aegisvmcore.firmware.config_check", validation.Success ? "info" : "error", new Dictionary<string, object?>
    {
        ["configPath"] = configPath,
        ["validation"] = validation
    }));

    Console.WriteLine(JsonSerializer.Serialize(validation, IndentedJson()));
    Console.WriteLine($"Log: {logger.PathOnDisk}");
    return validation.Success ? 0 : 2;
}

static async Task<int> RunBootEventSampleAsync(JsonlLogWriter logger, string runId)
{
    var bootEvent = FirmwareExperimentPlanner.CreateSampleBootEvent();
    await logger.WriteAsync(Event(runId, "harness", "aegisvmcore.boot_event.sample", "info", new Dictionary<string, object?>
    {
        ["bootEvent"] = bootEvent
    }));

    Console.WriteLine(JsonSerializer.Serialize(bootEvent, IndentedJson()));
    Console.WriteLine($"Log: {logger.PathOnDisk}");
    return 0;
}

static async Task<int> RunLinuxBootPlanAsync(string[] args, JsonlLogWriter logger, string runId)
{
    var configPath = GetOption(args, "--config");
    var inspectKernel = args.Contains("--inspect-kernel", StringComparer.OrdinalIgnoreCase);
    var config = configPath is null ? null : LinuxBootPlanner.LoadConfig(configPath);
    var plan = LinuxBootPlanner.CreatePlan(config, inspectKernel);

    await logger.WriteAsync(Event(runId, "harness", "aegisvmcore.linux.plan", "info", new Dictionary<string, object?>
    {
        ["configPath"] = configPath,
        ["inspectKernel"] = inspectKernel,
        ["plan"] = plan
    }));

    Console.WriteLine(JsonSerializer.Serialize(plan, IndentedJson()));
    Console.WriteLine($"Log: {logger.PathOnDisk}");
    return 0;
}

static async Task<int> RunLinuxSchemaCheckAsync(string root, string[] args, JsonlLogWriter logger, string runId)
{
    var schemaPath = Path.Combine(root, "specs", "aegisvmcore-linux-boot.schema.json");
    try
    {
        using var schemaDoc = JsonDocument.Parse(File.ReadAllText(schemaPath));
        if (!schemaDoc.RootElement.TryGetProperty("title", out _))
        {
            throw new InvalidOperationException("Linux boot schema is missing title.");
        }
    }
    catch (Exception ex)
    {
        await logger.WriteAsync(Event(runId, "harness", "aegisvmcore.linux.schema_invalid", "error", new Dictionary<string, object?>
        {
            ["schemaPath"] = schemaPath,
            ["error"] = ex.Message
        }));
        Console.Error.WriteLine($"Linux boot schema invalid: {ex.Message}");
        return 1;
    }

    var configPath = GetOption(args, "--config");
    if (configPath is null)
    {
        await logger.WriteAsync(Event(runId, "harness", "aegisvmcore.linux.schema_check", "info", new Dictionary<string, object?>
        {
            ["schemaPath"] = schemaPath
        }));
        Console.WriteLine($"Linux boot schema parses: {schemaPath}");
        Console.WriteLine($"Log: {logger.PathOnDisk}");
        return 0;
    }

    var validation = LinuxBootPlanner.ValidateConfigFile(configPath);
    await logger.WriteAsync(Event(runId, "harness", "aegisvmcore.linux.config_check", validation.Success ? "info" : "error", new Dictionary<string, object?>
    {
        ["configPath"] = configPath,
        ["validation"] = validation
    }));

    Console.WriteLine(JsonSerializer.Serialize(validation, IndentedJson()));
    Console.WriteLine($"Log: {logger.PathOnDisk}");
    return validation.Success ? 0 : 2;
}

static async Task<int> RunInspectBzImageAsync(string[] args, JsonlLogWriter logger, string runId)
{
    var kernelPath = GetOption(args, "--kernel") ?? args.FirstOrDefault(arg => !arg.StartsWith("--", StringComparison.Ordinal));
    if (string.IsNullOrWhiteSpace(kernelPath))
    {
        Console.Error.WriteLine("inspect-bzimage requires --kernel <path-to-bzImage>.");
        return 2;
    }

    var inspection = LinuxBootPlanner.InspectBzImage(kernelPath);
    await logger.WriteAsync(Event(runId, "harness", "aegisvmcore.linux.bzimage_inspected", inspection.Exists && inspection.HasHdrSMagic ? "info" : "warning", new Dictionary<string, object?>
    {
        ["inspection"] = inspection
    }));

    Console.WriteLine(JsonSerializer.Serialize(inspection, IndentedJson()));
    Console.WriteLine($"Log: {logger.PathOnDisk}");
    return inspection.Exists && inspection.HasHdrSMagic ? 0 : 2;
}

static async Task<int> RunLinuxBootEventSampleAsync(JsonlLogWriter logger, string runId)
{
    var bootEvent = LinuxBootPlanner.CreateSampleBootEvent();
    await logger.WriteAsync(Event(runId, "harness", "aegisvmcore.linux.boot_event.sample", "info", new Dictionary<string, object?>
    {
        ["bootEvent"] = bootEvent
    }));

    Console.WriteLine(JsonSerializer.Serialize(bootEvent, IndentedJson()));
    Console.WriteLine($"Log: {logger.PathOnDisk}");
    return 0;
}

static async Task<int> RunVirtualHardwarePlanAsync(JsonlLogWriter logger, string runId)
{
    var plan = VirtualHardwarePlanner.CreateDefaultPlan();
    await logger.WriteAsync(Event(runId, "harness", "aegisvmcore.hardware.plan", "info", new Dictionary<string, object?>
    {
        ["plan"] = plan
    }));

    Console.WriteLine(JsonSerializer.Serialize(plan, IndentedJson()));
    Console.WriteLine($"Log: {logger.PathOnDisk}");
    return 0;
}

static async Task<int> RunVirtualHardwareSchemaCheckAsync(string root, string[] args, JsonlLogWriter logger, string runId)
{
    var schemaPath = Path.Combine(root, "specs", "aegisvmcore-virtual-hardware.schema.json");
    try
    {
        using var schemaDoc = JsonDocument.Parse(File.ReadAllText(schemaPath));
        if (!schemaDoc.RootElement.TryGetProperty("title", out _))
        {
            throw new InvalidOperationException("Virtual hardware schema is missing title.");
        }
    }
    catch (Exception ex)
    {
        await logger.WriteAsync(Event(runId, "harness", "aegisvmcore.hardware.schema_invalid", "error", new Dictionary<string, object?>
        {
            ["schemaPath"] = schemaPath,
            ["error"] = ex.Message
        }));
        Console.Error.WriteLine($"Virtual hardware schema invalid: {ex.Message}");
        return 1;
    }

    var configPath = GetOption(args, "--config");
    if (configPath is not null)
    {
        try
        {
            using var configDoc = JsonDocument.Parse(File.ReadAllText(configPath));
            if (!configDoc.RootElement.TryGetProperty("schemaVersion", out _))
            {
                throw new InvalidOperationException("Virtual hardware config is missing schemaVersion.");
            }
        }
        catch (Exception ex)
        {
            await logger.WriteAsync(Event(runId, "harness", "aegisvmcore.hardware.config_invalid", "error", new Dictionary<string, object?>
            {
                ["configPath"] = configPath,
                ["error"] = ex.Message
            }));
            Console.Error.WriteLine($"Virtual hardware config invalid: {ex.Message}");
            return 2;
        }
    }

    await logger.WriteAsync(Event(runId, "harness", "aegisvmcore.hardware.schema_check", "info", new Dictionary<string, object?>
    {
        ["schemaPath"] = schemaPath,
        ["configPath"] = configPath
    }));

    Console.WriteLine(configPath is null
        ? $"Virtual hardware schema parses: {schemaPath}"
        : $"Virtual hardware schema and config parse: {schemaPath}; {configPath}");
    Console.WriteLine($"Log: {logger.PathOnDisk}");
    return 0;
}

static async Task<int> RunVirtualHardwareSmokeAsync(JsonlLogWriter logger, string runId)
{
    var result = VirtualHardwarePlanner.RunSmokeTests();
    await logger.WriteAsync(Event(runId, "harness", "aegisvmcore.hardware.smoke", result.Passed ? "info" : "error", new Dictionary<string, object?>
    {
        ["result"] = result
    }));

    Console.WriteLine(JsonSerializer.Serialize(result, IndentedJson()));
    Console.WriteLine($"Log: {logger.PathOnDisk}");
    return result.Passed ? 0 : 2;
}

static async Task<int> RunDeviceEventSampleAsync(JsonlLogWriter logger, string runId)
{
    var deviceEvent = VirtualHardwarePlanner.CreateSampleEvent();
    await logger.WriteAsync(Event(runId, "harness", "aegisvmcore.device.event.sample", "info", new Dictionary<string, object?>
    {
        ["deviceEvent"] = deviceEvent
    }));

    Console.WriteLine(JsonSerializer.Serialize(deviceEvent, IndentedJson()));
    Console.WriteLine($"Log: {logger.PathOnDisk}");
    return 0;
}

static async Task<int> RunStoragePlanAsync(JsonlLogWriter logger, string runId)
{
    var plan = StoragePlanner.CreateDefaultPlan();
    await logger.WriteAsync(Event(runId, "harness", "aegisvmcore.storage.plan", "info", new Dictionary<string, object?>
    {
        ["plan"] = plan
    }));

    Console.WriteLine(JsonSerializer.Serialize(plan, IndentedJson()));
    Console.WriteLine($"Log: {logger.PathOnDisk}");
    return 0;
}

static async Task<int> RunStorageSchemaCheckAsync(string root, string[] args, JsonlLogWriter logger, string runId)
{
    var schemaPath = Path.Combine(root, "specs", "aegisvmcore-storage.schema.json");
    try
    {
        using var schemaDoc = JsonDocument.Parse(File.ReadAllText(schemaPath));
        if (!schemaDoc.RootElement.TryGetProperty("title", out _))
        {
            throw new InvalidOperationException("Storage schema is missing title.");
        }
    }
    catch (Exception ex)
    {
        await logger.WriteAsync(Event(runId, "harness", "aegisvmcore.storage.schema_invalid", "error", new Dictionary<string, object?>
        {
            ["schemaPath"] = schemaPath,
            ["error"] = ex.Message
        }));
        Console.Error.WriteLine($"Storage schema invalid: {ex.Message}");
        return 1;
    }

    var configPath = GetOption(args, "--config");
    if (configPath is not null)
    {
        try
        {
            using var configDoc = JsonDocument.Parse(File.ReadAllText(configPath));
            if (!configDoc.RootElement.TryGetProperty("schemaVersion", out _))
            {
                throw new InvalidOperationException("Storage config is missing schemaVersion.");
            }
        }
        catch (Exception ex)
        {
            await logger.WriteAsync(Event(runId, "harness", "aegisvmcore.storage.config_invalid", "error", new Dictionary<string, object?>
            {
                ["configPath"] = configPath,
                ["error"] = ex.Message
            }));
            Console.Error.WriteLine($"Storage config invalid: {ex.Message}");
            return 2;
        }
    }

    await logger.WriteAsync(Event(runId, "harness", "aegisvmcore.storage.schema_check", "info", new Dictionary<string, object?>
    {
        ["schemaPath"] = schemaPath,
        ["configPath"] = configPath
    }));

    Console.WriteLine(configPath is null
        ? $"Storage schema parses: {schemaPath}"
        : $"Storage schema and config parse: {schemaPath}; {configPath}");
    Console.WriteLine($"Log: {logger.PathOnDisk}");
    return 0;
}

static async Task<int> RunStorageSmokeAsync(JsonlLogWriter logger, string runId)
{
    var result = StoragePlanner.RunSmokeTests();
    await logger.WriteAsync(Event(runId, "harness", "aegisvmcore.storage.smoke", result.Passed ? "info" : "error", new Dictionary<string, object?>
    {
        ["result"] = result
    }));

    Console.WriteLine(JsonSerializer.Serialize(result, IndentedJson()));
    Console.WriteLine($"Log: {logger.PathOnDisk}");
    return result.Passed ? 0 : 2;
}

static async Task<int> RunStorageEventSampleAsync(JsonlLogWriter logger, string runId)
{
    var storageEvent = StoragePlanner.CreateSampleEvent();
    await logger.WriteAsync(Event(runId, "harness", "aegisvmcore.storage.event.sample", "info", new Dictionary<string, object?>
    {
        ["storageEvent"] = storageEvent
    }));

    Console.WriteLine(JsonSerializer.Serialize(storageEvent, IndentedJson()));
    Console.WriteLine($"Log: {logger.PathOnDisk}");
    return 0;
}

static async Task<int> RunNetworkPlanAsync(JsonlLogWriter logger, string runId)
{
    var plan = NetworkPlanner.CreateDefaultPlan();
    await logger.WriteAsync(Event(runId, "harness", "aegisvmcore.network.plan", "info", new Dictionary<string, object?>
    {
        ["plan"] = plan
    }));

    Console.WriteLine(JsonSerializer.Serialize(plan, IndentedJson()));
    Console.WriteLine($"Log: {logger.PathOnDisk}");
    return 0;
}

static async Task<int> RunNetworkSchemaCheckAsync(string root, string[] args, JsonlLogWriter logger, string runId)
{
    var schemaPath = Path.Combine(root, "specs", "aegisvmcore-network.schema.json");
    try
    {
        using var schemaDoc = JsonDocument.Parse(File.ReadAllText(schemaPath));
        if (!schemaDoc.RootElement.TryGetProperty("title", out _))
        {
            throw new InvalidOperationException("Network schema is missing title.");
        }
    }
    catch (Exception ex)
    {
        await logger.WriteAsync(Event(runId, "harness", "aegisvmcore.network.schema_invalid", "error", new Dictionary<string, object?>
        {
            ["schemaPath"] = schemaPath,
            ["error"] = ex.Message
        }));
        Console.Error.WriteLine($"Network schema invalid: {ex.Message}");
        return 1;
    }

    var configPath = GetOption(args, "--config");
    if (configPath is not null)
    {
        try
        {
            using var configDoc = JsonDocument.Parse(File.ReadAllText(configPath));
            if (!configDoc.RootElement.TryGetProperty("schemaVersion", out _))
            {
                throw new InvalidOperationException("Network config is missing schemaVersion.");
            }
        }
        catch (Exception ex)
        {
            await logger.WriteAsync(Event(runId, "harness", "aegisvmcore.network.config_invalid", "error", new Dictionary<string, object?>
            {
                ["configPath"] = configPath,
                ["error"] = ex.Message
            }));
            Console.Error.WriteLine($"Network config invalid: {ex.Message}");
            return 2;
        }
    }

    await logger.WriteAsync(Event(runId, "harness", "aegisvmcore.network.schema_check", "info", new Dictionary<string, object?>
    {
        ["schemaPath"] = schemaPath,
        ["configPath"] = configPath
    }));

    Console.WriteLine(configPath is null
        ? $"Network schema parses: {schemaPath}"
        : $"Network schema and config parse: {schemaPath}; {configPath}");
    Console.WriteLine($"Log: {logger.PathOnDisk}");
    return 0;
}

static async Task<int> RunNetworkSmokeAsync(JsonlLogWriter logger, string runId)
{
    var result = NetworkPlanner.RunSmokeTests();
    await logger.WriteAsync(Event(runId, "harness", "aegisvmcore.network.smoke", result.Passed ? "info" : "error", new Dictionary<string, object?>
    {
        ["result"] = result
    }));

    Console.WriteLine(JsonSerializer.Serialize(result, IndentedJson()));
    Console.WriteLine($"Log: {logger.PathOnDisk}");
    return result.Passed ? 0 : 2;
}

static async Task<int> RunNetworkEventSampleAsync(JsonlLogWriter logger, string runId)
{
    var networkEvent = NetworkPlanner.CreateSampleEvent();
    await logger.WriteAsync(Event(runId, "harness", "aegisvmcore.network.event.sample", "info", new Dictionary<string, object?>
    {
        ["networkEvent"] = networkEvent
    }));

    Console.WriteLine(JsonSerializer.Serialize(networkEvent, IndentedJson()));
    Console.WriteLine($"Log: {logger.PathOnDisk}");
    return 0;
}

static async Task<int> RunGuestToolsPlanAsync(JsonlLogWriter logger, string runId)
{
    var plan = GuestToolsPlanner.CreateDefaultPlan();
    await logger.WriteAsync(Event(runId, "harness", "aegisvmcore.guest_tools.plan", "info", new Dictionary<string, object?>
    {
        ["plan"] = plan
    }));

    Console.WriteLine(JsonSerializer.Serialize(plan, IndentedJson()));
    Console.WriteLine($"Log: {logger.PathOnDisk}");
    return 0;
}

static async Task<int> RunGuestToolsSchemaCheckAsync(string root, string[] args, JsonlLogWriter logger, string runId)
{
    var schemaPath = Path.Combine(root, "specs", "aegisvmcore-guest-tools.schema.json");
    try
    {
        using var schemaDoc = JsonDocument.Parse(File.ReadAllText(schemaPath));
        if (!schemaDoc.RootElement.TryGetProperty("title", out _))
        {
            throw new InvalidOperationException("Guest tools schema is missing title.");
        }
    }
    catch (Exception ex)
    {
        await logger.WriteAsync(Event(runId, "harness", "aegisvmcore.guest_tools.schema_invalid", "error", new Dictionary<string, object?>
        {
            ["schemaPath"] = schemaPath,
            ["error"] = ex.Message
        }));
        Console.Error.WriteLine($"Guest tools schema invalid: {ex.Message}");
        return 1;
    }

    var configPath = GetOption(args, "--config");
    if (configPath is not null)
    {
        var validation = GuestToolsPlanner.ValidateConfigFile(configPath);
        await logger.WriteAsync(Event(runId, "harness", "aegisvmcore.guest_tools.config_check", validation.Success ? "info" : "error", new Dictionary<string, object?>
        {
            ["configPath"] = configPath,
            ["validation"] = validation
        }));

        Console.WriteLine(JsonSerializer.Serialize(validation, IndentedJson()));
        Console.WriteLine($"Log: {logger.PathOnDisk}");
        return validation.Success ? 0 : 2;
    }

    await logger.WriteAsync(Event(runId, "harness", "aegisvmcore.guest_tools.schema_check", "info", new Dictionary<string, object?>
    {
        ["schemaPath"] = schemaPath
    }));

    Console.WriteLine($"Guest tools schema parses: {schemaPath}");
    Console.WriteLine($"Log: {logger.PathOnDisk}");
    return 0;
}

static async Task<int> RunGuestToolsSmokeAsync(JsonlLogWriter logger, string runId)
{
    var result = GuestToolsPlanner.RunSmokeTests();
    await logger.WriteAsync(Event(runId, "harness", "aegisvmcore.guest_tools.smoke", result.Passed ? "info" : "error", new Dictionary<string, object?>
    {
        ["result"] = result
    }));

    Console.WriteLine(JsonSerializer.Serialize(result, IndentedJson()));
    Console.WriteLine($"Log: {logger.PathOnDisk}");
    return result.Passed ? 0 : 2;
}

static async Task<int> RunGuestToolsEventSampleAsync(JsonlLogWriter logger, string runId)
{
    var guestToolsEvent = GuestToolsPlanner.CreateSampleEvent();
    await logger.WriteAsync(Event(runId, "harness", "aegisvmcore.guest_tools.event.sample", "info", new Dictionary<string, object?>
    {
        ["guestToolsEvent"] = guestToolsEvent
    }));

    Console.WriteLine(JsonSerializer.Serialize(guestToolsEvent, IndentedJson()));
    Console.WriteLine($"Log: {logger.PathOnDisk}");
    return 0;
}

static async Task<int> RunWindowsGuestPlanAsync(JsonlLogWriter logger, string runId)
{
    var plan = WindowsGuestPlanner.CreateDefaultPlan();
    await logger.WriteAsync(Event(runId, "harness", "aegisvmcore.windows_guest.plan", "info", new Dictionary<string, object?>
    {
        ["plan"] = plan
    }));

    Console.WriteLine(JsonSerializer.Serialize(plan, IndentedJson()));
    Console.WriteLine($"Log: {logger.PathOnDisk}");
    return 0;
}

static async Task<int> RunWindowsGuestSchemaCheckAsync(string root, string[] args, JsonlLogWriter logger, string runId)
{
    var schemaPath = Path.Combine(root, "specs", "aegisvmcore-windows-guest.schema.json");
    try
    {
        using var schemaDoc = JsonDocument.Parse(File.ReadAllText(schemaPath));
        if (!schemaDoc.RootElement.TryGetProperty("title", out _))
        {
            throw new InvalidOperationException("Windows guest schema is missing title.");
        }
    }
    catch (Exception ex)
    {
        await logger.WriteAsync(Event(runId, "harness", "aegisvmcore.windows_guest.schema_invalid", "error", new Dictionary<string, object?>
        {
            ["schemaPath"] = schemaPath,
            ["error"] = ex.Message
        }));
        Console.Error.WriteLine($"Windows guest schema invalid: {ex.Message}");
        return 1;
    }

    var configPath = GetOption(args, "--config");
    if (configPath is not null)
    {
        var validation = WindowsGuestPlanner.ValidateConfigFile(configPath);
        await logger.WriteAsync(Event(runId, "harness", "aegisvmcore.windows_guest.config_check", validation.Success ? "info" : "error", new Dictionary<string, object?>
        {
            ["configPath"] = configPath,
            ["validation"] = validation
        }));

        Console.WriteLine(JsonSerializer.Serialize(validation, IndentedJson()));
        Console.WriteLine($"Log: {logger.PathOnDisk}");
        return validation.Success ? 0 : 2;
    }

    await logger.WriteAsync(Event(runId, "harness", "aegisvmcore.windows_guest.schema_check", "info", new Dictionary<string, object?>
    {
        ["schemaPath"] = schemaPath
    }));

    Console.WriteLine($"Windows guest schema parses: {schemaPath}");
    Console.WriteLine($"Log: {logger.PathOnDisk}");
    return 0;
}

static async Task<int> RunWindowsGuestSmokeAsync(JsonlLogWriter logger, string runId)
{
    var result = WindowsGuestPlanner.RunSmokeTests();
    await logger.WriteAsync(Event(runId, "harness", "aegisvmcore.windows_guest.smoke", result.Passed ? "info" : "error", new Dictionary<string, object?>
    {
        ["result"] = result
    }));

    Console.WriteLine(JsonSerializer.Serialize(result, IndentedJson()));
    Console.WriteLine($"Log: {logger.PathOnDisk}");
    return result.Passed ? 0 : 2;
}

static async Task<int> RunWindowsGuestEventSampleAsync(JsonlLogWriter logger, string runId)
{
    var windowsGuestEvent = WindowsGuestPlanner.CreateSampleEvent();
    await logger.WriteAsync(Event(runId, "harness", "aegisvmcore.windows_guest.event.sample", "info", new Dictionary<string, object?>
    {
        ["windowsGuestEvent"] = windowsGuestEvent
    }));

    Console.WriteLine(JsonSerializer.Serialize(windowsGuestEvent, IndentedJson()));
    Console.WriteLine($"Log: {logger.PathOnDisk}");
    return 0;
}

static async Task<int> RunDisplayPlanAsync(JsonlLogWriter logger, string runId)
{
    var plan = DisplayConsolePlanner.CreateDefaultPlan();
    await logger.WriteAsync(Event(runId, "harness", "aegisvmcore.display.plan", "info", new Dictionary<string, object?>
    {
        ["plan"] = plan
    }));

    Console.WriteLine(JsonSerializer.Serialize(plan, IndentedJson()));
    Console.WriteLine($"Log: {logger.PathOnDisk}");
    return 0;
}

static async Task<int> RunDisplaySchemaCheckAsync(string root, string[] args, JsonlLogWriter logger, string runId)
{
    var schemaPath = Path.Combine(root, "specs", "aegisvmcore-display.schema.json");
    try
    {
        using var schemaDoc = JsonDocument.Parse(File.ReadAllText(schemaPath));
        if (!schemaDoc.RootElement.TryGetProperty("title", out _))
        {
            throw new InvalidOperationException("Display schema is missing title.");
        }
    }
    catch (Exception ex)
    {
        await logger.WriteAsync(Event(runId, "harness", "aegisvmcore.display.schema_invalid", "error", new Dictionary<string, object?>
        {
            ["schemaPath"] = schemaPath,
            ["error"] = ex.Message
        }));
        Console.Error.WriteLine($"Display schema invalid: {ex.Message}");
        return 1;
    }

    var configPath = GetOption(args, "--config");
    if (configPath is not null)
    {
        var validation = DisplayConsolePlanner.ValidateConfigFile(configPath);
        await logger.WriteAsync(Event(runId, "harness", "aegisvmcore.display.config_check", validation.Success ? "info" : "error", new Dictionary<string, object?>
        {
            ["configPath"] = configPath,
            ["validation"] = validation
        }));

        Console.WriteLine(JsonSerializer.Serialize(validation, IndentedJson()));
        Console.WriteLine($"Log: {logger.PathOnDisk}");
        return validation.Success ? 0 : 2;
    }

    await logger.WriteAsync(Event(runId, "harness", "aegisvmcore.display.schema_check", "info", new Dictionary<string, object?>
    {
        ["schemaPath"] = schemaPath
    }));

    Console.WriteLine($"Display schema parses: {schemaPath}");
    Console.WriteLine($"Log: {logger.PathOnDisk}");
    return 0;
}

static async Task<int> RunDisplaySmokeAsync(JsonlLogWriter logger, string runId)
{
    var result = DisplayConsolePlanner.RunSmokeTests();
    await logger.WriteAsync(Event(runId, "harness", "aegisvmcore.display.smoke", result.Passed ? "info" : "error", new Dictionary<string, object?>
    {
        ["result"] = result
    }));

    Console.WriteLine(JsonSerializer.Serialize(result, IndentedJson()));
    Console.WriteLine($"Log: {logger.PathOnDisk}");
    return result.Passed ? 0 : 2;
}

static async Task<int> RunDisplayEventSampleAsync(JsonlLogWriter logger, string runId)
{
    var displayEvent = DisplayConsolePlanner.CreateSampleEvent();
    await logger.WriteAsync(Event(runId, "harness", "aegisvmcore.display.event.sample", "info", new Dictionary<string, object?>
    {
        ["displayEvent"] = displayEvent
    }));

    Console.WriteLine(JsonSerializer.Serialize(displayEvent, IndentedJson()));
    Console.WriteLine($"Log: {logger.PathOnDisk}");
    return 0;
}

static async Task<int> RunReliabilityPlanAsync(JsonlLogWriter logger, string runId)
{
    var plan = ReliabilityPlanner.CreateDefaultPlan();
    await logger.WriteAsync(Event(runId, "harness", "aegisvmcore.reliability.plan", "info", new Dictionary<string, object?>
    {
        ["plan"] = plan
    }));

    Console.WriteLine(JsonSerializer.Serialize(plan, IndentedJson()));
    Console.WriteLine($"Log: {logger.PathOnDisk}");
    return 0;
}

static async Task<int> RunReliabilitySchemaCheckAsync(string root, string[] args, JsonlLogWriter logger, string runId)
{
    var schemaPath = Path.Combine(root, "specs", "aegisvmcore-reliability.schema.json");
    try
    {
        using var schemaDoc = JsonDocument.Parse(File.ReadAllText(schemaPath));
        if (!schemaDoc.RootElement.TryGetProperty("title", out _))
        {
            throw new InvalidOperationException("Reliability schema is missing title.");
        }
    }
    catch (Exception ex)
    {
        await logger.WriteAsync(Event(runId, "harness", "aegisvmcore.reliability.schema_invalid", "error", new Dictionary<string, object?>
        {
            ["schemaPath"] = schemaPath,
            ["error"] = ex.Message
        }));
        Console.Error.WriteLine($"Reliability schema invalid: {ex.Message}");
        return 1;
    }

    var configPath = GetOption(args, "--config");
    if (configPath is not null)
    {
        var validation = ReliabilityPlanner.ValidateConfigFile(configPath);
        await logger.WriteAsync(Event(runId, "harness", "aegisvmcore.reliability.config_check", validation.Success ? "info" : "error", new Dictionary<string, object?>
        {
            ["configPath"] = configPath,
            ["validation"] = validation
        }));

        Console.WriteLine(JsonSerializer.Serialize(validation, IndentedJson()));
        Console.WriteLine($"Log: {logger.PathOnDisk}");
        return validation.Success ? 0 : 2;
    }

    await logger.WriteAsync(Event(runId, "harness", "aegisvmcore.reliability.schema_check", "info", new Dictionary<string, object?>
    {
        ["schemaPath"] = schemaPath
    }));

    Console.WriteLine($"Reliability schema parses: {schemaPath}");
    Console.WriteLine($"Log: {logger.PathOnDisk}");
    return 0;
}

static async Task<int> RunReliabilitySmokeAsync(JsonlLogWriter logger, string runId)
{
    var result = ReliabilityPlanner.RunSmokeTests();
    await logger.WriteAsync(Event(runId, "harness", "aegisvmcore.reliability.smoke", result.Passed ? "info" : "error", new Dictionary<string, object?>
    {
        ["result"] = result
    }));

    Console.WriteLine(JsonSerializer.Serialize(result, IndentedJson()));
    Console.WriteLine($"Log: {logger.PathOnDisk}");
    return result.Passed ? 0 : 2;
}

static async Task<int> RunReliabilityEventSampleAsync(JsonlLogWriter logger, string runId)
{
    var reliabilityEvent = ReliabilityPlanner.CreateSampleEvent();
    await logger.WriteAsync(Event(runId, "harness", "aegisvmcore.reliability.event.sample", "info", new Dictionary<string, object?>
    {
        ["reliabilityEvent"] = reliabilityEvent
    }));

    Console.WriteLine(JsonSerializer.Serialize(reliabilityEvent, IndentedJson()));
    Console.WriteLine($"Log: {logger.PathOnDisk}");
    return 0;
}

static async Task<int> RunLoadUnloadAsync(string[] args, JsonlLogWriter logger, string runId)
{
    var parsed = ParseLoadUnloadOptions(args);
    var results = await DriverServiceController.LoadUnloadAsync(parsed);

    await logger.WriteAsync(Event(runId, "harness", "aegisvmcore.harness.load_unload", "info", new Dictionary<string, object?>
    {
        ["driverPath"] = parsed.DriverPath,
        ["serviceName"] = parsed.ServiceName,
        ["repeat"] = parsed.Repeat,
        ["steps"] = results.Select(r => new { r.ExitCode, r.Success }).ToArray()
    }));

    foreach (var result in results)
    {
        Console.WriteLine($"sc.exe exit={result.ExitCode} success={result.Success}");
        if (!string.IsNullOrWhiteSpace(result.StandardOutput))
        {
            Console.WriteLine(result.StandardOutput.Trim());
        }
    }

    Console.WriteLine($"Log: {logger.PathOnDisk}");
    return results.All(r => r.Success) ? 0 : 3;
}

static DriverLoadUnloadOptions ParseLoadUnloadOptions(string[] args)
{
    string? driver = null;
    var service = AegisVmCoreConstants.DefaultServiceName;
    var repeat = 1;
    var replace = false;
    var confirmKernel = false;
    var confirmDedicated = false;

    for (var i = 0; i < args.Length; i++)
    {
        switch (args[i])
        {
            case "--driver" when i + 1 < args.Length:
                driver = args[++i];
                break;
            case "--service" when i + 1 < args.Length:
                service = args[++i];
                break;
            case "--repeat" when i + 1 < args.Length && int.TryParse(args[++i], out var parsedRepeat):
                repeat = parsedRepeat;
                break;
            case "--replace-service":
                replace = true;
                break;
            case "--i-understand-this-is-kernel-code":
                confirmKernel = true;
                break;
            case "--requires-dedicated-test-machine":
                confirmDedicated = true;
                break;
        }
    }

    if (driver is null)
    {
        throw new ArgumentException("load-unload requires --driver <path-to-signed-sys>.");
    }

    return new DriverLoadUnloadOptions(driver, service, repeat, replace, confirmKernel, confirmDedicated);
}

static string? GetOption(string[] args, string name)
{
    for (var i = 0; i < args.Length; i++)
    {
        if (string.Equals(args[i], name, StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
        {
            return args[i + 1];
        }
    }

    return null;
}

static JsonSerializerOptions IndentedJson()
{
    var options = new JsonSerializerOptions(JsonSerializerDefaults.Web)
    {
        WriteIndented = true
    };
    options.Converters.Add(new JsonStringEnumConverter());
    return options;
}

static AegisHarnessEvent Event(string runId, string component, string name, string severity, IReadOnlyDictionary<string, object?> fields)
{
    return new AegisHarnessEvent(DateTimeOffset.UtcNow, runId, component, name, severity, fields);
}

static int PrintHelp()
{
    Console.WriteLine("""
    AegisVMCore.Harness commands:
      diagnostics
      schema-check
      write-sample-log
      driver-version
      driver-caps
      driver-telemetry
      tiny-guest-plan
      lab-smoke --allow-guest-run
      firmware-plan
      firmware-schema-check [--config <path>]
      boot-event-sample
      linux-boot-plan [--config <path>] [--inspect-kernel]
      linux-schema-check [--config <path>]
      inspect-bzimage --kernel <path>
      linux-boot-event-sample
      hardware-plan
      hardware-schema-check [--config <path>]
      hardware-smoke
      device-event-sample
      storage-plan
      storage-schema-check [--config <path>]
      storage-smoke
      storage-event-sample
      network-plan
      network-schema-check [--config <path>]
      network-smoke
      network-event-sample
      guest-tools-plan
      guest-tools-schema-check [--config <path>]
      guest-tools-smoke
      guest-tools-event-sample
      windows-guest-plan
      windows-guest-schema-check [--config <path>]
      windows-guest-smoke
      windows-guest-event-sample
      display-plan
      display-schema-check [--config <path>]
      display-smoke
      display-event-sample
      reliability-plan
      reliability-schema-check [--config <path>]
      reliability-smoke
      reliability-event-sample
      load-unload --driver <signed-sys> --i-understand-this-is-kernel-code --requires-dedicated-test-machine [--repeat N] [--replace-service]
    """);
    return 0;
}

static int UnknownCommand(string command)
{
    Console.Error.WriteLine($"Unknown command: {command}");
    return PrintHelp() == 0 ? 2 : 2;
}

static string FindResearchRoot(string start)
{
    var current = new DirectoryInfo(start);
    while (current is not null)
    {
        if (File.Exists(Path.Combine(current.FullName, "README.md")) &&
            Directory.Exists(Path.Combine(current.FullName, "docs")) &&
            Directory.Exists(Path.Combine(current.FullName, "specs")))
        {
            return current.FullName;
        }

        current = current.Parent;
    }

    throw new DirectoryNotFoundException("Unable to find research/AegisVMCore root.");
}
