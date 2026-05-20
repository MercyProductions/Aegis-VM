using System.Text;
using System.Windows;
using System.Windows.Controls;
using AegisVM.Core;
using AegisVM.Host;
using Microsoft.Win32;

namespace AegisVM.Desktop;

public partial class CreateVmWizardWindow : Window
{
    private static readonly BackendChoice[] BackendChoices =
    [
        new("mock", "Mock - manager test only"),
        new("qemu", "QEMU - boot real VM")
    ];

    private readonly MvpAppSettings _settings;
    private readonly IReadOnlyList<VmCreationTemplate> _templates;

    public CreateVmWizardWindow(MvpAppSettings settings)
    {
        InitializeComponent();
        _settings = settings;
        _templates = MvpVmManager.GetCreationTemplates();

        TemplateBox.ItemsSource = _templates;
        OsTypeBox.ItemsSource = new[] { OsType.Windows11, OsType.Windows10, OsType.Ubuntu, OsType.Debian, OsType.Fedora, OsType.OtherLinux, OsType.Other };
        NetworkBox.ItemsSource = new[] { NetworkMode.Nat, NetworkMode.Disabled };
        FirmwareBox.ItemsSource = new[] { FirmwareMode.Uefi, FirmwareMode.Bios };
        BackendBox.ItemsSource = BackendChoices;

        TemplateBox.SelectedItem = _templates.First(template => template.Id == "windows-11");
        BackendBox.SelectedValue = string.Equals(_settings.PreferredBackend, "qemu", StringComparison.OrdinalIgnoreCase) ? "qemu" : "mock";
        ApplyTemplate(GetSelectedTemplate());
        UpdateMode();
        UpdateButtons();
    }

    public MvpVmCreationRequest? Result { get; private set; }

    private void BrowseIso_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Select installer ISO",
            Filter = "ISO images (*.iso)|*.iso|All files (*.*)|*.*"
        };

        if (dialog.ShowDialog(this) == true)
        {
            IsoPathBox.Text = dialog.FileName;
            UpdateReview();
        }
    }

    private void TemplateBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        ApplyTemplate(GetSelectedTemplate());
        UpdateReview();
    }

    private void BeginnerMode_Changed(object sender, RoutedEventArgs e)
    {
        if (TemplateBox.SelectedItem is null)
        {
            return;
        }

        UpdateMode();
        if (BeginnerModeBox.IsChecked == true)
        {
            ApplyTemplate(GetSelectedTemplate());
        }

        UpdateReview();
    }

    private void ApplyRecommended_Click(object sender, RoutedEventArgs e)
    {
        ApplyTemplate(GetSelectedTemplate());
        UpdateReview();
    }

    private void Next_Click(object sender, RoutedEventArgs e)
    {
        WizardTabs.SelectedIndex = 1;
        UpdateReview();
        UpdateButtons();
    }

    private void Back_Click(object sender, RoutedEventArgs e)
    {
        WizardTabs.SelectedIndex = 0;
        UpdateButtons();
    }

    private void WizardTabs_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!ReferenceEquals(e.OriginalSource, WizardTabs))
        {
            return;
        }

        if (WizardTabs.SelectedIndex == 1)
        {
            UpdateReview();
        }

        UpdateButtons();
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }

    private void Create_Click(object sender, RoutedEventArgs e)
    {
        var request = BuildRequest();
        var errors = MvpVmManager.ValidateCreationRequest(request);
        UpdateReview();
        if (errors.Count > 0)
        {
            return;
        }

        Result = request;
        DialogResult = true;
        Close();
    }

    private MvpVmCreationRequest BuildRequest()
    {
        _ = int.TryParse(CpuBox.Text, out var cpuCount);
        _ = int.TryParse(MemoryBox.Text, out var memoryMb);
        _ = long.TryParse(DiskSizeBox.Text, out var diskSizeGb);
        var template = GetSelectedTemplate();

        return new MvpVmCreationRequest
        {
            Name = NameBox.Text,
            OsType = OsTypeBox.SelectedItem is OsType osType ? osType : template.OsType,
            IsoPath = string.IsNullOrWhiteSpace(IsoPathBox.Text) ? null : IsoPathBox.Text.Trim(),
            CpuCount = cpuCount,
            MemoryMb = memoryMb,
            DiskSizeGb = diskSizeGb,
            NetworkMode = NetworkBox.SelectedItem is NetworkMode networkMode ? networkMode : template.RecommendedNetworkMode,
            BackendId = BackendBox.SelectedValue as string ?? "mock",
            TemplateId = template.Id,
            Preset = template.Preset,
            FirmwareMode = FirmwareBox.SelectedItem is FirmwareMode firmware ? firmware : template.RecommendedFirmwareMode
        };
    }

    private void ApplyTemplate(VmCreationTemplate template)
    {
        OsTypeBox.SelectedItem = template.OsType;
        CpuBox.Text = template.RecommendedCpuCount.ToString();
        MemoryBox.Text = template.RecommendedMemoryMb.ToString();
        DiskSizeBox.Text = template.RecommendedDiskSizeGb.ToString();
        NetworkBox.SelectedItem = template.RecommendedNetworkMode;
        FirmwareBox.SelectedItem = template.RecommendedFirmwareMode;
        TemplateDescriptionText.Text = template.Description;
        IsoHintText.Text = template.IsoHint;
        PresetSummaryText.Text = $"{template.Preset} preset: {template.RecommendedCpuCount} vCPU, {template.RecommendedMemoryMb} MB RAM, {template.RecommendedDiskSizeGb} GB disk, {template.RecommendedFirmwareMode}, {template.RecommendedNetworkMode}.";
        if (string.IsNullOrWhiteSpace(NameBox.Text) || NameBox.Text == "Windows Test Lab")
        {
            NameBox.Text = $"{template.DisplayName} VM";
        }
    }

    private void UpdateReview()
    {
        if (!IsLoaded)
        {
            return;
        }

        var request = BuildRequest();
        var errors = MvpVmManager.ValidateCreationRequest(request);
        var warnings = MvpVmManager.GetCreationWarnings(request);
        var suggestions = MvpVmManager.GetCreationRecoverySuggestions(request);
        var template = GetSelectedTemplate();

        var review = new StringBuilder();
        review.AppendLine($"Template:   {template.DisplayName}");
        review.AppendLine($"Name:       {request.Name}");
        review.AppendLine($"OS Type:    {request.OsType}");
        review.AppendLine($"ISO:        {(string.IsNullOrWhiteSpace(request.IsoPath) ? "None" : request.IsoPath)}");
        review.AppendLine($"CPU Cores:  {request.CpuCount}");
        review.AppendLine($"RAM:        {request.MemoryMb} MB");
        review.AppendLine($"Disk:       {request.DiskSizeGb} GB qcow2 metadata");
        review.AppendLine($"Firmware:   {request.FirmwareMode}");
        review.AppendLine($"Network:    {request.NetworkMode}");
        review.AppendLine($"Backend:    {request.BackendId}");
        review.AppendLine($"Mode:       {(BeginnerModeBox.IsChecked == true ? "Beginner recommendations" : "Advanced overrides")}");
        review.AppendLine();
        review.AppendLine(request.BackendId == "qemu"
            ? "This creates a persisted QEMU-targeted profile. Start will use the configured QEMU backend."
            : "This creates a persisted mock profile for manager testing. Switch backend to QEMU when ready.");
        ReviewBox.Text = review.ToString();

        var validation = new StringBuilder();
        if (errors.Count == 0)
        {
            validation.AppendLine("Ready to create.");
        }
        else
        {
            validation.AppendLine("Fix before creating:");
            foreach (var error in errors)
            {
                validation.AppendLine($"- {error}");
            }
        }

        if (warnings.Count > 0)
        {
            validation.AppendLine();
            validation.AppendLine("Warnings:");
            foreach (var warning in warnings)
            {
                validation.AppendLine($"- {warning}");
            }
        }

        validation.AppendLine();
        validation.AppendLine("Recovery suggestions:");
        foreach (var suggestion in suggestions)
        {
            validation.AppendLine($"- {suggestion}");
        }

        ValidationBox.Text = validation.ToString();
    }

    private void UpdateButtons()
    {
        var onReview = WizardTabs.SelectedIndex == 1;
        BackButton.IsEnabled = onReview;
        NextButton.IsEnabled = !onReview;
        CreateButton.IsEnabled = onReview;
        StepText.Text = onReview ? "Step 2 of 2" : "Step 1 of 2";
    }

    private void UpdateMode()
    {
        var beginner = BeginnerModeBox.IsChecked == true;
        OsTypeBox.IsEnabled = !beginner;
        CpuBox.IsEnabled = !beginner;
        MemoryBox.IsEnabled = !beginner;
        DiskSizeBox.IsEnabled = !beginner;
        FirmwareBox.IsEnabled = !beginner;
        NetworkBox.IsEnabled = !beginner;
        PresetSummaryText.Text = beginner
            ? $"{GetSelectedTemplate().DisplayName} recommendations are locked. Turn off beginner mode to edit resources."
            : "Advanced mode is enabled. Resource changes are validated before creation.";
    }

    private VmCreationTemplate GetSelectedTemplate()
    {
        return TemplateBox.SelectedItem as VmCreationTemplate ?? _templates.First(template => template.Id == "custom");
    }

    private sealed record BackendChoice(string Id, string Name);
}
