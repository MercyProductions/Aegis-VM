param(
    [switch]$SkipBuild
)

$ErrorActionPreference = "Stop"
$root = Resolve-Path (Join-Path $PSScriptRoot "..\..")
$schema = Join-Path $root "docs\specs\release-manifest.schema.json"
$sample = Join-Path $root "tools\release\aegisvm-release.sample.json"
$channels = Join-Path $root "tools\release\aegisvm-release-channels.sample.json"
$phaseDoc = Join-Path $root "docs\22-phase-17-production-packaging-release.md"
$project = Join-Path $root "src\aegisvm-ui\AegisVM.Desktop.csproj"
$portableScript = Join-Path $root "tools\release\Build-Portable.ps1"
$installerScript = Join-Path $root "tools\release\Build-InstallerStaging.ps1"
$repairScript = Join-Path $root "tools\release\Repair-AegisVM.ps1"
$uninstallScript = Join-Path $root "tools\release\Uninstall-AegisVM.ps1"
$appxTemplate = Join-Path $root "tools\release\installer\AppxManifest.template.xml"

$required = @($schema, $sample, $channels, $phaseDoc, $project, $portableScript, $installerScript, $repairScript, $uninstallScript, $appxTemplate)
foreach ($path in $required) {
    if (-not (Test-Path $path)) {
        throw "Missing required release file: $path"
    }
}

$schemaJson = Get-Content -Raw -Path $schema | ConvertFrom-Json
$sampleJson = Get-Content -Raw -Path $sample | ConvertFrom-Json
$channelsJson = Get-Content -Raw -Path $channels | ConvertFrom-Json

if (-not $schemaJson.title) {
    throw "Release schema is missing title."
}

if (-not $channelsJson.channels -or $channelsJson.channels.Count -lt 1) {
    throw "Release channels sample must define at least one channel."
}

foreach ($property in @("productId", "version", "channel", "artifacts", "dependencies", "update", "migrations", "uninstall")) {
    if (-not ($sampleJson.PSObject.Properties.Name -contains $property)) {
        throw "Sample release manifest is missing $property."
    }
}

if ($sampleJson.uninstall.removesDriversAutomatically) {
    throw "Release manifest must not remove drivers automatically."
}

$autoInstallDependencies = @($sampleJson.dependencies | Where-Object { $_.mayInstallAutomatically -eq $true })
if ($autoInstallDependencies.Count -gt 0) {
    throw "Release dependencies must not auto-install during Phase 17."
}

if (-not $SkipBuild) {
    dotnet build (Join-Path $root "AegisVM.slnx") -m:1
}

Write-Output "Release readiness checks passed."
