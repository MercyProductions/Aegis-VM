param(
    [string]$InstallRoot = "",
    [string]$DataRoot = "",
    [switch]$Apply,
    [switch]$RemoveUserData,
    [switch]$ConfirmUserDataRemoval
)

$ErrorActionPreference = "Stop"

if ([string]::IsNullOrWhiteSpace($InstallRoot)) {
    $InstallRoot = Join-Path $env:LOCALAPPDATA "Programs\AegisVM"
}

if ([string]::IsNullOrWhiteSpace($DataRoot)) {
    $DataRoot = Join-Path $env:LOCALAPPDATA "AegisVM"
}

$report = [ordered]@{
    productId = "aegisvm.desktop"
    action = if ($Apply) { "uninstall" } else { "uninstall-preview" }
    timestampUtc = [DateTimeOffset]::UtcNow.ToString("O")
    installRoot = $InstallRoot
    dataRoot = $DataRoot
    preserveUserData = -not $RemoveUserData
    removed = @()
    skipped = @()
    safetyRules = @(
        "Preview is the default.",
        "User data is preserved unless -RemoveUserData and -ConfirmUserDataRemoval are both supplied.",
        "Future driver components require a separate signed-driver uninstall path."
    )
}

if ($Apply -and (Test-Path $InstallRoot)) {
    Remove-Item -LiteralPath $InstallRoot -Recurse -Force
    $report.removed += $InstallRoot
}
elseif (Test-Path $InstallRoot) {
    $report.skipped += "Would remove install root: $InstallRoot"
}
else {
    $report.skipped += "Install root not found: $InstallRoot"
}

if ($RemoveUserData) {
    if (-not $ConfirmUserDataRemoval) {
        throw "Refusing to remove user data without -ConfirmUserDataRemoval."
    }

    if ($Apply -and (Test-Path $DataRoot)) {
        Remove-Item -LiteralPath $DataRoot -Recurse -Force
        $report.removed += $DataRoot
    }
    elseif (Test-Path $DataRoot) {
        $report.skipped += "Would remove user data: $DataRoot"
    }
}
else {
    $report.skipped += "Preserving user data: $DataRoot"
}

$report | ConvertTo-Json -Depth 6
