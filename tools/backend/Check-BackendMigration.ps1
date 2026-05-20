param(
    [switch]$SkipBuild
)

$ErrorActionPreference = "Stop"
$root = Resolve-Path (Join-Path $PSScriptRoot "..\..")

$required = @(
    "docs\24-phase-19-backend-independence-migration.md",
    "docs\specs\backend-migration.schema.json",
    "tools\backend\aegisvm-backend-migration.sample.json",
    "src\aegisvm-host\BackendMigrationModels.cs",
    "src\aegisvm-host\BackendMigrationService.cs"
)

foreach ($relative in $required) {
    $path = Join-Path $root $relative
    if (-not (Test-Path $path)) {
        throw "Missing backend migration artifact: $relative"
    }
}

$schema = Get-Content -Raw -Path (Join-Path $root "docs\specs\backend-migration.schema.json") | ConvertFrom-Json
$sample = Get-Content -Raw -Path (Join-Path $root "tools\backend\aegisvm-backend-migration.sample.json") | ConvertFrom-Json

if (-not $schema.title) {
    throw "Backend migration schema is missing title."
}

foreach ($property in @("schemaVersion", "defaultMode", "routes", "replacementOrder", "comparisonSuite", "regressionRules", "fallbackPolicy")) {
    if (-not ($sample.PSObject.Properties.Name -contains $property)) {
        throw "Backend migration sample is missing $property."
    }
}

if ($sample.defaultMode -ne "hybrid") {
    throw "Backend migration sample should default to hybrid mode."
}

$routesWithoutFallback = @($sample.routes | Where-Object { $_.fallbackRequired -and $_.fallbackProvider -eq "disabled" })
if ($routesWithoutFallback.Count -gt 0) {
    throw "Fallback-required routes must not use disabled fallback provider."
}

$blockerRules = @($sample.regressionRules | Where-Object { $_.severity -eq "blocker" })
if ($blockerRules.Count -eq 0) {
    throw "Backend migration needs at least one blocker regression rule."
}

if (-not $sample.fallbackPolicy.enabled) {
    throw "Fallback policy must be enabled."
}

if (-not $SkipBuild) {
    dotnet build (Join-Path $root "AegisVM.slnx") -m:1
}

Write-Output "Backend migration checks passed."
