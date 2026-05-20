param(
    [string]$DataRoot = "",
    [string]$QemuHome = "",
    [switch]$Apply
)

$ErrorActionPreference = "Stop"

if ([string]::IsNullOrWhiteSpace($DataRoot)) {
    $DataRoot = Join-Path $env:LOCALAPPDATA "AegisVM"
}

$directories = @(
    "profiles",
    "vms",
    "disks",
    "logs",
    "runtime",
    "exports",
    "diagnostics",
    "release",
    "updates",
    "crash-reports",
    "migrations",
    "backups"
)

$report = [ordered]@{
    productId = "aegisvm.desktop"
    action = if ($Apply) { "repair" } else { "repair-preview" }
    timestampUtc = [DateTimeOffset]::UtcNow.ToString("O")
    dataRoot = $DataRoot
    qemuHome = $QemuHome
    checks = @()
    notes = @(
        "Repair does not install QEMU, drivers, certificates, or Windows optional features.",
        "Repair only creates missing app-owned folders and reports backend locator hints when -Apply is used.",
        "VM disks, profiles, snapshots, and exports are never deleted by this script."
    )
}

foreach ($directory in $directories) {
    $path = Join-Path $DataRoot $directory
    if ($Apply -and -not (Test-Path $path)) {
        New-Item -ItemType Directory -Force -Path $path | Out-Null
    }

    $report.checks += [ordered]@{
        name = "folder:$directory"
        path = $path
        exists = Test-Path $path
    }
}

if (-not [string]::IsNullOrWhiteSpace($QemuHome)) {
    $report.checks += [ordered]@{
        name = "qemu-system-x86_64"
        path = Join-Path $QemuHome "qemu-system-x86_64.exe"
        exists = Test-Path (Join-Path $QemuHome "qemu-system-x86_64.exe")
    }
    $report.checks += [ordered]@{
        name = "qemu-img"
        path = Join-Path $QemuHome "qemu-img.exe"
        exists = Test-Path (Join-Path $QemuHome "qemu-img.exe")
    }
}

if ($Apply) {
    $repairDirectory = Join-Path $DataRoot "diagnostics"
    New-Item -ItemType Directory -Force -Path $repairDirectory | Out-Null
    $reportPath = Join-Path $repairDirectory ("repair-{0}.json" -f (Get-Date -Format "yyyyMMdd-HHmmss"))
    $report | ConvertTo-Json -Depth 6 | Set-Content -Path $reportPath -Encoding UTF8
    Write-Output "Repair report written: $reportPath"
}
else {
    $report | ConvertTo-Json -Depth 6
}
