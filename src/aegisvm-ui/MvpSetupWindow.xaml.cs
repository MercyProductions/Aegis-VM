using System.Text;
using System.Windows;
using System.IO;
using AegisVM.Backends;
using AegisVM.Core;
using AegisVM.Host;
using Microsoft.Win32;

namespace AegisVM.Desktop;

public partial class MvpSetupWindow : Window
{
    private readonly MvpVmManager _manager;
    private readonly bool _isFirstRun;
    private MvpAppSettings _settings;
    private BackendHealth? _lastHealth;

    public MvpSetupWindow(MvpVmManager manager, MvpAppSettings settings, bool isFirstRun)
    {
        InitializeComponent();
        _manager = manager;
        _settings = CloneSettings(settings);
        _isFirstRun = isFirstRun;

        PreferredBackendBox.ItemsSource = new[] { "mock", "qemu" };
        UpdateChannelBox.ItemsSource = new[] { "alpha", "beta", "stable" };
        LoadSettingsIntoUi();
        InstallHelpBox.Text = BuildInstallHelp();
        RepairDetectionButton.IsEnabled = false;
    }

    public MvpAppSettings? Result { get; private set; }

    private void LoadSettingsIntoUi()
    {
        Title = _isFirstRun ? "AegisVM First-Run Setup" : "AegisVM Settings";
        TitleText.Text = _isFirstRun ? "First-Run Setup" : "Settings";
        SubtitleText.Text = _isFirstRun
            ? "Confirm the local data root and optionally locate QEMU before creating real VMs."
            : "Update local backend paths, diagnostics preferences, and release-channel metadata.";
        SaveButton.Content = _isFirstRun ? "Save and Continue" : "Save";
        CancelButton.Visibility = _isFirstRun ? Visibility.Collapsed : Visibility.Visible;

        VersionText.Text = _manager.AppVersion;
        DataRootText.Text = _manager.Paths.RootDirectory;
        InstallModeText.Text = string.IsNullOrWhiteSpace(_settings.InstallMode) ? "installed" : _settings.InstallMode;
        SettingsSchemaText.Text = $"{_settings.SchemaVersion} / {MvpAppSettings.CurrentSchemaVersion}";
        LastMigrationText.Text = FormatOptionalDate(_settings.LastMigrationUtc);
        LastRepairCheckText.Text = FormatOptionalDate(_settings.LastRepairCheckUtc);
        PreferredBackendBox.SelectedItem = string.IsNullOrWhiteSpace(_settings.PreferredBackend) ? "mock" : _settings.PreferredBackend;
        UpdateChannelBox.SelectedItem = string.IsNullOrWhiteSpace(_settings.UpdateChannel) ? "alpha" : _settings.UpdateChannel;
        TelemetryBox.IsChecked = _settings.EnableDeveloperTelemetry;
        QemuPathBox.Text = _settings.QemuSystemPath;
        QemuImgPathBox.Text = _settings.QemuImgPath;
        ReleaseRepairBox.Text = BuildReleaseRepairText();
    }

    private async void CheckBackend_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            BackendStatusText.Text = "Checking backend...";
            _settings = BuildSettingsFromUi(markFirstRunComplete: _settings.FirstRunCompleted);
            var health = await _manager.ValidateQemuBackendAsync(_settings);
            _lastHealth = health;
            var repaired = ApplyDetectedPathsIfUseful(health);
            var readiness = await _manager.RunReleaseReadinessAsync(health);
            BackendStatusText.Text = repaired
                ? $"{health.State}: detected paths were applied"
                : $"{health.State}: {health.StatusMessage}";
            BackendDetailsBox.Text = FormatBackendHealth(health);
            ReadinessBox.Text = FormatReadiness(readiness);
            RepairDetectionButton.IsEnabled = HasDetectedRepair(health);
            LastRepairCheckText.Text = FormatOptionalDate(_settings.LastRepairCheckUtc);
            ReleaseRepairBox.Text = BuildReleaseRepairText(readiness);
        }
        catch (Exception ex)
        {
            BackendStatusText.Text = "Backend check failed";
            BackendDetailsBox.Text = ex.ToString();
            ReadinessBox.Text = "Readiness checks were not completed.";
        }
    }

    private async void ExportSetupSupportBundle_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var result = await _manager.ExportSupportBundleAsync("Setup and installer readiness diagnostics");
            ReleaseRepairBox.Text = result.Success
                ? $"{BuildReleaseRepairText()}{Environment.NewLine}Support bundle:{Environment.NewLine}{result.Path}"
                : $"{BuildReleaseRepairText()}{Environment.NewLine}Support bundle failed:{Environment.NewLine}{result.Message}";
        }
        catch (Exception ex)
        {
            ReleaseRepairBox.Text = $"{BuildReleaseRepairText()}{Environment.NewLine}Support bundle failed:{Environment.NewLine}{ex.Message}";
        }
    }

    private void BrowseQemu_Click(object sender, RoutedEventArgs e)
    {
        var path = BrowseExecutable("Select qemu-system-x86_64.exe", "qemu-system-x86_64.exe");
        if (!string.IsNullOrWhiteSpace(path))
        {
            QemuPathBox.Text = path;
        }
    }

    private void BrowseQemuImg_Click(object sender, RoutedEventArgs e)
    {
        var path = BrowseExecutable("Select qemu-img.exe", "qemu-img.exe");
        if (!string.IsNullOrWhiteSpace(path))
        {
            QemuImgPathBox.Text = path;
        }
    }

    private void RepairDetectedPaths_Click(object sender, RoutedEventArgs e)
    {
        if (_lastHealth is null)
        {
            BackendStatusText.Text = "Run a backend check first.";
            return;
        }

        var repaired = ApplyDetectedPathsIfUseful(_lastHealth, force: true);
        BackendStatusText.Text = repaired
            ? "Detected QEMU paths were applied. Save settings to keep them."
            : "No detected QEMU paths are available to apply.";
    }

    private async void Save_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            Result = BuildSettingsFromUi(markFirstRunComplete: true);
            await _manager.SaveSettingsAsync(Result);
            DialogResult = true;
            Close();
        }
        catch (Exception ex)
        {
            BackendStatusText.Text = "Settings save failed";
            BackendDetailsBox.Text = ex.Message;
            SetupTabs.SelectedIndex = 1;
        }
    }

    private async void Skip_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            Result = BuildSettingsFromUi(markFirstRunComplete: true);
            await _manager.SaveSettingsAsync(Result);
            DialogResult = true;
            Close();
        }
        catch (Exception ex)
        {
            BackendStatusText.Text = "Settings save failed";
            BackendDetailsBox.Text = ex.Message;
            SetupTabs.SelectedIndex = 1;
        }
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }

    private MvpAppSettings BuildSettingsFromUi(bool markFirstRunComplete)
    {
        return new MvpAppSettings
        {
            SchemaVersion = Math.Max(1, _settings.SchemaVersion),
            FirstRunCompleted = markFirstRunComplete,
            PreferredBackend = PreferredBackendBox.SelectedItem?.ToString() ?? "mock",
            QemuSystemPath = QemuPathBox.Text.Trim(),
            QemuImgPath = QemuImgPathBox.Text.Trim(),
            UpdateChannel = UpdateChannelBox.SelectedItem?.ToString() ?? "alpha",
            InstallMode = _settings.InstallMode,
            LastKnownDataRoot = _settings.LastKnownDataRoot,
            EnableDeveloperTelemetry = TelemetryBox.IsChecked == true,
            LastBackendCheckUtc = _settings.LastBackendCheckUtc,
            LastMigrationUtc = _settings.LastMigrationUtc,
            LastRepairCheckUtc = _settings.LastRepairCheckUtc
        };
    }

    private string? BrowseExecutable(string title, string expectedFileName)
    {
        var dialog = new OpenFileDialog
        {
            Title = title,
            Filter = "Executables (*.exe)|*.exe|All files (*.*)|*.*",
            FileName = expectedFileName
        };

        return dialog.ShowDialog(this) == true ? dialog.FileName : null;
    }

    private static MvpAppSettings CloneSettings(MvpAppSettings settings)
    {
        return new MvpAppSettings
        {
            SchemaVersion = settings.SchemaVersion,
            FirstRunCompleted = settings.FirstRunCompleted,
            PreferredBackend = settings.PreferredBackend,
            QemuSystemPath = settings.QemuSystemPath,
            QemuImgPath = settings.QemuImgPath,
            UpdateChannel = settings.UpdateChannel,
            InstallMode = settings.InstallMode,
            LastKnownDataRoot = settings.LastKnownDataRoot,
            EnableDeveloperTelemetry = settings.EnableDeveloperTelemetry,
            LastBackendCheckUtc = settings.LastBackendCheckUtc,
            LastMigrationUtc = settings.LastMigrationUtc,
            LastRepairCheckUtc = settings.LastRepairCheckUtc
        };
    }

    private static string FormatBackendHealth(BackendHealth health)
    {
        var text = new StringBuilder();
        text.AppendLine($"Backend: {health.BackendName}");
        text.AppendLine($"Version: {(string.IsNullOrWhiteSpace(health.BackendVersion) ? "unknown" : health.BackendVersion)}");
        text.AppendLine($"qemu-system: {health.QemuPath ?? "not found"}");
        text.AppendLine($"qemu-img: {health.QemuImgPath ?? "not found"}");
        text.AppendLine($"UEFI firmware: {health.FirmwarePath ?? "not found"}");
        text.AppendLine($"WHPX: {(health.WhpxAvailable ? "available" : "not enabled")}");
        text.AppendLine($"Hyper-V: {(health.HyperVFeatureEnabled ? "enabled" : "not enabled")}");
        text.AppendLine();

        text.AppendLine("Warnings:");
        if (health.Warnings.Count == 0)
        {
            text.AppendLine("- None");
        }
        else
        {
            foreach (var warning in health.Warnings)
            {
                text.AppendLine($"- {warning}");
            }
        }

        text.AppendLine();
        text.AppendLine("Capabilities:");
        foreach (var capability in health.Capabilities)
        {
            text.AppendLine($"- {(capability.IsAvailable ? "OK" : "Missing")}: {capability.Name} - {capability.Detail}");
        }

        text.AppendLine();
        text.AppendLine("Recovery suggestions:");
        if (health.State == BackendHealthState.MissingDependency)
        {
            text.AppendLine("- Install QEMU for Windows, then run Check Backend again.");
            text.AppendLine("- If QEMU is installed, browse directly to qemu-system-x86_64.exe and qemu-img.exe.");
            text.AppendLine("- Keep Mock selected until QEMU validates.");
        }
        else if (!File.Exists(health.QemuImgPath))
        {
            text.AppendLine("- qemu-img is needed for disk creation. Select qemu-img.exe from the same folder as QEMU.");
        }
        else if (!File.Exists(health.FirmwarePath))
        {
            text.AppendLine("- UEFI firmware was not found. BIOS boot may work, but UEFI guests need OVMF/edk2 firmware.");
        }
        else
        {
            text.AppendLine("- Backend looks usable. Save settings and create a VM with the QEMU backend.");
        }

        return text.ToString();
    }

    private static string FormatReadiness(ReleaseReadinessReport report)
    {
        var text = new StringBuilder();
        text.AppendLine($"Overall: {report.OverallStatus}");
        text.AppendLine($"Version: {report.AppVersion}");
        text.AppendLine($"Checked: {report.TimestampUtc:O}");
        text.AppendLine();
        foreach (var check in report.Checks)
        {
            text.AppendLine($"[{check.Status}] {check.Name}");
            text.AppendLine(check.Detail);
            text.AppendLine();
        }

        text.AppendLine("Support exports are local only and exclude VM disks, ISO files, and memory dumps by default.");
        return text.ToString();
    }

    private string BuildReleaseRepairText(ReleaseReadinessReport? report = null)
    {
        var text = new StringBuilder();
        text.AppendLine("Release packaging posture");
        text.AppendLine($"- App version: {_manager.AppVersion}");
        text.AppendLine($"- Install mode: {_settings.InstallMode}");
        text.AppendLine($"- Data root: {_manager.Paths.RootDirectory}");
        text.AppendLine($"- Update channel: {UpdateChannelBox.SelectedItem ?? _settings.UpdateChannel}");
        text.AppendLine($"- Settings schema: {_settings.SchemaVersion} / {MvpAppSettings.CurrentSchemaVersion}");
        text.AppendLine($"- Last migration: {FormatOptionalDate(_settings.LastMigrationUtc)}");
        text.AppendLine($"- Last repair check: {FormatOptionalDate(_settings.LastRepairCheckUtc)}");
        text.AppendLine();
        text.AppendLine("Repair rules");
        text.AppendLine("- Backend detection can update QEMU paths only after you save settings.");
        text.AppendLine("- Repair actions do not silently install QEMU, Windows features, certificates, or drivers.");
        text.AppendLine("- Uninstall preserves VM profiles, disks, snapshots, and exports by default.");
        text.AppendLine("- Support bundles are local zip files and exclude disks, ISOs, and memory dumps.");

        if (report is not null)
        {
            text.AppendLine();
            text.AppendLine($"Latest readiness: {report.OverallStatus}");
            foreach (var check in report.Checks)
            {
                text.AppendLine($"[{check.Status}] {check.Name}: {check.Detail}");
            }
        }

        return text.ToString();
    }

    private static string FormatOptionalDate(DateTimeOffset? value)
    {
        return value.HasValue ? value.Value.ToLocalTime().ToString("g") : "Never";
    }

    private bool ApplyDetectedPathsIfUseful(BackendHealth health, bool force = false)
    {
        var changed = false;
        if (!string.IsNullOrWhiteSpace(health.QemuPath) && File.Exists(health.QemuPath) &&
            (force || string.IsNullOrWhiteSpace(QemuPathBox.Text) || !File.Exists(QemuPathBox.Text)))
        {
            QemuPathBox.Text = health.QemuPath;
            changed = true;
        }

        if (!string.IsNullOrWhiteSpace(health.QemuImgPath) && File.Exists(health.QemuImgPath) &&
            (force || string.IsNullOrWhiteSpace(QemuImgPathBox.Text) || !File.Exists(QemuImgPathBox.Text)))
        {
            QemuImgPathBox.Text = health.QemuImgPath;
            changed = true;
        }

        if (changed)
        {
            PreferredBackendBox.SelectedItem = "qemu";
        }

        return changed;
    }

    private static bool HasDetectedRepair(BackendHealth health)
    {
        return (!string.IsNullOrWhiteSpace(health.QemuPath) && File.Exists(health.QemuPath)) ||
            (!string.IsNullOrWhiteSpace(health.QemuImgPath) && File.Exists(health.QemuImgPath));
    }

    private static string BuildInstallHelp()
    {
        return """
QEMU backend setup

1. Install QEMU for Windows.
   Official download page: https://www.qemu.org/download/

2. After installing, return here and click Check Backend.
   AegisVM will look for:
   - qemu-system-x86_64.exe
   - qemu-img.exe
   - OVMF/edk2 firmware for UEFI boot
   - Windows Hypervisor Platform availability

3. If QEMU is detected, click Use Detected or let the checker fill empty/broken paths.

4. If QEMU is not detected, browse manually:
   - qemu-system-x86_64.exe is the VM runner.
   - qemu-img.exe creates qcow2/raw virtual disks.

5. If WHPX is unavailable, QEMU can still use software emulation, but it will be much slower.
   Enable Windows Hypervisor Platform from Windows optional features when you want acceleration.

Recovery guidance

- Missing QEMU: install QEMU, then run Check Backend again.
- Missing qemu-img: select qemu-img.exe from the QEMU install folder.
- Missing UEFI firmware: use BIOS mode for simple Linux tests, or install a QEMU build that includes OVMF/edk2 firmware.
- Boot fails immediately: confirm the ISO is bootable and matches the selected OS template.
- Display fails: switch the VM console mode to Headless Logs Only and inspect backend logs.

AegisVM never silently installs QEMU, drivers, certificates, or Windows optional features.
""";
    }
}
