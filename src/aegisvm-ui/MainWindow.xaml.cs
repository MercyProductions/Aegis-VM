using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Threading;
using AegisVM.Backends;
using AegisVM.Core;
using AegisVM.Host;
using Microsoft.Win32;

namespace AegisVM.Desktop;

public partial class MainWindow : Window, INotifyPropertyChanged
{
    private static readonly BackendChoice[] BackendChoices =
    [
        new("mock", "Mock"),
        new("qemu", "QEMU")
    ];

    private readonly MvpVmManager _manager;
    private readonly DispatcherTimer _runtimePollTimer;
    private readonly DispatcherTimer _automationTimer;
    private VmProfile? _selectedVm;
    private VmSnapshotDefinition? _selectedSnapshot;
    private VirtualDiskDefinition? _selectedDisk;
    private PortForwardRule? _selectedPortRule;
    private VmTemplateDefinition? _selectedTemplate;
    private MvpAppSettings _settings = new();
    private bool _isPollingRuntime;
    private bool _isRunningAutomation;
    private string _timelineFilter = "All";

    public MainWindow()
    {
        InitializeComponent();

        var paths = AegisPaths.CreateDefault();
        _manager = new MvpVmManager(paths, new MockVirtualizationBackend());
        _manager.EventEmitted += Manager_EventEmitted;
        _manager.LogEmitted += Manager_LogEmitted;
        _runtimePollTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(2)
        };
        _runtimePollTimer.Tick += RuntimePollTimer_Tick;
        _automationTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(60)
        };
        _automationTimer.Tick += AutomationTimer_Tick;

        DataContext = this;
    }

    public ObservableCollection<VmProfile> VmProfiles { get; } = [];
    public ObservableCollection<VmLogEntry> Logs { get; } = [];
    public ObservableCollection<VmEvent> Timeline { get; } = [];
    public ObservableCollection<VmSnapshotDefinition> Snapshots { get; } = [];
    public ObservableCollection<VirtualDiskDefinition> Disks { get; } = [];
    public ObservableCollection<VirtualNetworkDefinition> NetworkProfiles { get; } = [];
    public ObservableCollection<PortForwardRule> PortRules { get; } = [];
    public ObservableCollection<PerformanceProfileDefinition> PerformanceProfiles { get; } = [];
    public ObservableCollection<VmTemplateDefinition> Templates { get; } = [];

    public event PropertyChangedEventHandler? PropertyChanged;

    private async void Window_Loaded(object sender, RoutedEventArgs e)
    {
        BackendText.Text = $"{_manager.BackendName} + QEMU";
        VersionText.Text = $"v{_manager.AppVersion}";
        ConfigRootText.Text = _manager.Paths.RootDirectory;
        PerformanceProfileBox.ItemsSource = PerformanceProfiles;
        DiskCacheModeBox.ItemsSource = new[] { DiskCacheMode.Writeback, DiskCacheMode.Writethrough, DiskCacheMode.None, DiskCacheMode.Unsafe };
        DiskCacheModeBox.SelectedItem = DiskCacheMode.Writeback;
        AccelerationModeBox.ItemsSource = new[] { AccelerationMode.Auto, AccelerationMode.Whpx, AccelerationMode.Tcg };
        AccelerationModeBox.SelectedItem = AccelerationMode.Auto;
        NetworkBox.ItemsSource = new[] { NetworkMode.Nat, NetworkMode.HostOnly, NetworkMode.Bridged, NetworkMode.Internal, NetworkMode.Disabled };
        NetworkBox.SelectedItem = NetworkMode.Nat;
        NetworkProfileBox.ItemsSource = NetworkProfiles;
        NetworkAdapterBox.ItemsSource = new[] { NetworkAdapterModel.E1000, NetworkAdapterModel.VirtioNet, NetworkAdapterModel.Rtl8139 };
        NetworkAdapterBox.SelectedItem = NetworkAdapterModel.E1000;
        ProtocolBox.ItemsSource = new[] { "tcp", "udp" };
        ProtocolBox.SelectedItem = "tcp";
        BackendSelectionBox.ItemsSource = BackendChoices;
        BackendSelectionBox.SelectedValue = "mock";
        DiskFormatBox.ItemsSource = new[] { DiskFormat.Qcow2, DiskFormat.Raw };
        DiskFormatBox.SelectedItem = DiskFormat.Qcow2;
        ConsoleModeBox.ItemsSource = new[] { ConsoleDisplayMode.ExternalWindow, ConsoleDisplayMode.ExternalFullscreen, ConsoleDisplayMode.HeadlessLogsOnly };
        ConsoleModeBox.SelectedItem = ConsoleDisplayMode.ExternalWindow;
        SnapshotCadenceBox.ItemsSource = new[] { AutomationCadence.Disabled, AutomationCadence.Hourly, AutomationCadence.Daily, AutomationCadence.Weekly };
        SnapshotCadenceBox.SelectedItem = AutomationCadence.Disabled;
        TimelineFilterBox.ItemsSource = new[] { "All", "lifecycle", "backend", "diagnostics", "crash", "network", "storage", "snapshot", "performance", "template", "clone", "console" };
        TimelineFilterBox.SelectedItem = "All";
        var timelineView = CollectionViewSource.GetDefaultView(Timeline);
        if (timelineView is not null)
        {
            timelineView.Filter = FilterTimeline;
        }
        _settings = await _manager.LoadSettingsAsync();
        await ReloadNetworkProfilesAsync();
        ReloadTemplates();

        foreach (var evt in _manager.LoadRecentEvents())
        {
            Timeline.Add(evt);
        }

        foreach (var entry in _manager.LoadRecentLogs())
        {
            Logs.Add(entry);
        }

        if (!_settings.FirstRunCompleted)
        {
            await ShowSetupAsync(isFirstRun: true);
        }

        await ReloadProfilesAsync();
        AddDesktopLog(LogLevel.Info, "MVP release-candidate shell is ready.");
        _runtimePollTimer.Start();
        _automationTimer.Start();
        _ = RunAutomationTickAsync(allowAutoStart: true);
    }

    private async void CreateVm_Click(object sender, RoutedEventArgs e)
    {
        var wizard = new CreateVmWizardWindow(_settings)
        {
            Owner = this
        };

        if (wizard.ShowDialog() != true || wizard.Result is null)
        {
            return;
        }

        try
        {
            var profile = await _manager.CreateProfileAsync(wizard.Result);
            VmProfiles.Add(profile);
            SelectVm(profile);
            AddDesktopLog(LogLevel.Info, $"Created '{profile.Name}' through the VM wizard.");
        }
        catch (Exception ex)
        {
            AddDesktopLog(LogLevel.Error, ex.Message);
        }
    }

    private async void StartVm_Click(object sender, RoutedEventArgs e)
    {
        if (!TryGetSelectedVm(out var profile))
        {
            return;
        }

        await RunVmActionAsync(profile, () => _manager.StartAsync(profile), "start");
    }

    private async void SaveVm_Click(object sender, RoutedEventArgs e)
    {
        if (!TryGetSelectedVm(out var profile))
        {
            return;
        }

        try
        {
            if (!int.TryParse(CpuBox.Text, out var cpuCount))
            {
                AddDesktopLog(LogLevel.Error, "CPU count must be a whole number.");
                return;
            }

            if (!int.TryParse(MemoryBox.Text, out var memoryMb))
            {
                AddDesktopLog(LogLevel.Error, "Memory must be a whole number of MB.");
                return;
            }

            var networkMode = NetworkBox.SelectedItem is NetworkMode selectedNetwork
                ? selectedNetwork
                : NetworkMode.Nat;

            await _manager.SaveProfileAsync(profile, NameBox.Text, GuestOsBox.Text, IsoEditBox.Text, cpuCount, memoryMb, networkMode);
            CollectionViewSource.GetDefaultView(VmProfiles)?.Refresh();
            UpdateSelectedVmPanel();
            AddDesktopLog(LogLevel.Info, $"Saved '{profile.Name}'.");
        }
        catch (Exception ex)
        {
            AddDesktopLog(LogLevel.Error, ex.Message);
        }
    }

    private async void StopVm_Click(object sender, RoutedEventArgs e)
    {
        if (!TryGetSelectedVm(out var profile))
        {
            return;
        }

        await RunVmActionAsync(profile, () => _manager.StopAsync(profile), "stop");
    }

    private async void RestartVm_Click(object sender, RoutedEventArgs e)
    {
        if (!TryGetSelectedVm(out var profile))
        {
            return;
        }

        await RunVmActionAsync(profile, () => _manager.RestartAsync(profile), "restart");
    }

    private async void OpenDisplay_Click(object sender, RoutedEventArgs e)
    {
        if (!TryGetSelectedVm(out var profile))
        {
            return;
        }

        await RunVmActionAsync(profile, () => _manager.OpenConsoleAsync(profile), "open display");
    }

    private async void SaveConsoleMode_Click(object sender, RoutedEventArgs e)
    {
        if (!TryGetSelectedVm(out var profile))
        {
            return;
        }

        var mode = ConsoleModeBox.SelectedItem is ConsoleDisplayMode selectedMode
            ? selectedMode
            : ConsoleDisplayMode.ExternalWindow;
        await RunVmActionAsync(profile, () => _manager.SaveConsoleModeAsync(profile, mode), "save console mode");
    }

    private async void ToggleFullscreen_Click(object sender, RoutedEventArgs e)
    {
        if (!TryGetSelectedVm(out var profile))
        {
            return;
        }

        await RunVmActionAsync(profile, () => _manager.ToggleFullscreenConsoleAsync(profile), "toggle fullscreen");
    }

    private async void SendCtrlAltDelete_Click(object sender, RoutedEventArgs e)
    {
        if (!TryGetSelectedVm(out var profile))
        {
            return;
        }

        await RunVmActionAsync(profile, () => _manager.SendCtrlAltDeleteAsync(profile), "send Ctrl+Alt+Del");
    }

    private async void RefreshConsole_Click(object sender, RoutedEventArgs e)
    {
        await RefreshConsoleStatusForSelectedAsync();
    }

    private async void SaveAutomation_Click(object sender, RoutedEventArgs e)
    {
        if (!TryGetSelectedVm(out var profile))
        {
            return;
        }

        if (!TryParseInt(StartupDelayBox.Text, "Startup delay", out var startupDelay)
            || !TryParseInt(ShutdownTimeoutBox.Text, "Shutdown timeout", out var shutdownTimeout)
            || !TryParseInt(SnapshotRetentionBox.Text, "Snapshot retention", out var snapshotRetention)
            || !TryParseInt(CommandTimeoutBox.Text, "Command timeout", out var commandTimeout))
        {
            return;
        }

        var cadence = SnapshotCadenceBox.SelectedItem is AutomationCadence selectedCadence
            ? selectedCadence
            : AutomationCadence.Disabled;

        var result = await _manager.SaveAutomationSettingsAsync(
            profile,
            AutoStartBox.IsChecked == true,
            PreStartCommandBox.Text,
            PostStopCommandBox.Text,
            cadence,
            snapshotRetention,
            AutoCleanSnapshotsBox.IsChecked == true,
            startupDelay,
            shutdownTimeout,
            commandTimeout);

        UpdateAutomationSummary(profile);
        AddDesktopLog(result.Succeeded ? LogLevel.Info : LogLevel.Error, $"save automation: {result.Message}");
    }

    private async void RunMaintenance_Click(object sender, RoutedEventArgs e)
    {
        await RunAutomationTickAsync(allowAutoStart: false);
    }

    private void TimelineFilter_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        _timelineFilter = TimelineFilterBox.SelectedItem as string ?? "All";
        CollectionViewSource.GetDefaultView(Timeline)?.Refresh();
    }

    private void BrowseIsoForSelected_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Select installer ISO",
            Filter = "ISO images (*.iso)|*.iso|All files (*.*)|*.*"
        };

        if (dialog.ShowDialog(this) == true)
        {
            IsoEditBox.Text = dialog.FileName;
        }
    }

    private async void SaveBackend_Click(object sender, RoutedEventArgs e)
    {
        if (!TryGetSelectedVm(out var profile))
        {
            return;
        }

        var backendId = BackendSelectionBox.SelectedValue as string ?? "mock";
        try
        {
            await _manager.SaveBackendSelectionAsync(profile, backendId);
            CollectionViewSource.GetDefaultView(VmProfiles)?.Refresh();
            UpdateSelectedVmPanel();
            AddDesktopLog(LogLevel.Info, $"Saved backend target '{backendId}' for '{profile.Name}'.");
        }
        catch (Exception ex)
        {
            AddDesktopLog(LogLevel.Error, $"Backend target save failed: {ex.Message}");
        }
    }

    private async void ValidateQemu_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            BackendStatusText.Text = "Checking QEMU...";
            var health = await _manager.ValidateQemuBackendAsync();
            UpdateBackendStatus(health);
            AddDesktopLog(
                health.State is BackendHealthState.Ready or BackendHealthState.Warning ? LogLevel.Info : LogLevel.Warning,
                health.StatusMessage);
        }
        catch (Exception ex)
        {
            BackendStatusText.Text = "QEMU check failed";
            BackendWarningsBox.Text = ex.Message;
            AddDesktopLog(LogLevel.Error, $"QEMU validation failed: {ex.Message}");
        }
    }

    private async void PreviewLaunch_Click(object sender, RoutedEventArgs e)
    {
        if (!TryGetSelectedVm(out var profile))
        {
            return;
        }

        if (_manager.GetBackendSelection(profile) != "qemu")
        {
            AddDesktopLog(LogLevel.Warning, "Choose QEMU as the VM backend target before generating a launch preview.");
            return;
        }

        try
        {
            LaunchPreviewBox.Text = "Generating QEMU launch preview...";
            var plan = await _manager.BuildQemuLaunchPlanAsync(profile);
            LaunchPreviewBox.Text = FormatLaunchPlan(plan);
            BackendWarningsBox.Text = FormatPlanWarnings(plan);
            AddDesktopLog(
                plan.IsValid ? LogLevel.Info : LogLevel.Warning,
                plan.IsValid
                    ? $"Generated QEMU launch preview for '{profile.Name}'."
                    : $"QEMU launch preview has validation issues for '{profile.Name}'.");
        }
        catch (Exception ex)
        {
            LaunchPreviewBox.Text = ex.Message;
            AddDesktopLog(LogLevel.Error, $"QEMU launch preview failed: {ex.Message}");
        }
    }

    private async void RunDiagnostics_Click(object sender, RoutedEventArgs e)
    {
        if (!TryGetSelectedVm(out var profile))
        {
            return;
        }

        try
        {
            BackendWarningsBox.Text = "Running backend diagnostics...";
            var report = await _manager.RunDiagnosticsAsync(profile);
            BackendWarningsBox.Text = FormatDiagnostics(report);
            AddDesktopLog(
                report.WorstSeverity == BackendDiagnosticSeverity.Error ? LogLevel.Error : LogLevel.Info,
                $"Diagnostics completed for '{profile.Name}' with {report.WorstSeverity} severity.");
            CollectionViewSource.GetDefaultView(VmProfiles)?.Refresh();
            UpdateSelectedVmPanel();
            UpdateDashboardCounts();
        }
        catch (Exception ex)
        {
            BackendWarningsBox.Text = ex.Message;
            AddDesktopLog(LogLevel.Error, $"Diagnostics failed: {ex.Message}");
        }
    }

    private async void ForceStop_Click(object sender, RoutedEventArgs e)
    {
        if (!TryGetSelectedVm(out var profile))
        {
            return;
        }

        var result = MessageBox.Show(
            $"Force stop '{profile.Name}' if a QEMU process is stuck?",
            "Force Stop VM",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);
        if (result != MessageBoxResult.Yes)
        {
            return;
        }

        await RunVmActionAsync(profile, () => _manager.ForceStopAsync(profile), "force stop");
        await RunDiagnosticsForSelectedAsync();
    }

    private async void CleanupStaleLock_Click(object sender, RoutedEventArgs e)
    {
        if (!TryGetSelectedVm(out var profile))
        {
            return;
        }

        await RunVmActionAsync(profile, () => _manager.CleanupStaleRuntimeAsync(profile), "cleanup stale lock");
        await RunDiagnosticsForSelectedAsync();
    }

    private async void CreateSnapshot_Click(object sender, RoutedEventArgs e)
    {
        if (!TryGetSelectedVm(out var profile))
        {
            return;
        }

        try
        {
            var result = await _manager.CreateSnapshotAsync(profile, SnapshotNameBox.Text, SnapshotNotesBox.Text, SnapshotTagsBox.Text);
            if (result.Succeeded && result.Value is not null)
            {
                RefreshSnapshotTimeline(result.Value.Id);
            }

            AddDesktopLog(result.Succeeded ? LogLevel.Info : LogLevel.Error, result.Message);
        }
        catch (Exception ex)
        {
            AddDesktopLog(LogLevel.Error, $"Snapshot creation failed: {ex.Message}");
        }
    }

    private async void SaveSnapshot_Click(object sender, RoutedEventArgs e)
    {
        if (!TryGetSelectedVm(out var profile) || !TryGetSelectedSnapshot(out var snapshot))
        {
            return;
        }

        try
        {
            var result = await _manager.UpdateSnapshotMetadataAsync(profile, snapshot, SnapshotNameBox.Text, SnapshotNotesBox.Text, SnapshotTagsBox.Text);
            RefreshSnapshotTimeline(snapshot.Id);
            AddDesktopLog(result.Succeeded ? LogLevel.Info : LogLevel.Error, result.Message);
        }
        catch (Exception ex)
        {
            AddDesktopLog(LogLevel.Error, $"Snapshot update failed: {ex.Message}");
        }
    }

    private async void RestoreSnapshot_Click(object sender, RoutedEventArgs e)
    {
        if (!TryGetSelectedVm(out var profile) || !TryGetSelectedSnapshot(out var snapshot))
        {
            return;
        }

        var result = MessageBox.Show(
            $"{_manager.GetSnapshotSafetySummary(profile, snapshot)}\n\nRestore snapshot '{snapshot.Name}'?\n\nThe VM must be stopped. Guest memory and unsaved runtime state are not restored.",
            "Confirm Snapshot Restore",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);
        if (result != MessageBoxResult.Yes)
        {
            return;
        }

        try
        {
            var restore = await _manager.RestoreSnapshotAsync(profile, snapshot);
            AddDesktopLog(restore.Succeeded ? LogLevel.Warning : LogLevel.Error, restore.Message);
            RefreshSnapshotTimeline(snapshot.Id);
        }
        catch (Exception ex)
        {
            AddDesktopLog(LogLevel.Error, $"Snapshot restore placeholder failed: {ex.Message}");
        }
    }

    private async void DeleteSnapshot_Click(object sender, RoutedEventArgs e)
    {
        if (!TryGetSelectedVm(out var profile) || !TryGetSelectedSnapshot(out var snapshot))
        {
            return;
        }

        var result = MessageBox.Show(
            $"Delete snapshot '{snapshot.Name}'?\n\nFor QEMU qcow2 snapshots this removes the internal snapshot from each referenced disk. The VM must be stopped.",
            "Delete Snapshot",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);
        if (result != MessageBoxResult.Yes)
        {
            return;
        }

        try
        {
            var delete = await _manager.DeleteSnapshotAsync(profile, snapshot);
            RefreshSnapshotTimeline();
            AddDesktopLog(delete.Succeeded ? LogLevel.Warning : LogLevel.Error, delete.Message);
        }
        catch (Exception ex)
        {
            AddDesktopLog(LogLevel.Error, $"Snapshot delete failed: {ex.Message}");
        }
    }

    private async void CheckSnapshot_Click(object sender, RoutedEventArgs e)
    {
        if (!TryGetSelectedVm(out var profile) || !TryGetSelectedSnapshot(out var snapshot))
        {
            return;
        }

        try
        {
            var report = await _manager.ValidateSnapshotIntegrityAsync(profile, snapshot);
            RefreshSnapshotTimeline(snapshot.Id);
            AddDesktopLog(report.Status == DiagnosticStatus.Pass ? LogLevel.Info : LogLevel.Error, report.Summary);
            MessageBox.Show(report.Summary, "Snapshot Integrity", MessageBoxButton.OK, report.Status == DiagnosticStatus.Pass ? MessageBoxImage.Information : MessageBoxImage.Warning);
        }
        catch (Exception ex)
        {
            AddDesktopLog(LogLevel.Error, $"Snapshot integrity check failed: {ex.Message}");
        }
    }

    private void SnapshotExportPlan_Click(object sender, RoutedEventArgs e)
    {
        if (!TryGetSelectedVm(out var profile))
        {
            return;
        }

        var plan = _manager.GetSnapshotExportImportPlan(profile, _selectedSnapshot);
        SnapshotSafetyText.Text = plan;
        AddDesktopLog(LogLevel.Info, "Displayed snapshot export/import plan.");
        MessageBox.Show(plan, "Snapshot Export / Import Plan", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private async void CreateDisk_Click(object sender, RoutedEventArgs e)
    {
        if (!TryGetSelectedVm(out var profile))
        {
            return;
        }

        if (!long.TryParse(DiskSizeBox.Text, out var capacityGb))
        {
            AddDesktopLog(LogLevel.Error, "Disk size must be a whole number of GB.");
            return;
        }

        var format = DiskFormatBox.SelectedItem is DiskFormat selectedFormat
            ? selectedFormat
            : DiskFormat.Qcow2;

        try
        {
            var result = await _manager.CreateDiskAsync(profile, DiskNameBox.Text, capacityGb, format, attach: true);
            if (result.Succeeded && result.Value is not null)
            {
                RefreshDiskCatalog(result.Value.Id);
                CollectionViewSource.GetDefaultView(VmProfiles)?.Refresh();
                UpdateSelectedVmPanel();
            }

            AddDesktopLog(result.Succeeded ? LogLevel.Info : LogLevel.Error, result.Message);
        }
        catch (Exception ex)
        {
            AddDesktopLog(LogLevel.Error, $"Disk creation failed: {ex.Message}");
        }
    }

    private async void AttachDisk_Click(object sender, RoutedEventArgs e)
    {
        if (!TryGetSelectedVm(out var profile) || !TryGetSelectedDisk(out var disk))
        {
            return;
        }

        await RunDiskActionAsync(profile, disk, () => _manager.AttachDiskAsync(profile, disk), "attach disk");
    }

    private async void DetachDisk_Click(object sender, RoutedEventArgs e)
    {
        if (!TryGetSelectedVm(out var profile) || !TryGetSelectedDisk(out var disk))
        {
            return;
        }

        var result = MessageBox.Show(
            $"Detach disk '{disk.DisplayName}' from '{profile.Name}'?\n\nThe backing file will be preserved.",
            "Detach Disk",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);
        if (result != MessageBoxResult.Yes)
        {
            return;
        }

        await RunDiskActionAsync(profile, disk, () => _manager.DetachDiskAsync(profile, disk), "detach disk");
    }

    private async void DeleteDisk_Click(object sender, RoutedEventArgs e)
    {
        if (!TryGetSelectedVm(out var profile) || !TryGetSelectedDisk(out var disk))
        {
            return;
        }

        var warning = disk.IsAttached
            ? "This disk is currently attached. Deleting it will remove it from the VM profile."
            : "This disk is detached.";
        var result = MessageBox.Show(
            $"{warning}\n\nDelete disk metadata for '{disk.DisplayName}' and also delete the backing file if it is inside this VM's disk folder?",
            "Delete Disk",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);
        if (result != MessageBoxResult.Yes)
        {
            return;
        }

        await RunDiskActionAsync(profile, disk, () => _manager.DeleteDiskAsync(profile, disk, deleteBackingFile: true, allowAttachedDelete: true), "delete disk");
    }

    private async void CloneDisk_Click(object sender, RoutedEventArgs e)
    {
        if (!TryGetSelectedVm(out var profile) || !TryGetSelectedDisk(out var disk))
        {
            return;
        }

        await RunDiskActionAsync(profile, disk, () => _manager.CloneDiskPlaceholderAsync(profile, disk), "clone disk");
    }

    private async void ResizeDisk_Click(object sender, RoutedEventArgs e)
    {
        if (!TryGetSelectedVm(out var profile) || !TryGetSelectedDisk(out var disk))
        {
            return;
        }

        await RunDiskActionAsync(profile, disk, () => _manager.ResizeDiskPlaceholderAsync(profile, disk), "resize disk");
    }

    private async void DeleteVm_Click(object sender, RoutedEventArgs e)
    {
        if (!TryGetSelectedVm(out var profile))
        {
            return;
        }

        var result = MessageBox.Show(
            $"Delete VM profile '{profile.Name}'?\n\nThis removes the profile metadata from the manager. Disk cleanup remains explicit in the disk manager.",
            "Delete VM Profile",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);

        if (result != MessageBoxResult.Yes)
        {
            return;
        }

        await _manager.DeleteAsync(profile);
        VmProfiles.Remove(profile);
        SelectVm(VmProfiles.FirstOrDefault());
        RefreshViews();
    }

    private async void ExportVm_Click(object sender, RoutedEventArgs e)
    {
        if (!TryGetSelectedVm(out var profile))
        {
            return;
        }

        var dialog = new SaveFileDialog
        {
            Title = "Export VM profile",
            Filter = "Aegis VM profile (*.aegisvm.json)|*.aegisvm.json|JSON files (*.json)|*.json|All files (*.*)|*.*",
            FileName = $"{SanitizeFileName(profile.Name)}.aegisvm.json"
        };

        if (dialog.ShowDialog(this) != true)
        {
            return;
        }

        try
        {
            await _manager.ExportProfileAsync(profile, dialog.FileName);
            AddDesktopLog(LogLevel.Info, $"Exported '{profile.Name}'.");
        }
        catch (Exception ex)
        {
            AddDesktopLog(LogLevel.Error, $"Export failed: {ex.Message}");
        }
    }

    private async void ImportVm_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Import VM profile",
            Filter = "Aegis VM profile (*.aegisvm.json)|*.aegisvm.json|JSON files (*.json)|*.json|All files (*.*)|*.*"
        };

        if (dialog.ShowDialog(this) != true)
        {
            return;
        }

        try
        {
            var profile = await _manager.ImportProfileAsync(dialog.FileName);
            VmProfiles.Add(profile);
            SelectVm(profile);
            AddDesktopLog(LogLevel.Info, $"Imported '{profile.Name}'.");
        }
        catch (Exception ex)
        {
            AddDesktopLog(LogLevel.Error, $"Import failed: {ex.Message}");
        }
    }

    private async void Refresh_Click(object sender, RoutedEventArgs e)
    {
        await ReloadProfilesAsync();
        AddDesktopLog(LogLevel.Info, "Reloaded profiles from config store.");
    }

    private async void Setup_Click(object sender, RoutedEventArgs e)
    {
        await ShowSetupAsync(isFirstRun: false);
    }

    private async Task ShowSetupAsync(bool isFirstRun)
    {
        var setup = new MvpSetupWindow(_manager, _settings, isFirstRun)
        {
            Owner = this
        };

        if (setup.ShowDialog() == true && setup.Result is not null)
        {
            _settings = setup.Result;
            BackendText.Text = _settings.PreferredBackend == "qemu"
                ? $"{_manager.BackendName} + QEMU preferred"
                : $"{_manager.BackendName} + QEMU";
            AddDesktopLog(LogLevel.Info, isFirstRun ? "Completed first-run setup." : "Saved app settings.");
        }
    }

    private async void ExportLogs_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var path = await _manager.ExportLogsAsync(_selectedVm?.Id);
            AddDesktopLog(LogLevel.Info, $"Exported logs to {path}");
            MessageBox.Show(
                $"Log export created:\n{path}\n\nVM disks, ISO files, and memory dumps are not included.",
                "Logs Exported",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            AddDesktopLog(LogLevel.Error, $"Log export failed: {ex.Message}");
            MessageBox.Show(ex.Message, "Log Export Failed", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void ExportMetrics_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var path = await _manager.ExportMetricsReportAsync(_selectedVm?.Id);
            AddDesktopLog(LogLevel.Info, $"Exported metrics report to {path}");
            MessageBox.Show(
                $"Metrics report exported:\n{path}",
                "Metrics Report Exported",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            AddDesktopLog(LogLevel.Error, $"Metrics export failed: {ex.Message}");
            MessageBox.Show(ex.Message, "Metrics Export Failed", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void ExportSupportBundle_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var result = await _manager.ExportSupportBundleAsync("MVP release-candidate diagnostics export");
            if (!result.Success)
            {
                AddDesktopLog(LogLevel.Error, $"Support bundle failed: {result.Message}");
                MessageBox.Show(result.Message, "Support Bundle Failed", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            AddDesktopLog(LogLevel.Info, $"Support bundle created at {result.Path}");
            MessageBox.Show(
                $"Support bundle created:\n{result.Path}\n\nIncluded files: {result.IncludedFiles.Count}\nVM disks, ISO files, and memory dumps are excluded.",
                "Support Bundle Exported",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            AddDesktopLog(LogLevel.Error, $"Support bundle failed: {ex.Message}");
            MessageBox.Show(ex.Message, "Support Bundle Failed", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void BackupConfig_Click(object sender, RoutedEventArgs e)
    {
        if (!TryGetSelectedVm(out var profile))
        {
            return;
        }

        try
        {
            var backup = await _manager.BackupConfigAsync(profile, "Manual MVP release-candidate backup");
            AddDesktopLog(LogLevel.Info, $"Config backup created: {backup.Path}");
            MessageBox.Show(
                $"Config backup created:\n{backup.Path}\n\nOnly VM configuration metadata was backed up.",
                "Config Backup Created",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            AddDesktopLog(LogLevel.Error, $"Config backup failed: {ex.Message}");
            MessageBox.Show(ex.Message, "Config Backup Failed", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void RestoreConfigBackup_Click(object sender, RoutedEventArgs e)
    {
        var backupDirectory = _selectedVm is null
            ? _manager.Paths.BackupDirectory
            : System.IO.Path.Combine(_manager.Paths.BackupDirectory, _selectedVm.Id.ToString("N"));
        if (!System.IO.Directory.Exists(backupDirectory))
        {
            backupDirectory = _manager.Paths.BackupDirectory;
        }

        var dialog = new OpenFileDialog
        {
            Title = "Restore VM config backup",
            InitialDirectory = backupDirectory,
            Filter = "Aegis VM config backup (*.profile.json)|*.profile.json|JSON files (*.json)|*.json|All files (*.*)|*.*"
        };

        if (dialog.ShowDialog(this) != true)
        {
            return;
        }

        var confirm = MessageBox.Show(
            "Restore this VM configuration backup?\n\nThe restore will not modify disk images or ISO files. The VM must be stopped.",
            "Restore Config Backup",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);
        if (confirm != MessageBoxResult.Yes)
        {
            return;
        }

        try
        {
            var result = await _manager.RestoreConfigBackupAsync(dialog.FileName);
            if (!result.Succeeded || result.Value is null)
            {
                AddDesktopLog(LogLevel.Error, result.Message);
                MessageBox.Show(result.Message, "Restore Failed", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            await ReloadProfilesAsync();
            SelectVm(VmProfiles.FirstOrDefault(profile => profile.Id == result.Value.Id));
            AddDesktopLog(LogLevel.Warning, result.Message);
            MessageBox.Show(result.Message, "Config Restored", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            AddDesktopLog(LogLevel.Error, $"Config restore failed: {ex.Message}");
            MessageBox.Show(ex.Message, "Restore Failed", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void VmGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        SelectVm(VmGrid.SelectedItem as VmProfile);
    }

    private void SnapshotsGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        _selectedSnapshot = SnapshotsGrid.SelectedItem as VmSnapshotDefinition;
        UpdateSnapshotEditor(_selectedSnapshot);
    }

    private void DisksGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        _selectedDisk = DisksGrid.SelectedItem as VirtualDiskDefinition;
        UpdateDiskEditor(_selectedDisk);
    }

    private void TemplatesGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        _selectedTemplate = TemplatesGrid.SelectedItem as VmTemplateDefinition;
        UpdateTemplatePanel(_selectedTemplate);
    }

    private void TemplateBrowseIso_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Select installer ISO",
            Filter = "ISO images (*.iso)|*.iso|All files (*.*)|*.*"
        };

        if (dialog.ShowDialog(this) == true)
        {
            TemplateIsoBox.Text = dialog.FileName;
        }
    }

    private async void CreateFromTemplate_Click(object sender, RoutedEventArgs e)
    {
        if (!TryGetSelectedTemplate(out var template))
        {
            return;
        }

        try
        {
            var backendId = string.Equals(_settings.PreferredBackend, "qemu", StringComparison.OrdinalIgnoreCase) ? "qemu" : "mock";
            var result = await _manager.CreateProfileFromTemplateAsync(template, TemplateVmNameBox.Text, TemplateIsoBox.Text, backendId);
            if (!result.Succeeded || result.Value is null)
            {
                TemplateStatusText.Text = result.Message;
                AddDesktopLog(LogLevel.Error, result.Message);
                return;
            }

            VmProfiles.Add(result.Value);
            SelectVm(result.Value);
            TemplateStatusText.Text = result.Message;
            AddDesktopLog(LogLevel.Info, result.Message);
        }
        catch (Exception ex)
        {
            TemplateStatusText.Text = ex.Message;
            AddDesktopLog(LogLevel.Error, $"Template VM creation failed: {ex.Message}");
        }
    }

    private async void SaveVmAsTemplate_Click(object sender, RoutedEventArgs e)
    {
        if (!TryGetSelectedVm(out var profile))
        {
            return;
        }

        try
        {
            var result = await _manager.SaveVmAsTemplateAsync(profile, TemplateNameBox.Text, $"Created from VM '{profile.Name}'.");
            if (result.Succeeded && result.Value is not null)
            {
                ReloadTemplates(result.Value.Id);
            }

            TemplateStatusText.Text = result.Message;
            AddDesktopLog(result.Succeeded ? LogLevel.Info : LogLevel.Error, result.Message);
        }
        catch (Exception ex)
        {
            TemplateStatusText.Text = ex.Message;
            AddDesktopLog(LogLevel.Error, $"Template save failed: {ex.Message}");
        }
    }

    private async void ExportTemplate_Click(object sender, RoutedEventArgs e)
    {
        if (!TryGetSelectedTemplate(out var template))
        {
            return;
        }

        var dialog = new SaveFileDialog
        {
            Title = "Export VM template",
            Filter = "Aegis VM template (*.template.json)|*.template.json|JSON files (*.json)|*.json|All files (*.*)|*.*",
            FileName = $"{SanitizeFileName(template.Name)}.template.json"
        };

        if (dialog.ShowDialog(this) != true)
        {
            return;
        }

        var result = await _manager.ExportTemplateAsync(template, dialog.FileName);
        TemplateStatusText.Text = result.Message;
        AddDesktopLog(result.Succeeded ? LogLevel.Info : LogLevel.Error, result.Message);
    }

    private async void ImportTemplate_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Import VM template",
            Filter = "Aegis VM template (*.template.json)|*.template.json|JSON files (*.json)|*.json|All files (*.*)|*.*"
        };

        if (dialog.ShowDialog(this) != true)
        {
            return;
        }

        var result = await _manager.ImportTemplateAsync(dialog.FileName);
        if (result.Succeeded && result.Value is not null)
        {
            ReloadTemplates(result.Value.Id);
        }

        TemplateStatusText.Text = result.Message;
        AddDesktopLog(result.Succeeded ? LogLevel.Info : LogLevel.Error, result.Message);
    }

    private async void CloneVm_Click(object sender, RoutedEventArgs e)
    {
        if (!TryGetSelectedVm(out var profile))
        {
            return;
        }

        var confirm = MessageBox.Show(
            $"Clone '{profile.Name}'?\n\nThe source VM must be stopped. If disk cloning is enabled, qemu-img will copy disk contents into the new VM folder.",
            "Clone VM",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);
        if (confirm != MessageBoxResult.Yes)
        {
            return;
        }

        try
        {
            var result = await _manager.CloneVmAsync(profile, CloneNameBox.Text, CloneDisksBox.IsChecked == true);
            if (!result.Succeeded || result.Value is null)
            {
                TemplateStatusText.Text = result.Message;
                AddDesktopLog(LogLevel.Error, result.Message);
                return;
            }

            VmProfiles.Add(result.Value);
            SelectVm(result.Value);
            TemplateStatusText.Text = result.Message;
            AddDesktopLog(LogLevel.Warning, result.Message);
        }
        catch (Exception ex)
        {
            TemplateStatusText.Text = ex.Message;
            AddDesktopLog(LogLevel.Error, $"VM clone failed: {ex.Message}");
        }
    }

    private void PerformanceProfileBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (PerformanceProfileBox.SelectedItem is PerformanceProfileDefinition definition)
        {
            PerformanceProfileSummaryText.Text = FormatPerformanceProfile(definition);
        }
    }

    private async void ApplyPerformanceProfile_Click(object sender, RoutedEventArgs e)
    {
        if (!TryGetSelectedVm(out var profile))
        {
            return;
        }

        if (PerformanceProfileBox.SelectedItem is not PerformanceProfileDefinition definition)
        {
            AddDesktopLog(LogLevel.Warning, "Select a performance profile first.");
            return;
        }

        try
        {
            var result = await _manager.ApplyPerformanceProfileAsync(profile, definition.Preset);
            if (result.Value is not null)
            {
                PerformanceWarningsText.Text = FormatPerformanceReport(result.Value);
            }

            CollectionViewSource.GetDefaultView(VmProfiles)?.Refresh();
            UpdateSelectedVmPanel();
            AddDesktopLog(result.Succeeded ? LogLevel.Info : LogLevel.Error, result.Message);
        }
        catch (Exception ex)
        {
            PerformanceWarningsText.Text = ex.Message;
            AddDesktopLog(LogLevel.Error, $"Performance profile apply failed: {ex.Message}");
        }
    }

    private async void SavePerformanceSettings_Click(object sender, RoutedEventArgs e)
    {
        if (!TryGetSelectedVm(out var profile))
        {
            return;
        }

        if (!int.TryParse(CpuBox.Text, out var cpuCount))
        {
            AddDesktopLog(LogLevel.Error, "CPU count must be a whole number.");
            return;
        }

        if (!int.TryParse(MemoryBox.Text, out var memoryMb))
        {
            AddDesktopLog(LogLevel.Error, "Memory must be a whole number of MB.");
            return;
        }

        var diskCacheMode = DiskCacheModeBox.SelectedItem is DiskCacheMode selectedCache
            ? selectedCache
            : DiskCacheMode.Writeback;
        var accelerationMode = AccelerationModeBox.SelectedItem is AccelerationMode selectedAcceleration
            ? selectedAcceleration
            : AccelerationMode.Auto;

        try
        {
            var result = await _manager.SavePerformanceSettingsAsync(
                profile,
                cpuCount,
                memoryMb,
                diskCacheMode,
                accelerationMode,
                AllowTcgFallbackBox.IsChecked == true);
            if (result.Value is not null)
            {
                PerformanceWarningsText.Text = FormatPerformanceReport(result.Value);
            }
            else
            {
                PerformanceWarningsText.Text = result.Message;
            }

            CollectionViewSource.GetDefaultView(VmProfiles)?.Refresh();
            UpdateSelectedVmPanel();
            AddDesktopLog(result.Succeeded ? LogLevel.Info : LogLevel.Error, result.Message);
        }
        catch (Exception ex)
        {
            PerformanceWarningsText.Text = ex.Message;
            AddDesktopLog(LogLevel.Error, $"Custom performance save failed: {ex.Message}");
        }
    }

    private void CheckPerformance_Click(object sender, RoutedEventArgs e)
    {
        if (!TryGetSelectedVm(out var profile))
        {
            return;
        }

        try
        {
            var report = _manager.RunPerformanceDiagnostics(profile);
            PerformanceWarningsText.Text = FormatPerformanceReport(report);
            BackendWarningsBox.Text = FormatPerformanceReport(report);
            AddDesktopLog(
                report.OverallStatus == DiagnosticStatus.Fail ? LogLevel.Error : LogLevel.Info,
                $"Performance diagnostics completed: {report.OverallStatus}.");
        }
        catch (Exception ex)
        {
            PerformanceWarningsText.Text = ex.Message;
            AddDesktopLog(LogLevel.Error, $"Performance diagnostics failed: {ex.Message}");
        }
    }

    private void PortRulesGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        _selectedPortRule = PortRulesGrid.SelectedItem as PortForwardRule;
        UpdatePortRuleEditor(_selectedPortRule);
    }

    private async void SaveNetwork_Click(object sender, RoutedEventArgs e)
    {
        if (!TryGetSelectedVm(out var profile))
        {
            return;
        }

        var mode = NetworkBox.SelectedItem is NetworkMode selectedMode
            ? selectedMode
            : NetworkMode.Nat;
        var adapter = NetworkAdapterBox.SelectedItem is NetworkAdapterModel selectedAdapter
            ? selectedAdapter
            : NetworkAdapterModel.E1000;

        try
        {
            var result = await _manager.SaveNetworkSettingsAsync(
                profile,
                mode,
                GetSelectedNetworkProfileId(),
                adapter,
                DhcpEnabledBox.IsChecked == true,
                DnsEnabledBox.IsChecked == true);
            NetworkStatusText.Text = result.Message;
            AddDesktopLog(result.Succeeded ? LogLevel.Info : LogLevel.Error, result.Message);
            CollectionViewSource.GetDefaultView(VmProfiles)?.Refresh();
            UpdateSelectedVmPanel();
        }
        catch (Exception ex)
        {
            NetworkStatusText.Text = ex.Message;
            AddDesktopLog(LogLevel.Error, $"Network settings save failed: {ex.Message}");
        }
    }

    private async void TestNetwork_Click(object sender, RoutedEventArgs e)
    {
        if (!TryGetSelectedVm(out var profile))
        {
            return;
        }

        try
        {
            NetworkStatusText.Text = "Checking network configuration...";
            var report = await _manager.RunNetworkDiagnosticsAsync(profile);
            var summary = _manager.FormatNetworkAccessSummary(profile, report);
            var details = FormatNetworkDiagnostics(report);
            NetworkStatusText.Text = $"{summary}\n\n{details}";
            BackendWarningsBox.Text = details;
            AddDesktopLog(
                report.OverallStatus == DiagnosticStatus.Fail ? LogLevel.Error : LogLevel.Info,
                $"Network diagnostics completed: {report.OverallStatus}.");
        }
        catch (Exception ex)
        {
            NetworkStatusText.Text = ex.Message;
            AddDesktopLog(LogLevel.Error, $"Network diagnostics failed: {ex.Message}");
        }
    }

    private async void AddPortForward_Click(object sender, RoutedEventArgs e)
    {
        if (!TryGetSelectedVm(out var profile))
        {
            return;
        }

        if (!int.TryParse(HostPortBox.Text, out var hostPort) || !int.TryParse(GuestPortBox.Text, out var guestPort))
        {
            AddDesktopLog(LogLevel.Error, "Port forwarding requires whole-number host and guest ports.");
            return;
        }

        try
        {
            var protocol = ProtocolBox.SelectedItem?.ToString() ?? "tcp";
            var result = await _manager.AddPortForwardRuleAsync(profile, PortRuleNameBox.Text, protocol, hostPort, guestPort);
            if (result.Succeeded && result.Value is not null)
            {
                RefreshPortRules(result.Value.Id);
            }

            NetworkStatusText.Text = result.Message;
            AddDesktopLog(result.Succeeded ? LogLevel.Info : LogLevel.Error, result.Message);
        }
        catch (Exception ex)
        {
            NetworkStatusText.Text = ex.Message;
            AddDesktopLog(LogLevel.Error, $"Port forward add failed: {ex.Message}");
        }
    }

    private async void RemovePortForward_Click(object sender, RoutedEventArgs e)
    {
        if (!TryGetSelectedVm(out var profile))
        {
            return;
        }

        if (_selectedPortRule is null)
        {
            AddDesktopLog(LogLevel.Warning, "Select a port forwarding rule first.");
            return;
        }

        var confirm = MessageBox.Show(
            $"Remove port forwarding rule '{_selectedPortRule.Name}'?",
            "Remove Port Forward",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);
        if (confirm != MessageBoxResult.Yes)
        {
            return;
        }

        try
        {
            var result = await _manager.RemovePortForwardRuleAsync(profile, _selectedPortRule);
            RefreshPortRules();
            NetworkStatusText.Text = result.Message;
            AddDesktopLog(result.Succeeded ? LogLevel.Warning : LogLevel.Error, result.Message);
        }
        catch (Exception ex)
        {
            NetworkStatusText.Text = ex.Message;
            AddDesktopLog(LogLevel.Error, $"Port forward removal failed: {ex.Message}");
        }
    }

    private async Task ReloadProfilesAsync()
    {
        var selectedId = _selectedVm?.Id;
        VmProfiles.Clear();

        foreach (var profile in await _manager.LoadProfilesAsync())
        {
            VmProfiles.Add(profile);
        }

        SelectVm(VmProfiles.FirstOrDefault(profile => profile.Id == selectedId) ?? VmProfiles.FirstOrDefault());
        VmGrid.SelectedItem = _selectedVm;
        RefreshViews();
    }

    private async Task ReloadNetworkProfilesAsync()
    {
        var selectedProfileId = _selectedVm?.Network.NetworkProfileId;
        NetworkProfiles.Clear();

        foreach (var network in await _manager.LoadNetworkProfilesAsync())
        {
            NetworkProfiles.Add(network);
        }

        if (_selectedVm is not null)
        {
            SelectNetworkProfileForVm(_selectedVm, selectedProfileId);
        }
        else
        {
            NetworkProfileBox.SelectedItem = NetworkProfiles.FirstOrDefault(network => network.Kind == VirtualNetworkKind.Nat)
                ?? NetworkProfiles.FirstOrDefault();
        }
    }

    private void ReloadTemplates(string? selectedTemplateId = null)
    {
        var templateId = selectedTemplateId ?? _selectedTemplate?.Id;
        Templates.Clear();
        foreach (var template in _manager.LoadTemplates())
        {
            Templates.Add(template);
        }

        _selectedTemplate = !string.IsNullOrWhiteSpace(templateId)
            ? Templates.FirstOrDefault(template => string.Equals(template.Id, templateId, StringComparison.OrdinalIgnoreCase))
            : null;
        _selectedTemplate ??= Templates.FirstOrDefault(template => template.Id == "windows-11") ?? Templates.FirstOrDefault();

        if (TemplatesGrid.SelectedItem != _selectedTemplate)
        {
            TemplatesGrid.SelectedItem = _selectedTemplate;
        }

        UpdateTemplatePanel(_selectedTemplate);
        CollectionViewSource.GetDefaultView(Templates)?.Refresh();
    }

    private async Task RunVmActionAsync(VmProfile profile, Func<Task<BackendResult>> action, string actionName)
    {
        try
        {
            var result = await action();
            AddDesktopLog(result.Succeeded ? LogLevel.Info : LogLevel.Error, $"{actionName}: {result.Message}");
            CollectionViewSource.GetDefaultView(VmProfiles)?.Refresh();
            UpdateSelectedVmPanel();
            UpdateDashboardCounts();
            await RefreshConsoleStatusForSelectedAsync();
        }
        catch (Exception ex)
        {
            AddDesktopLog(LogLevel.Error, $"{actionName} failed: {ex.Message}");
        }
    }

    private async Task RunDiagnosticsForSelectedAsync()
    {
        if (_selectedVm is null)
        {
            return;
        }

        try
        {
            var report = await _manager.RunDiagnosticsAsync(_selectedVm);
            BackendWarningsBox.Text = FormatDiagnostics(report);
        }
        catch (Exception ex)
        {
            BackendWarningsBox.Text = ex.Message;
        }
    }

    private bool TryGetSelectedVm(out VmProfile profile)
    {
        profile = _selectedVm!;
        if (profile is not null)
        {
            return true;
        }

        AddDesktopLog(LogLevel.Warning, "Select a VM profile first.");
        return false;
    }

    private bool TryGetSelectedSnapshot(out VmSnapshotDefinition snapshot)
    {
        snapshot = _selectedSnapshot!;
        if (snapshot is not null)
        {
            return true;
        }

        AddDesktopLog(LogLevel.Warning, "Select a snapshot first.");
        return false;
    }

    private bool TryGetSelectedDisk(out VirtualDiskDefinition disk)
    {
        disk = _selectedDisk!;
        if (disk is not null)
        {
            return true;
        }

        AddDesktopLog(LogLevel.Warning, "Select a virtual disk first.");
        return false;
    }

    private bool TryGetSelectedTemplate(out VmTemplateDefinition template)
    {
        template = _selectedTemplate!;
        if (template is not null)
        {
            return true;
        }

        AddDesktopLog(LogLevel.Warning, "Select a VM template first.");
        return false;
    }

    private void SelectVm(VmProfile? profile)
    {
        _selectedVm = profile;
        if (VmGrid.SelectedItem != profile)
        {
            VmGrid.SelectedItem = profile;
        }

        UpdateSelectedVmPanel();
        RefreshSnapshotTimeline();
        RefreshDiskCatalog();
        RefreshPortRules();
        RefreshPerformanceProfiles();
        UpdateCloneDefaults();
        _ = RefreshConsoleStatusForSelectedAsync();
    }

    private void UpdateSelectedVmPanel()
    {
        if (_selectedVm is null)
        {
            SelectedNameText.Text = "None";
            SelectedStateText.Text = "-";
            SelectedResourcesText.Text = "-";
            LiveMetricsText.Text = "-";
            SelectedUptimeText.Text = "-";
            SelectedBootCrashText.Text = "-";
            SelectedIsoText.Text = "-";
            SelectedDiskText.Text = "-";
            IsoEditBox.Text = string.Empty;
            BackendSelectionBox.SelectedValue = "mock";
            SelectedProgressText.Text = "-";
            SelectedErrorText.Text = "-";
            SelectedProfilePathText.Text = "-";
            SelectedLogPathText.Text = "-";
            AutoStartBox.IsChecked = false;
            StartupDelayBox.Text = "0";
            ShutdownTimeoutBox.Text = "20";
            SnapshotCadenceBox.SelectedItem = AutomationCadence.Disabled;
            SnapshotRetentionBox.Text = "5";
            CommandTimeoutBox.Text = "30";
            AutoCleanSnapshotsBox.IsChecked = true;
            PreStartCommandBox.Text = string.Empty;
            PostStopCommandBox.Text = string.Empty;
            AutomationSummaryBox.Text = "Select a VM to view automation settings.";
            SnapshotCountText.Text = "0";
            SnapshotNameBox.Text = string.Empty;
            SnapshotNotesBox.Text = string.Empty;
            SnapshotTagsBox.Text = string.Empty;
            SnapshotSafetyText.Text = _manager.GetSnapshotSafetySummary(null);
            DiskNameBox.Text = string.Empty;
            DiskSizeBox.Text = "64";
            DiskFormatBox.SelectedItem = DiskFormat.Qcow2;
            DiskStatusText.Text = _manager.GetDiskSafetySummary(null);
            PerformanceProfiles.Clear();
            PerformanceProfileBox.SelectedItem = null;
            DiskCacheModeBox.SelectedItem = DiskCacheMode.Writeback;
            AccelerationModeBox.SelectedItem = AccelerationMode.Auto;
            AllowTcgFallbackBox.IsChecked = true;
            PerformanceProfileSummaryText.Text = "Select a VM to inspect performance settings.";
            PerformanceWarningsText.Text = "Performance diagnostics have not run yet.";
            ConsoleModeBox.SelectedItem = ConsoleDisplayMode.ExternalWindow;
            ConsoleStatusText.Text = "No VM selected";
            ConsoleDetailText.Text = "-";
            BackendProcessText.Text = "-";
            DiagnosticsHistoryBox.Text = "No diagnostics history yet.";
            FallbackConsoleBox.Text = "Select a VM to inspect console fallback output.";
            NetworkBox.SelectedItem = NetworkMode.Nat;
            NetworkProfileBox.SelectedItem = NetworkProfiles.FirstOrDefault(network => network.Kind == VirtualNetworkKind.Nat);
            NetworkAdapterBox.SelectedItem = NetworkAdapterModel.E1000;
            DhcpEnabledBox.IsChecked = true;
            DnsEnabledBox.IsChecked = true;
            NetworkStatusText.Text = "Select a VM to configure networking.";
            RefreshPortRules();
            return;
        }

        SelectedNameText.Text = _selectedVm.Name;
        SelectedStateText.Text = _selectedVm.State.ToString();
        SelectedResourcesText.Text = _selectedVm.CpuMemorySummary;
        LiveMetricsText.Text = FormatLiveMetrics(_manager.GetLastMetrics(_selectedVm.Id));
        SelectedUptimeText.Text = FormatUptime(_selectedVm);
        SelectedBootCrashText.Text = FormatBootCrashHistory(_selectedVm);
        SelectedIsoText.Text = _selectedVm.IsoDisplay;
        SelectedDiskText.Text = _selectedVm.PrimaryDiskSummary;
        IsoEditBox.Text = _selectedVm.IsoPath ?? string.Empty;
        BackendSelectionBox.SelectedValue = _manager.GetBackendSelection(_selectedVm);
        SelectedProgressText.Text = _selectedVm.BootProgress;
        SelectedErrorText.Text = string.IsNullOrWhiteSpace(_selectedVm.LastError) ? "-" : _selectedVm.LastError;
        SelectedProfilePathText.Text = System.IO.Path.Combine(_manager.Paths.ProfileDirectory, $"{_selectedVm.Id:N}.aegisvm.json");
        SelectedLogPathText.Text = _manager.Paths.GetVmLogDirectory(_selectedVm.Id);
        UpdateAutomationControls(_selectedVm);

        NameBox.Text = _selectedVm.Name;
        GuestOsBox.Text = _selectedVm.GuestOs;
        CpuBox.Text = _selectedVm.Hardware.CpuCount.ToString();
        MemoryBox.Text = _selectedVm.Hardware.MemoryMb.ToString();
        DiskCacheModeBox.SelectedItem = _selectedVm.Tuning.DiskCacheMode;
        AccelerationModeBox.SelectedItem = _selectedVm.Backend.Acceleration is AccelerationMode.Whpx or AccelerationMode.Tcg
            ? _selectedVm.Backend.Acceleration
            : AccelerationMode.Auto;
        AllowTcgFallbackBox.IsChecked = _selectedVm.Backend.AllowTcgFallback;
        NetworkBox.SelectedItem = _selectedVm.NetworkMode;
        NetworkAdapterBox.SelectedItem = _selectedVm.Network.AdapterModel;
        DhcpEnabledBox.IsChecked = _selectedVm.Network.DhcpEnabled;
        DnsEnabledBox.IsChecked = _selectedVm.Network.DnsEnabled;
        SelectNetworkProfileForVm(_selectedVm, _selectedVm.Network.NetworkProfileId);
        NetworkStatusText.Text = BuildNetworkStatusLine(_selectedVm);
        SnapshotSafetyText.Text = _manager.GetSnapshotSafetySummary(_selectedVm, _selectedSnapshot);
        DiskStatusText.Text = _manager.GetDiskSafetySummary(_selectedVm, _selectedDisk);
        ConsoleModeBox.SelectedItem = _selectedVm.ConsoleMode;
        BackendProcessText.Text = FormatBackendProcess(_manager.GetRuntimeInfo(_selectedVm));
        DiagnosticsHistoryBox.Text = FormatDiagnosticsHistory(_manager.LoadDiagnosticsHistory(_selectedVm.Id, 8));
    }

    private async Task RunDiskActionAsync(VmProfile profile, VirtualDiskDefinition disk, Func<Task<BackendResult>> action, string actionName)
    {
        try
        {
            var result = await action();
            RefreshDiskCatalog(result.Succeeded ? disk.Id : null);
            CollectionViewSource.GetDefaultView(VmProfiles)?.Refresh();
            UpdateSelectedVmPanel();
            AddDesktopLog(result.Succeeded ? LogLevel.Info : LogLevel.Error, $"{actionName}: {result.Message}");
        }
        catch (Exception ex)
        {
            AddDesktopLog(LogLevel.Error, $"{actionName} failed: {ex.Message}");
        }
    }

    private void RefreshSnapshotTimeline(Guid? selectedSnapshotId = null)
    {
        var snapshotId = selectedSnapshotId ?? _selectedSnapshot?.Id;
        Snapshots.Clear();

        if (_selectedVm is not null)
        {
            foreach (var snapshot in _manager.ListSnapshots(_selectedVm))
            {
                Snapshots.Add(snapshot);
            }
        }

        _selectedSnapshot = snapshotId.HasValue
            ? Snapshots.FirstOrDefault(snapshot => snapshot.Id == snapshotId.Value)
            : null;
        _selectedSnapshot ??= Snapshots.FirstOrDefault();

        if (SnapshotsGrid.SelectedItem != _selectedSnapshot)
        {
            SnapshotsGrid.SelectedItem = _selectedSnapshot;
        }

        UpdateSnapshotEditor(_selectedSnapshot);
        CollectionViewSource.GetDefaultView(Snapshots)?.Refresh();
        SnapshotCountText.Text = Snapshots.Count.ToString();
    }

    private void UpdateSnapshotEditor(VmSnapshotDefinition? snapshot)
    {
        if (snapshot is null)
        {
            SnapshotNameBox.Text = string.Empty;
            SnapshotNotesBox.Text = string.Empty;
            SnapshotTagsBox.Text = string.Empty;
            SnapshotSafetyText.Text = _manager.GetSnapshotSafetySummary(_selectedVm);
            return;
        }

        SnapshotNameBox.Text = snapshot.Name;
        SnapshotNotesBox.Text = snapshot.Notes;
        SnapshotTagsBox.Text = string.Join(", ", snapshot.Tags);
        SnapshotSafetyText.Text = _manager.GetSnapshotSafetySummary(_selectedVm, snapshot);
    }

    private async Task RefreshConsoleStatusForSelectedAsync()
    {
        if (_selectedVm is null)
        {
            ConsoleStatusText.Text = "No VM selected";
            ConsoleDetailText.Text = "-";
            FallbackConsoleBox.Text = "Select a VM to inspect console fallback output.";
            return;
        }

        try
        {
            var status = await _manager.GetConsoleStatusAsync(_selectedVm);
            ConsoleStatusText.Text = status.HasDisplayError ? $"Error: {status.Status}" : status.Status;
            ConsoleDetailText.Text = FormatConsoleDetail(status);
            FallbackConsoleBox.Text = FormatFallbackConsole(status);
        }
        catch (Exception ex)
        {
            ConsoleStatusText.Text = "Console status failed";
            ConsoleDetailText.Text = ex.Message;
            FallbackConsoleBox.Text = ex.ToString();
        }
    }

    private static string FormatConsoleDetail(MvpConsoleStatus status)
    {
        var text = new StringBuilder();
        text.AppendLine(status.Detail);
        text.AppendLine($"Mode: {status.Mode}");
        text.AppendLine($"Process: {(status.ProcessId?.ToString() ?? "none")} | Monitor: {(status.MonitorPort?.ToString() ?? "none")}");
        if (!string.IsNullOrWhiteSpace(status.DisplayError))
        {
            text.AppendLine($"Display error: {status.DisplayError}");
        }

        return text.ToString().Trim();
    }

    private static string FormatFallbackConsole(MvpConsoleStatus status)
    {
        var text = new StringBuilder();
        text.AppendLine($"Runtime: {status.RuntimeDirectory}");
        if (!string.IsNullOrWhiteSpace(status.QemuLogPath))
        {
            text.AppendLine($"QEMU log: {status.QemuLogPath}");
        }

        if (!string.IsNullOrWhiteSpace(status.SerialLogPath))
        {
            text.AppendLine($"Serial log: {status.SerialLogPath}");
        }

        text.AppendLine();
        text.AppendLine("Serial output:");
        text.AppendLine(string.IsNullOrWhiteSpace(status.SerialLogTail) ? "(no serial output captured)" : status.SerialLogTail);
        text.AppendLine();
        text.AppendLine("QEMU/backend log:");
        text.AppendLine(string.IsNullOrWhiteSpace(status.QemuLogTail) ? "(no QEMU log output captured)" : status.QemuLogTail);
        return text.ToString();
    }

    private void RefreshDiskCatalog(Guid? selectedDiskId = null)
    {
        var diskId = selectedDiskId ?? _selectedDisk?.Id;
        Disks.Clear();

        if (_selectedVm is not null)
        {
            foreach (var disk in _manager.ListDisks(_selectedVm))
            {
                Disks.Add(disk);
            }
        }

        _selectedDisk = diskId.HasValue
            ? Disks.FirstOrDefault(disk => disk.Id == diskId.Value)
            : null;
        _selectedDisk ??= Disks.FirstOrDefault();

        if (DisksGrid.SelectedItem != _selectedDisk)
        {
            DisksGrid.SelectedItem = _selectedDisk;
        }

        UpdateDiskEditor(_selectedDisk);
        CollectionViewSource.GetDefaultView(Disks)?.Refresh();
    }

    private void RefreshPortRules(Guid? selectedRuleId = null)
    {
        var ruleId = selectedRuleId ?? _selectedPortRule?.Id;
        PortRules.Clear();

        if (_selectedVm is not null)
        {
            foreach (var rule in _selectedVm.Network.PortForwards)
            {
                PortRules.Add(rule);
            }
        }

        _selectedPortRule = ruleId.HasValue
            ? PortRules.FirstOrDefault(rule => rule.Id == ruleId.Value)
            : null;

        if (_selectedPortRule is null && PortRules.Count > 0)
        {
            _selectedPortRule = PortRules[0];
        }

        if (PortRulesGrid.SelectedItem != _selectedPortRule)
        {
            PortRulesGrid.SelectedItem = _selectedPortRule;
        }

        UpdatePortRuleEditor(_selectedPortRule);
        CollectionViewSource.GetDefaultView(PortRules)?.Refresh();
    }

    private void RefreshPerformanceProfiles()
    {
        PerformanceProfiles.Clear();
        foreach (var profile in _manager.GetPerformanceProfiles(_selectedVm))
        {
            PerformanceProfiles.Add(profile);
        }

        if (_selectedVm is null)
        {
            PerformanceProfileBox.SelectedItem = null;
            return;
        }

        var selected = PerformanceProfiles.FirstOrDefault(profile => profile.Preset == _selectedVm.Preset)
            ?? PerformanceProfiles.FirstOrDefault(profile => profile.Preset == PerformancePreset.Balanced)
            ?? PerformanceProfiles.FirstOrDefault();
        PerformanceProfileBox.SelectedItem = selected;
        if (selected is not null)
        {
            PerformanceProfileSummaryText.Text = FormatPerformanceProfile(selected);
        }

        DiskCacheModeBox.SelectedItem = _selectedVm.Tuning.DiskCacheMode;
        AccelerationModeBox.SelectedItem = _selectedVm.Backend.Acceleration is AccelerationMode.Whpx or AccelerationMode.Tcg
            ? _selectedVm.Backend.Acceleration
            : AccelerationMode.Auto;
        AllowTcgFallbackBox.IsChecked = _selectedVm.Backend.AllowTcgFallback;
    }

    private void UpdateTemplatePanel(VmTemplateDefinition? template)
    {
        if (template is null)
        {
            TemplateRecommendationText.Text = "Select a template to view recommendations.";
            TemplateVmNameBox.Text = "Template VM";
            return;
        }

        TemplateRecommendationText.Text = FormatTemplateRecommendation(template);
        if (string.IsNullOrWhiteSpace(TemplateVmNameBox.Text) || TemplateVmNameBox.Text == "Template VM")
        {
            TemplateVmNameBox.Text = $"{template.Name} VM";
        }
    }

    private void UpdateCloneDefaults()
    {
        if (_selectedVm is null)
        {
            CloneNameBox.Text = "VM Clone";
            TemplateNameBox.Text = "Custom Template";
            return;
        }

        CloneNameBox.Text = $"{_selectedVm.Name} Clone";
        TemplateNameBox.Text = $"{_selectedVm.Name} Template";
    }

    private void UpdatePortRuleEditor(PortForwardRule? rule)
    {
        if (rule is null)
        {
            PortRuleNameBox.Text = "SSH";
            ProtocolBox.SelectedItem = "tcp";
            HostPortBox.Text = "2222";
            GuestPortBox.Text = "22";
            return;
        }

        PortRuleNameBox.Text = rule.Name;
        ProtocolBox.SelectedItem = string.Equals(rule.Protocol, "udp", StringComparison.OrdinalIgnoreCase) ? "udp" : "tcp";
        HostPortBox.Text = rule.HostPort.ToString();
        GuestPortBox.Text = rule.GuestPort.ToString();
    }

    private void SelectNetworkProfileForVm(VmProfile profile, string? preferredProfileId)
    {
        var selected = NetworkProfiles.FirstOrDefault(network =>
                string.Equals(network.Id.ToString("N"), preferredProfileId, StringComparison.OrdinalIgnoreCase))
            ?? NetworkProfiles.FirstOrDefault(network => network.Kind == MapNetworkMode(profile.NetworkMode))
            ?? NetworkProfiles.FirstOrDefault(network => network.Kind == VirtualNetworkKind.Nat)
            ?? NetworkProfiles.FirstOrDefault();
        NetworkProfileBox.SelectedItem = selected;
    }

    private string GetSelectedNetworkProfileId()
    {
        if (NetworkProfileBox.SelectedItem is VirtualNetworkDefinition network)
        {
            return network.Id.ToString("N");
        }

        return NetworkProfileBox.SelectedValue is Guid selectedId
            ? selectedId.ToString("N")
            : string.Empty;
    }

    private static VirtualNetworkKind MapNetworkMode(NetworkMode mode)
    {
        return mode switch
        {
            NetworkMode.HostOnly => VirtualNetworkKind.HostOnly,
            NetworkMode.Bridged => VirtualNetworkKind.Bridged,
            NetworkMode.Internal => VirtualNetworkKind.IsolatedLab,
            _ => VirtualNetworkKind.Nat
        };
    }

    private static string BuildNetworkStatusLine(VmProfile profile)
    {
        return profile.NetworkMode switch
        {
            NetworkMode.Nat => $"NAT enabled. DHCP={(profile.Network.DhcpEnabled ? "on" : "off")}, DNS={(profile.Network.DnsEnabled ? "on" : "off")}, port forwards={profile.Network.PortForwards.Count}.",
            NetworkMode.Disabled => "Networking disabled. QEMU will launch without a virtual NIC.",
            NetworkMode.HostOnly => "Host-only is modeled for diagnostics but gated until Windows adapter provisioning exists.",
            NetworkMode.Bridged => "Bridged is modeled for diagnostics but gated until safe bridge/TAP setup exists.",
            NetworkMode.Internal => "Isolated lab mode is modeled but not launchable through the QEMU backend yet.",
            _ => "Network mode is not supported by the current QEMU backend."
        };
    }

    private void UpdateDiskEditor(VirtualDiskDefinition? disk)
    {
        if (disk is null)
        {
            DiskNameBox.Text = "Data Disk";
            DiskSizeBox.Text = "64";
            DiskFormatBox.SelectedItem = DiskFormat.Qcow2;
            DiskStatusText.Text = _manager.GetDiskSafetySummary(_selectedVm);
            return;
        }

        DiskNameBox.Text = disk.DisplayName;
        DiskSizeBox.Text = disk.CapacityGb.ToString();
        DiskFormatBox.SelectedItem = disk.Format is DiskFormat.Raw ? DiskFormat.Raw : DiskFormat.Qcow2;
        DiskStatusText.Text = _manager.GetDiskSafetySummary(_selectedVm, disk);
    }

    private void Manager_EventEmitted(object? sender, VmEvent evt)
    {
        Dispatcher.Invoke(() =>
        {
            Timeline.Insert(0, evt);
            while (Timeline.Count > 200)
            {
                Timeline.RemoveAt(Timeline.Count - 1);
            }

            CollectionViewSource.GetDefaultView(Timeline)?.Refresh();
            UpdateDashboardCounts();
        });
    }

    private void Manager_LogEmitted(object? sender, VmLogEntry entry)
    {
        Dispatcher.Invoke(() => InsertLog(entry));
    }

    private async void RuntimePollTimer_Tick(object? sender, EventArgs e)
    {
        if (_isPollingRuntime || VmProfiles.Count == 0)
        {
            return;
        }

        _isPollingRuntime = true;
        try
        {
            await _manager.RefreshRuntimeStatesAsync(VmProfiles);
            CollectionViewSource.GetDefaultView(VmProfiles)?.Refresh();
            UpdateSelectedVmPanel();
            UpdateDashboardCounts();
        }
        catch (Exception ex)
        {
            AddDesktopLog(LogLevel.Warning, $"Runtime state refresh failed: {ex.Message}");
        }
        finally
        {
            _isPollingRuntime = false;
        }
    }

    private async void AutomationTimer_Tick(object? sender, EventArgs e)
    {
        await RunAutomationTickAsync(allowAutoStart: false);
    }

    private async Task RunAutomationTickAsync(bool allowAutoStart)
    {
        if (_isRunningAutomation || VmProfiles.Count == 0)
        {
            return;
        }

        _isRunningAutomation = true;
        try
        {
            var results = await _manager.RunAutomationMaintenanceAsync(VmProfiles, allowAutoStart);
            if (results.Count > 0)
            {
                AutomationSummaryBox.Text = FormatAutomationResults(results);
            }

            CollectionViewSource.GetDefaultView(VmProfiles)?.Refresh();
            UpdateSelectedVmPanel();
            RefreshSnapshotTimeline();
            UpdateDashboardCounts();
        }
        catch (Exception ex)
        {
            AddDesktopLog(LogLevel.Warning, $"Automation maintenance failed: {ex.Message}");
        }
        finally
        {
            _isRunningAutomation = false;
        }
    }

    protected override void OnClosed(EventArgs e)
    {
        _runtimePollTimer.Stop();
        _automationTimer.Stop();
        base.OnClosed(e);
    }

    private void AddDesktopLog(LogLevel level, string message)
    {
        _manager.RecordDesktopLog(level, _selectedVm?.Id, message);
    }

    private void InsertLog(VmLogEntry entry)
    {
        Logs.Insert(0, entry);
        while (Logs.Count > 300)
        {
            Logs.RemoveAt(Logs.Count - 1);
        }
    }

    private void RefreshViews()
    {
        CollectionViewSource.GetDefaultView(VmProfiles)?.Refresh();
        CollectionViewSource.GetDefaultView(Logs)?.Refresh();
        CollectionViewSource.GetDefaultView(Timeline)?.Refresh();
        CollectionViewSource.GetDefaultView(Snapshots)?.Refresh();
        CollectionViewSource.GetDefaultView(Disks)?.Refresh();
        CollectionViewSource.GetDefaultView(PortRules)?.Refresh();
        CollectionViewSource.GetDefaultView(Templates)?.Refresh();
        UpdateSelectedVmPanel();
        RefreshSnapshotTimeline();
        RefreshDiskCatalog();
        RefreshPortRules();
        RefreshPerformanceProfiles();
        _ = RefreshConsoleStatusForSelectedAsync();
        UpdateDashboardCounts();
    }

    private bool FilterTimeline(object item)
    {
        if (_timelineFilter == "All" || item is not VmEvent evt)
        {
            return true;
        }

        return string.Equals(evt.Category, _timelineFilter, StringComparison.OrdinalIgnoreCase);
    }

    private void UpdateDashboardCounts()
    {
        VmCountText.Text = VmProfiles.Count.ToString();
        RunningCountText.Text = VmProfiles.Count(profile => profile.State == VmPowerState.Running).ToString();
        EventCountText.Text = Timeline.Count.ToString();
        EmptyStateText.Visibility = VmProfiles.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private void OnPropertyChanged(string propertyName)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    private static string SanitizeFileName(string value)
    {
        var invalid = System.IO.Path.GetInvalidFileNameChars();
        var safe = new string(value.Select(ch => invalid.Contains(ch) ? '-' : ch).ToArray()).Trim();
        return string.IsNullOrWhiteSpace(safe) ? "aegisvm-profile" : safe;
    }

    private static string FormatLiveMetrics(VmMetrics? metrics)
    {
        if (metrics is null)
        {
            return "No live sample yet.";
        }

        return $"CPU {metrics.CpuUsagePercent:0.0}% | RAM {metrics.MemoryUsedMb} MB ({metrics.MemoryUsagePercent:0.0}%) | Disk W {metrics.DiskWriteMbps:0.0} MB/s | Net {metrics.NetworkRxMbps + metrics.NetworkTxMbps:0.0} MB/s";
    }

    private string FormatUptime(VmProfile profile)
    {
        profile.Monitoring ??= new VmMonitoringState();
        var total = _manager.GetObservedUptime(profile);
        var current = profile.Monitoring.CurrentSessionStartedAt is null
            ? TimeSpan.Zero
            : DateTimeOffset.UtcNow - profile.Monitoring.CurrentSessionStartedAt.Value;
        return current > TimeSpan.Zero
            ? $"Total {FormatDuration(total)} | Current {FormatDuration(current)}"
            : $"Total {FormatDuration(total)}";
    }

    private static string FormatBootCrashHistory(VmProfile profile)
    {
        profile.Monitoring ??= new VmMonitoringState();
        var lastBoot = profile.Monitoring.LastBootDuration > TimeSpan.Zero
            ? FormatDuration(profile.Monitoring.LastBootDuration)
            : "not measured";
        var lastCrash = profile.Monitoring.LastCrashAt is null
            ? "none"
            : profile.Monitoring.LastCrashAt.Value.ToLocalTime().ToString("g");
        return $"Last boot {lastBoot} | Crashes {profile.Monitoring.CrashCount} | Last crash {lastCrash}";
    }

    private static string FormatBackendProcess(BackendRuntimeInfo? runtime)
    {
        if (runtime is null)
        {
            return "No active backend process tracked.";
        }

        return $"PID {(runtime.ProcessId?.ToString() ?? "none")} | {runtime.State} | {runtime.BootProgress}";
    }

    private static string FormatDiagnosticsHistory(IReadOnlyList<VmDiagnosticsHistoryEntry> history)
    {
        if (history.Count == 0)
        {
            return "No diagnostics history yet.";
        }

        var text = new StringBuilder();
        foreach (var entry in history.Take(8))
        {
            text.AppendLine($"{entry.Timestamp.ToLocalTime():HH:mm:ss} [{entry.Severity}] {entry.BackendId} {entry.ObservedState} errors={entry.ErrorCount} warnings={entry.WarningCount} pid={(entry.ProcessId?.ToString() ?? "none")}");
        }

        return text.ToString().Trim();
    }

    private void UpdateAutomationControls(VmProfile profile)
    {
        profile.Automation ??= new VmAutomationSettings();
        AutoStartBox.IsChecked = profile.Automation.AutoStart;
        StartupDelayBox.Text = profile.Automation.StartupDelaySeconds.ToString();
        ShutdownTimeoutBox.Text = profile.Automation.ShutdownTimeoutSeconds <= 0 ? "20" : profile.Automation.ShutdownTimeoutSeconds.ToString();
        SnapshotCadenceBox.SelectedItem = profile.Automation.ScheduledSnapshotCadence;
        SnapshotRetentionBox.Text = (profile.Automation.SnapshotRetentionCount <= 0 ? 5 : profile.Automation.SnapshotRetentionCount).ToString();
        CommandTimeoutBox.Text = (profile.Automation.CommandTimeoutSeconds <= 0 ? 30 : profile.Automation.CommandTimeoutSeconds).ToString();
        AutoCleanSnapshotsBox.IsChecked = profile.Automation.AutoCleanOldSnapshots;
        PreStartCommandBox.Text = profile.Automation.PreStartCommand;
        PostStopCommandBox.Text = profile.Automation.PostStopCommand;
        UpdateAutomationSummary(profile);
    }

    private void UpdateAutomationSummary(VmProfile profile)
    {
        AutomationSummaryBox.Text = string.Join(Environment.NewLine, _manager.DescribeAutomation(profile));
    }

    private static string FormatAutomationResults(IReadOnlyList<AutomationMaintenanceResult> results)
    {
        if (results.Count == 0)
        {
            return "Maintenance checked. No action was due.";
        }

        var text = new StringBuilder();
        foreach (var result in results.Take(12))
        {
            text.AppendLine($"[{result.Level}] {result.VmName}: {result.Action} - {result.Message}");
        }

        return text.ToString().Trim();
    }

    private bool TryParseInt(string raw, string label, out int value)
    {
        if (int.TryParse(raw, out value))
        {
            return true;
        }

        MessageBox.Show($"{label} must be a whole number.", "Invalid Automation Setting", MessageBoxButton.OK, MessageBoxImage.Warning);
        value = 0;
        return false;
    }

    private static string FormatDuration(TimeSpan value)
    {
        if (value.TotalDays >= 1)
        {
            return $"{(int)value.TotalDays}d {value.Hours}h {value.Minutes}m";
        }

        if (value.TotalHours >= 1)
        {
            return $"{(int)value.TotalHours}h {value.Minutes}m";
        }

        return value.TotalMinutes >= 1
            ? $"{(int)value.TotalMinutes}m {value.Seconds}s"
            : $"{Math.Max(0, value.Seconds)}s";
    }

    private void UpdateBackendStatus(BackendHealth health)
    {
        BackendStatusText.Text = $"{health.State}: {health.StatusMessage}";
        QemuPathText.Text = health.QemuPath ?? "Not found";
        QemuVersionText.Text = $"{(string.IsNullOrWhiteSpace(health.BackendVersion) ? "Version unknown" : health.BackendVersion)} | WHPX: {(health.WhpxAvailable ? "available" : "not enabled")} | Hyper-V: {(health.HyperVFeatureEnabled ? "enabled" : "not enabled")}";

        var details = new StringBuilder();
        if (health.Warnings.Count == 0)
        {
            details.AppendLine("No warnings.");
        }
        else
        {
            foreach (var warning in health.Warnings)
            {
                details.AppendLine($"- {warning}");
            }
        }

        details.AppendLine();
        details.AppendLine("Capabilities:");
        foreach (var capability in health.Capabilities)
        {
            details.AppendLine($"- {(capability.IsAvailable ? "OK" : "Missing")}: {capability.Name} - {capability.Detail}");
        }

        BackendWarningsBox.Text = details.ToString();
    }

    private static string FormatLaunchPlan(BackendLaunchPlan plan)
    {
        var text = new StringBuilder();
        text.AppendLine("Command:");
        text.AppendLine(plan.CommandPreview);
        text.AppendLine();
        text.AppendLine($"Backend:   {plan.BackendId}");
        text.AppendLine($"VM ID:     {plan.VmId}");
        text.AppendLine($"Runtime:   {plan.RuntimeDirectory}");
        text.AppendLine($"Config:    {plan.ConfigDirectory}");
        text.AppendLine($"Disk Root: {plan.DiskDirectory}");
        text.AppendLine($"Log:       {plan.LogPath}");
        text.AppendLine($"Firmware:  {(string.IsNullOrWhiteSpace(plan.FirmwarePath) ? "None detected" : plan.FirmwarePath)}");
        text.AppendLine($"Monitor:   127.0.0.1:{plan.MonitorPort}");
        text.AppendLine($"Valid:     {plan.IsValid}");
        text.AppendLine();
        text.AppendLine("Arguments:");
        foreach (var argument in plan.Arguments)
        {
            text.AppendLine($"  {argument}");
        }

        return text.ToString();
    }

    private static string FormatPlanWarnings(BackendLaunchPlan plan)
    {
        var text = new StringBuilder();
        if (plan.ValidationErrors.Count > 0)
        {
            text.AppendLine("Validation errors:");
            foreach (var error in plan.ValidationErrors)
            {
                text.AppendLine($"- {error}");
            }
            text.AppendLine();
        }

        if (plan.Warnings.Count > 0)
        {
            text.AppendLine("Warnings:");
            foreach (var warning in plan.Warnings)
            {
                text.AppendLine($"- {warning}");
            }
        }

        return text.Length == 0 ? "Launch plan generated with no warnings." : text.ToString();
    }

    private static string FormatDiagnostics(BackendDiagnosticsReport report)
    {
        var text = new StringBuilder();
        text.AppendLine($"Backend:   {report.BackendId}");
        text.AppendLine($"State:     {report.ObservedState}");
        text.AppendLine($"Severity:  {report.WorstSeverity}");
        text.AppendLine($"Runtime:   {report.RuntimeDirectory}");
        if (!string.IsNullOrWhiteSpace(report.LockFilePath))
        {
            text.AppendLine($"Lock:      {report.LockFilePath}");
        }

        text.AppendLine($"PID:       {(report.ProcessId?.ToString() ?? "none")}");
        text.AppendLine($"Running:   {report.HasRunningProcess}");
        text.AppendLine($"StaleLock: {report.HasStaleLock}");
        text.AppendLine($"Timeout:   {report.BootTimeoutDetected}");
        text.AppendLine();
        foreach (var item in report.Items)
        {
            text.AppendLine($"[{item.Severity}] {item.Code}");
            text.AppendLine(item.Message);
            if (item.RecoveryAction != BackendRecoveryActionKind.None)
            {
                text.AppendLine($"Action: {item.RecoveryAction}");
            }

            text.AppendLine();
        }

        return text.ToString();
    }

    private static string FormatNetworkDiagnostics(NetworkDiagnosticsReport report)
    {
        var text = new StringBuilder();
        text.AppendLine($"Network: {report.NetworkProfileName}");
        text.AppendLine($"Mode: {report.Mode} | Adapter: {report.AdapterModel}");
        text.AppendLine($"DHCP: {(report.DhcpEnabled ? "enabled" : "disabled")} | DNS: {(report.DnsEnabled ? "enabled" : "disabled")}");
        text.AppendLine($"Status: {report.OverallStatus}");
        text.AppendLine();

        foreach (var item in report.Items)
        {
            text.AppendLine($"[{item.Status}] {item.Code}");
            text.AppendLine(item.Message);
            if (!string.IsNullOrWhiteSpace(item.Recovery))
            {
                text.AppendLine($"Recovery: {item.Recovery}");
            }

            text.AppendLine();
        }

        return text.ToString().Trim();
    }

    private static string FormatPerformanceProfile(PerformanceProfileDefinition definition)
    {
        var text = new StringBuilder();
        text.AppendLine(definition.Summary);
        text.AppendLine($"Applies: {definition.RecommendedCpuCount} vCPU, {definition.RecommendedMemoryMb} MB RAM, {definition.DiskCacheMode} cache, {definition.AccelerationMode} acceleration.");
        if (definition.Changes.Count > 0)
        {
            text.AppendLine("Changes: " + string.Join("; ", definition.Changes));
        }

        return text.ToString().Trim();
    }

    private static string FormatPerformanceReport(PerformanceTuningReport report)
    {
        var text = new StringBuilder();
        text.AppendLine($"Status: {report.OverallStatus}");
        text.AppendLine($"VM: {report.CpuCount} vCPU, {report.MemoryMb} MB RAM, cache={report.DiskCacheMode}, accel={report.AccelerationMode}, fallback={(report.AllowTcgFallback ? "on" : "off")}");
        text.AppendLine($"Host: {report.Host.LogicalProcessorCount} logical CPUs, {report.Host.AvailableMemoryMb} MB available / {report.Host.TotalMemoryMb} MB total");
        text.AppendLine();

        foreach (var item in report.Items)
        {
            text.AppendLine($"[{item.Status}] {item.Code}");
            text.AppendLine(item.Message);
            if (!string.IsNullOrWhiteSpace(item.Recovery))
            {
                text.AppendLine($"Recovery: {item.Recovery}");
            }

            text.AppendLine();
        }

        return text.ToString().Trim();
    }

    private static string FormatTemplateRecommendation(VmTemplateDefinition template)
    {
        var text = new StringBuilder();
        text.AppendLine($"{template.Name}: {template.OsType}, {template.Preset}");
        text.AppendLine($"{template.CpuCount} vCPU, {template.MemoryMb} MB RAM, {template.DiskGb} GB disk, {template.FirmwareMode}");
        text.AppendLine($"Storage: {template.StorageController}; Network adapter: {template.NetworkAdapter}; Display: {template.GpuMode}");
        if (!string.IsNullOrWhiteSpace(template.Notes))
        {
            text.AppendLine(template.Notes);
        }

        return text.ToString().Trim();
    }

    private sealed record BackendChoice(string Id, string Name);
}
