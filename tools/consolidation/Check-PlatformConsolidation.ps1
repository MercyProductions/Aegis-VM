param(
    [switch]$SkipBuild
)

$ErrorActionPreference = "Stop"
$root = Resolve-Path (Join-Path $PSScriptRoot "..\..")

$required = @(
    "docs\25-phase-20-final-consolidation-security-roadmap.md",
    "docs\final\architecture-report.md",
    "docs\final\security-hardening-plan.md",
    "docs\final\release-readiness-checklist.md",
    "docs\final\plugin-api-rules.md",
    "docs\final\testing-matrix.md",
    "docs\final\maintenance-plan.md",
    "docs\final\roadmap.md",
    "docs\final\known-remaining-risks.md",
    "docs\specs\platform-consolidation.schema.json",
    "tools\consolidation\aegisvm-platform-consolidation.sample.json",
    "src\aegisvm-host\PlatformConsolidationModels.cs",
    "src\aegisvm-host\PlatformConsolidationService.cs"
)

foreach ($relative in $required) {
    $path = Join-Path $root $relative
    if (-not (Test-Path $path)) {
        throw "Missing consolidation artifact: $relative"
    }
}

$schema = Get-Content -Raw -Path (Join-Path $root "docs\specs\platform-consolidation.schema.json") | ConvertFrom-Json
$sample = Get-Content -Raw -Path (Join-Path $root "tools\consolidation\aegisvm-platform-consolidation.sample.json") | ConvertFrom-Json

if (-not $schema.title) {
    throw "Consolidation schema is missing title."
}

foreach ($property in @("schemaVersion", "architectureAudit", "threatModel", "driverSafetyChecklist", "isolationModel", "pluginPermissionRules", "backendFallbackPolicy", "configMigrationPolicy", "crashFailureResponsePolicy", "releaseQualityGates", "testingMatrix", "maintenancePlan", "roadmap", "knownRemainingRisks")) {
    if (-not ($sample.PSObject.Properties.Name -contains $property)) {
        throw "Consolidation sample is missing $property."
    }
}

$sensitive = @("ModifyVmProfiles", "StartStopVm", "DiskManagement", "ExperimentalBackend", "NativeDriverAccess")
foreach ($permission in $sample.pluginPermissionRules) {
    if ($sensitive -contains $permission.permission -and $permission.defaultAllowed) {
        throw "Sensitive plugin permission must be default-deny: $($permission.permission)"
    }
}

$blockingGates = @($sample.releaseQualityGates | Where-Object { $_.blocksStableRelease -eq $true })
if ($blockingGates.Count -eq 0) {
    throw "At least one release quality gate must block stable release."
}

$roadmapHorizons = @($sample.roadmap | ForEach-Object { $_.horizon })
foreach ($horizon in @("SixMonths", "TwelveMonths")) {
    if ($roadmapHorizons -notcontains $horizon) {
        throw "Roadmap is missing $horizon."
    }
}

$privacyDoc = Get-Content -Raw -Path (Join-Path $root "docs\final\security-hardening-plan.md")
if ($privacyDoc -notmatch "No automatic upload") {
    throw "Security hardening plan must state no automatic upload for support evidence."
}

if (-not $SkipBuild) {
    dotnet build (Join-Path $root "AegisVM.slnx") -m:1
}

Write-Output "Platform consolidation checks passed."
