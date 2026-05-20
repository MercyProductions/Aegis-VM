using System.IO.Compression;
using System.Reflection;
using System.Text.Json;
using AegisVM.Backends;
using AegisVM.Core;
using AegisVM.Core.Serialization;

namespace AegisVM.Host;

public sealed class ReleaseReadinessService
{
    private static readonly string[] RequiredManifestProperties =
    [
        "productId",
        "version",
        "channel",
        "artifacts",
        "dependencies",
        "update",
        "migrations",
        "uninstall"
    ];

    private readonly AegisPaths _paths;

    public ReleaseReadinessService(AegisPaths paths)
    {
        _paths = paths;
    }

    public ReleaseReadinessPlan CreateDefaultPlan()
    {
        var appVersion = GetAppVersion();

        return new ReleaseReadinessPlan(
            ProductName: "AegisVM",
            SchemaVersion: "1.0",
            AppVersion: appVersion,
            DefaultChannel: ReleaseChannel.Alpha,
            Artifacts:
            [
                new ReleaseArtifactPlan(
                    Id: "aegisvm-msix",
                    Kind: ReleasePackagingKind.MsixInstaller,
                    Scope: ReleaseInstallScope.PerUser,
                    OutputPattern: "artifacts/installers/AegisVM-{version}-{channel}.msix",
                    RequiredFiles: ["AegisVM.Desktop.exe", "AppxManifest.xml", "AppxBlockMap.xml", "AppxSignature.p7x"],
                    ExcludedPaths: ["vms/**", "disks/**", "logs/**", "crash-reports/**"],
                    ValidationRules:
                    [
                        "Package identity publisher must match the signing certificate subject.",
                        "Package must be signed before installation.",
                        "Driver packages are not embedded in the desktop MSIX."
                    ]),
                new ReleaseArtifactPlan(
                    Id: "aegisvm-portable-win-x64",
                    Kind: ReleasePackagingKind.PortableZip,
                    Scope: ReleaseInstallScope.PerUser,
                    OutputPattern: "artifacts/portable/AegisVM-{version}-{channel}-win-x64.zip",
                    RequiredFiles: ["AegisVM.Desktop.exe", "portable.aegisvm"],
                    ExcludedPaths: ["AegisVMData/vms/**", "AegisVMData/disks/**", "AegisVMData/crash-reports/**"],
                    ValidationRules:
                    [
                        "Portable build must create data beside the executable under AegisVMData.",
                        "Portable zip must not include VM disks or private runtime data.",
                        "Portable build must pass the same backend dependency checks as the installer build."
                    ])
            ],
            PortableLayout: new PortableModeLayoutPlan(
                MarkerFile: "portable.aegisvm",
                DataRoot: "AegisVMData",
                Directories:
                [
                    "profiles",
                    "vms",
                    "disks",
                    "logs",
                    "runtime",
                    "exports",
                    "updates",
                    "crash-reports",
                    "migrations",
                    "plugins"
                ],
                Rules:
                [
                    "Portable mode is activated only by the marker file beside the executable.",
                    "Portable mode does not write app-owned data to LocalAppData.",
                    "Uninstalling portable mode means deleting the extracted folder after the user exports or preserves data."
                ]),
            FirstRunSteps:
            [
                new FirstRunSetupStep(
                    Id: "choose-data-root",
                    Title: "Choose data location",
                    Required: true,
                    Actions: ["Show default LocalAppData root.", "Allow portable data root when marker file is present.", "Verify write permissions."]),
                new FirstRunSetupStep(
                    Id: "locate-backend",
                    Title: "Locate virtualization backend",
                    Required: true,
                    Actions: ["Probe bundled backend folder.", "Probe AEGISVM_QEMU_HOME.", "Probe PATH.", "Warn before directing users to install dependencies."]),
                new FirstRunSetupStep(
                    Id: "diagnostics",
                    Title: "Run host diagnostics",
                    Required: true,
                    Actions: ["Check Windows version.", "Check virtualization support.", "Check disk space.", "Check backend health."]),
                new FirstRunSetupStep(
                    Id: "privacy-and-crash-export",
                    Title: "Review diagnostics export",
                    Required: true,
                    Actions: ["Explain local support bundles.", "Keep upload disabled by default.", "Show redaction notes before export."])
            ],
            BackendDependencies: new BackendDependencyPlan(
                BackendId: "qemu",
                Dependencies:
                [
                    new ReleaseDependencyPlan("windows-11-host", ReleaseDependencyKind.WindowsVersion, ReleaseRequirementLevel.Required, "OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22000)", "Use Windows 11 for the supported host profile.", false),
                    new ReleaseDependencyPlan("qemu-system-x86_64", ReleaseDependencyKind.QemuSystem, ReleaseRequirementLevel.Required, "qemu-system-x86_64.exe exists", "Open backend setup and select a QEMU folder.", false),
                    new ReleaseDependencyPlan("qemu-img", ReleaseDependencyKind.QemuImg, ReleaseRequirementLevel.Required, "qemu-img.exe exists", "Open backend setup and select a QEMU folder.", false),
                    new ReleaseDependencyPlan("ovmf-code", ReleaseDependencyKind.UefiFirmware, ReleaseRequirementLevel.Recommended, "OVMF_CODE.fd or edk2 firmware path exists", "Continue with BIOS/fallback only or install UEFI firmware.", false),
                    new ReleaseDependencyPlan("whpx-feature", ReleaseDependencyKind.WindowsFeature, ReleaseRequirementLevel.Recommended, "Windows Hypervisor Platform optional feature is enabled", "Show manual enablement instructions.", false),
                    new ReleaseDependencyPlan("aegisvmcore-driver", ReleaseDependencyKind.DriverPackageFuture, ReleaseRequirementLevel.FutureGated, "Signed driver package exists and is user-approved", "Keep experimental driver outside production installer.", false)
                ],
                LocatorOrder:
                [
                    "Per-VM configured backend path",
                    "App-local backends/qemu folder",
                    "AEGISVM_QEMU_HOME environment variable",
                    "PATH lookup",
                    "User-selected folder stored in settings"
                ],
                InstallRules:
                [
                    "Never silently install QEMU, drivers, Windows optional features, or certificates.",
                    "Show missing dependency warnings with clear remediation.",
                    "Keep backend acquisition replaceable so QEMU is not a permanent architectural dependency."
                ]),
            UpdateChannels:
            [
                new ReleaseUpdateChannelPlan(ReleaseChannel.Alpha, ReleaseUpdatePolicy.NotifyOnly, "https://updates.example.invalid/aegisvm/alpha/appinstaller", true, ["Never update while a VM is running.", "Create config backup before migration."]),
                new ReleaseUpdateChannelPlan(ReleaseChannel.Beta, ReleaseUpdatePolicy.AppInstallerOnLaunch, "https://updates.example.invalid/aegisvm/beta/appinstaller", true, ["Prompt before applying major version updates.", "Block activation only after stable update UX is tested."]),
                new ReleaseUpdateChannelPlan(ReleaseChannel.Stable, ReleaseUpdatePolicy.AppInstallerOnLaunch, "https://updates.example.invalid/aegisvm/stable/appinstaller", true, ["Roll back app binaries only; never roll back VM disk writes automatically."])
            ],
            ConfigMigrations:
            [
                new ConfigMigrationStepPlan(1, 2, "add-release-folders", true, ["Create release, updates, crash-reports, and migrations folders."], ["Existing profile JSON loads after migration."]),
                new ConfigMigrationStepPlan(2, 3, "version-backend-settings", true, ["Move backend path settings into versioned settings section."], ["QEMU launch preview remains identical."])
            ],
            SupportBundle: new SupportBundlePlan(
                Id: "local-support-bundle",
                IncludedFolders: ["logs", "diagnostics", "profiles", "settings.json"],
                ExcludedGlobs: ["disks/**", "vms/**/disks/**", "*.iso", "*.qcow2", "*.raw", "*.vhdx"],
                RedactionRules: ["No VM disks.", "No ISO files.", "No memory dumps unless the user explicitly adds them.", "No automatic upload."],
                UploadAllowedByDefault: false),
            SigningChecklist:
            [
                new SigningChecklistItem("desktop-binaries", "AegisVM.Desktop and managed DLLs", true, "Authenticode signature from trusted code-signing certificate."),
                new SigningChecklistItem("msix-package", "MSIX/App Installer package", true, "Package signature, matching publisher identity, SHA-256 digest."),
                new SigningChecklistItem("portable-zip", "Portable archive", true, "Signed binaries plus detached checksum manifest."),
                new SigningChecklistItem("driver-package", "AegisVMCore driver", false, "Future HLK or attestation-signed package, not bundled in production desktop installer yet."),
                new SigningChecklistItem("release-manifest", "Release channel manifest", true, "Signed manifest or HTTPS plus checksum verification.")
            ],
            UninstallFlow:
            [
                new UninstallCleanupStep("stop-running-vms", true, false, "Block uninstall until running VMs are stopped or the user cancels."),
                new UninstallCleanupStep("remove-app-binaries", true, false, "Remove installed application files through the package manager."),
                new UninstallCleanupStep("preserve-vm-data", true, false, "Keep VM profiles, disks, snapshots, and exports by default."),
                new UninstallCleanupStep("optional-remove-user-data", false, true, "Delete AegisVM data only after explicit confirmation and a final export opportunity."),
                new UninstallCleanupStep("future-driver-cleanup", false, false, "Remove future driver components only through an explicit signed-driver uninstall path.")
            ],
            CodingOrder:
            [
                "Add release manifest schema and sample.",
                "Add portable publish script.",
                "Add release readiness service and support bundle export.",
                "Add first-run setup UI.",
                "Add backend dependency setup page.",
                "Add MSIX packaging project or pipeline.",
                "Add update channel manifest and migration runner.",
                "Add uninstall preservation and cleanup UX."
            ],
            TestingChecklist:
            [
                "Fresh install on clean Windows 11 user profile.",
                "Portable zip launch from a non-admin folder.",
                "QEMU missing dependency warning.",
                "QEMU located from user-selected folder.",
                "Create and boot a test VM after install.",
                "Export support bundle without disks or ISOs.",
                "Upgrade with config backup and migration.",
                "Uninstall preserves VM data by default."
            ],
            KnownBlockers:
            [
                "Real production signing requires a trusted code-signing certificate and release infrastructure.",
                "MSIX packaging project is not created yet.",
                "Automatic update endpoints are placeholders.",
                "Driver signing and driver installation remain research/future work.",
                "QEMU redistribution/licensing and version pinning must be reviewed before bundling."
            ]);
    }

    public Task<ReleaseReadinessReport> RunReadinessCheckAsync(BackendHealth? backendHealth = null, CancellationToken cancellationToken = default)
    {
        var checks = new List<ReleaseReadinessCheck>
        {
            CheckWindowsHost(),
            CheckWritableDirectory("Data root", _paths.RootDirectory),
            CheckWritableDirectory("Release folder", _paths.ReleaseDirectory),
            CheckWritableDirectory("Update staging folder", _paths.UpdateDirectory),
            CheckWritableDirectory("Crash report folder", _paths.CrashReportDirectory),
            CheckWritableDirectory("Migration folder", _paths.MigrationDirectory),
            CheckWritableDirectory("Support export folder", _paths.ExportDirectory),
            CheckSettingsSchema(),
            CheckPortableMarker()
        };

        if (backendHealth is not null)
        {
            checks.Add(CheckBackendHealth(backendHealth));
            checks.Add(CheckBackendPath("QEMU executable", backendHealth.QemuPath, required: true));
            checks.Add(CheckBackendPath("QEMU image tool", backendHealth.QemuImgPath, required: true));
            checks.Add(CheckBackendPath("UEFI firmware", backendHealth.FirmwarePath, required: false));
        }
        else
        {
            checks.Add(new ReleaseReadinessCheck("Backend dependency check", DiagnosticStatus.Warning, "Backend health was not supplied."));
        }

        return Task.FromResult(new ReleaseReadinessReport(DateTimeOffset.UtcNow, GetAppVersion(), checks));
    }

    public ReleaseManifestValidation ValidateManifestFile(string manifestPath)
    {
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(manifestPath) || !File.Exists(manifestPath))
        {
            return new ReleaseManifestValidation(manifestPath, false, ["Manifest file was not found."]);
        }

        try
        {
            using var stream = File.OpenRead(manifestPath);
            using var doc = JsonDocument.Parse(stream);
            if (doc.RootElement.ValueKind != JsonValueKind.Object)
            {
                errors.Add("Manifest root must be a JSON object.");
            }

            foreach (var property in RequiredManifestProperties)
            {
                if (!doc.RootElement.TryGetProperty(property, out _))
                {
                    errors.Add($"Missing required property: {property}");
                }
            }

            if (doc.RootElement.TryGetProperty("artifacts", out var artifacts) &&
                (artifacts.ValueKind != JsonValueKind.Array || artifacts.GetArrayLength() == 0))
            {
                errors.Add("artifacts must contain at least one release artifact.");
            }

            if (doc.RootElement.TryGetProperty("dependencies", out var dependencies) &&
                dependencies.ValueKind != JsonValueKind.Array)
            {
                errors.Add("dependencies must be an array.");
            }
        }
        catch (JsonException ex)
        {
            errors.Add($"Invalid JSON: {ex.Message}");
        }
        catch (IOException ex)
        {
            errors.Add($"Unable to read manifest: {ex.Message}");
        }

        return new ReleaseManifestValidation(manifestPath, errors.Count == 0, errors);
    }

    public async Task<SupportBundleResult> CreateSupportBundleAsync(string reason, CancellationToken cancellationToken = default)
    {
        _paths.EnsureCreated();
        var bundleId = $"aegisvm-support-{DateTimeOffset.UtcNow:yyyyMMdd-HHmmss}";
        var staging = Path.Combine(_paths.ExportDirectory, $"{bundleId}-staging");
        var zipPath = Path.Combine(_paths.ExportDirectory, $"{bundleId}.zip");
        var included = new List<string>();

        try
        {
            Directory.CreateDirectory(staging);
            CopyDirectoryFiles(_paths.LogDirectory, Path.Combine(staging, "logs"), included, ["*.jsonl", "*.log"]);
            CopyDirectoryFiles(_paths.DiagnosticsDirectory, Path.Combine(staging, "diagnostics"), included, ["*.json", "*.jsonl", "*.txt"]);
            CopyDirectoryFiles(_paths.ProfileDirectory, Path.Combine(staging, "profiles"), included, ["*.json"]);

            if (File.Exists(_paths.SettingsPath))
            {
                var settingsTarget = Path.Combine(staging, "settings.json");
                File.Copy(_paths.SettingsPath, settingsTarget, overwrite: true);
                included.Add(settingsTarget);
            }

            var manifest = new
            {
                bundleId,
                createdUtc = DateTimeOffset.UtcNow,
                appVersion = GetAppVersion(),
                reason,
                redaction = new[]
                {
                    "VM disks, ISO files, and memory dumps are excluded by default.",
                    "Bundle is local only; upload must be explicit."
                },
                includedFiles = included.Select(path => Path.GetRelativePath(staging, path)).OrderBy(path => path).ToArray()
            };

            await File.WriteAllTextAsync(
                Path.Combine(staging, "support-bundle-manifest.json"),
                JsonSerializer.Serialize(manifest, AegisJson.Options),
                cancellationToken);

            if (File.Exists(zipPath))
            {
                File.Delete(zipPath);
            }

            ZipFile.CreateFromDirectory(staging, zipPath, CompressionLevel.Optimal, includeBaseDirectory: false);
            return new SupportBundleResult(true, zipPath, "Support bundle created.", included);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            return new SupportBundleResult(false, string.Empty, ex.Message, included);
        }
        finally
        {
            TryDeleteDirectory(staging);
        }
    }

    private static ReleaseReadinessCheck CheckWindowsHost()
    {
        if (!OperatingSystem.IsWindows())
        {
            return new ReleaseReadinessCheck("Windows host", DiagnosticStatus.Fail, "AegisVM desktop releases are Windows-only.");
        }

        var version = Environment.OSVersion.Version;
        var isWindows11OrNewer = version.Major > 10 || version.Major == 10 && version.Build >= 22000;
        return new ReleaseReadinessCheck(
            "Windows host",
            isWindows11OrNewer ? DiagnosticStatus.Pass : DiagnosticStatus.Warning,
            $"Detected Windows build {version.Build}. Windows 11 is the supported production host target.");
    }

    private static ReleaseReadinessCheck CheckBackendHealth(BackendHealth health)
    {
        var status = health.State switch
        {
            BackendHealthState.Ready => DiagnosticStatus.Pass,
            BackendHealthState.Warning => DiagnosticStatus.Warning,
            BackendHealthState.MissingDependency or BackendHealthState.Error => DiagnosticStatus.Fail,
            _ => DiagnosticStatus.Unknown
        };

        return new ReleaseReadinessCheck("Backend health", status, health.StatusMessage);
    }

    private static ReleaseReadinessCheck CheckBackendPath(string name, string? path, bool required)
    {
        var exists = !string.IsNullOrWhiteSpace(path) && File.Exists(path);
        var status = exists ? DiagnosticStatus.Pass : required ? DiagnosticStatus.Fail : DiagnosticStatus.Warning;
        return new ReleaseReadinessCheck(name, status, exists ? path! : "Not found");
    }

    private ReleaseReadinessCheck CheckWritableDirectory(string name, string directory)
    {
        try
        {
            Directory.CreateDirectory(directory);
            var probe = Path.Combine(directory, $".write-probe-{Guid.NewGuid():N}.tmp");
            File.WriteAllText(probe, "ok");
            File.Delete(probe);
            return new ReleaseReadinessCheck(name, DiagnosticStatus.Pass, directory);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return new ReleaseReadinessCheck(name, DiagnosticStatus.Fail, ex.Message);
        }
    }

    private ReleaseReadinessCheck CheckSettingsSchema()
    {
        if (!File.Exists(_paths.SettingsPath))
        {
            return new ReleaseReadinessCheck("Settings schema", DiagnosticStatus.Warning, "settings.json has not been created yet.");
        }

        try
        {
            using var stream = File.OpenRead(_paths.SettingsPath);
            using var doc = JsonDocument.Parse(stream);
            var schemaVersion = doc.RootElement.TryGetProperty("schemaVersion", out var value) && value.TryGetInt32(out var version)
                ? version
                : 0;
            var status = schemaVersion >= MvpAppSettings.CurrentSchemaVersion
                ? DiagnosticStatus.Pass
                : DiagnosticStatus.Warning;
            return new ReleaseReadinessCheck(
                "Settings schema",
                status,
                $"settings.json schema {schemaVersion}; current schema {MvpAppSettings.CurrentSchemaVersion}.");
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
        {
            return new ReleaseReadinessCheck("Settings schema", DiagnosticStatus.Fail, ex.Message);
        }
    }

    private static ReleaseReadinessCheck CheckPortableMarker()
    {
        var marker = Path.Combine(AppContext.BaseDirectory, "portable.aegisvm");
        return File.Exists(marker)
            ? new ReleaseReadinessCheck("Portable mode", DiagnosticStatus.Pass, "portable.aegisvm marker detected.")
            : new ReleaseReadinessCheck("Portable mode", DiagnosticStatus.Warning, "Installed mode; portable marker is not present.");
    }

    private static void CopyDirectoryFiles(string source, string target, List<string> included, IReadOnlyList<string> patterns)
    {
        if (!Directory.Exists(source))
        {
            return;
        }

        Directory.CreateDirectory(target);
        foreach (var pattern in patterns)
        {
            foreach (var file in Directory.GetFiles(source, pattern, SearchOption.TopDirectoryOnly))
            {
                var targetFile = Path.Combine(target, Path.GetFileName(file));
                File.Copy(file, targetFile, overwrite: true);
                included.Add(targetFile);
            }
        }
    }

    private static void TryDeleteDirectory(string directory)
    {
        try
        {
            if (Directory.Exists(directory))
            {
                Directory.Delete(directory, recursive: true);
            }
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }

    private static string GetAppVersion()
    {
        return Assembly.GetEntryAssembly()?.GetName().Version?.ToString()
            ?? Assembly.GetExecutingAssembly().GetName().Version?.ToString()
            ?? "0.17.0";
    }
}
