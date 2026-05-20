param(
    [string]$KnownIssuesPath = "",
    [string]$QaRunPath = "",
    [switch]$SkipBuild,
    [switch]$AllowIncompleteManualSuites
)

$ErrorActionPreference = "Stop"
$root = Resolve-Path (Join-Path $PSScriptRoot "..\..")

if ([string]::IsNullOrWhiteSpace($KnownIssuesPath)) {
    $KnownIssuesPath = Join-Path $root "tools\qa\aegisvm-beta-known-issues.sample.json"
}

if ([string]::IsNullOrWhiteSpace($QaRunPath)) {
    $QaRunPath = Join-Path $root "tools\qa\aegisvm-beta-qa-run.sample.json"
}

$requiredFiles = @(
    "docs\47-beta-task-9-hardening-release-candidate-review.md",
    "docs\beta\beta-release-checklist.md",
    "docs\beta\qa-matrix.md",
    "docs\beta\bug-triage-rules.md",
    "docs\specs\beta-known-issues.schema.json",
    "docs\specs\beta-qa-run.schema.json",
    "tools\qa\aegisvm-beta-known-issues.sample.json",
    "tools\qa\aegisvm-beta-qa-run.sample.json"
)

foreach ($relative in $requiredFiles) {
    $path = Join-Path $root $relative
    if (-not (Test-Path $path)) {
        throw "Missing beta RC artifact: $relative"
    }
}

$knownIssues = Get-Content -Raw -Path $KnownIssuesPath | ConvertFrom-Json
$qaRun = Get-Content -Raw -Path $QaRunPath | ConvertFrom-Json

foreach ($property in @("schemaVersion", "release", "generatedUtc", "issues")) {
    if (-not ($knownIssues.PSObject.Properties.Name -contains $property)) {
        throw "Known issues tracker is missing $property."
    }
}

foreach ($property in @("schemaVersion", "release", "runId", "startedUtc", "environment", "suites")) {
    if (-not ($qaRun.PSObject.Properties.Name -contains $property)) {
        throw "QA run is missing $property."
    }
}

$openBlockers = @($knownIssues.issues | Where-Object {
    $_.severity -in @("blocker", "critical") -and $_.status -in @("open", "mitigated")
})
if ($openBlockers.Count -gt 0) {
    $ids = ($openBlockers | ForEach-Object { $_.id }) -join ", "
    throw "Beta RC is blocked by open blocker/critical issues: $ids"
}

$unsafeAccepted = @($knownIssues.issues | Where-Object {
    $_.status -eq "accepted" -and ($_.dataLossRisk -eq $true -or $_.securityRisk -eq $true)
})
if ($unsafeAccepted.Count -gt 0) {
    $ids = ($unsafeAccepted | ForEach-Object { $_.id }) -join ", "
    throw "Accepted known issues cannot carry data-loss or security risk: $ids"
}

$requiredSuites = @(
    "regression",
    "vm-boot",
    "snapshot-restore",
    "networking",
    "installer",
    "config-corruption",
    "crash-recovery",
    "long-session",
    "performance-baseline"
)

$suiteIds = @($qaRun.suites | ForEach-Object { $_.id })
foreach ($required in $requiredSuites) {
    if ($suiteIds -notcontains $required) {
        throw "QA run is missing required suite: $required"
    }
}

$failedSuites = @($qaRun.suites | Where-Object { $_.requiredForBeta -eq $true -and $_.status -in @("fail", "blocked") })
if ($failedSuites.Count -gt 0) {
    $ids = ($failedSuites | ForEach-Object { $_.id }) -join ", "
    throw "Beta RC has failed or blocked required QA suites: $ids"
}

$failedCases = @($qaRun.suites | ForEach-Object { $_.cases } | Where-Object { $_.status -in @("fail", "blocked") })
if ($failedCases.Count -gt 0) {
    $ids = ($failedCases | ForEach-Object { $_.id }) -join ", "
    throw "Beta RC has failed or blocked QA cases: $ids"
}

if (-not $AllowIncompleteManualSuites) {
    $incompleteSuites = @($qaRun.suites | Where-Object { $_.requiredForBeta -eq $true -and $_.status -eq "not-run" })
    $incompleteCases = @($qaRun.suites | ForEach-Object { $_.cases } | Where-Object { $_.status -eq "not-run" })
    if ($incompleteSuites.Count -gt 0 -or $incompleteCases.Count -gt 0) {
        throw "Manual QA is incomplete. Re-run with -AllowIncompleteManualSuites only for planning checks."
    }
}

Get-ChildItem -Path (Join-Path $root "docs\specs") -Filter "*.json" | ForEach-Object {
    Get-Content -LiteralPath $_.FullName -Raw | ConvertFrom-Json | Out-Null
}

& (Join-Path $root "tools\release\Check-ReleaseReadiness.ps1") -SkipBuild | Out-Null
& (Join-Path $root "tools\product\Check-Productization.ps1") -SkipBuild | Out-Null

if (-not $SkipBuild) {
    dotnet build (Join-Path $root "AegisVM.slnx") -m:1 -v:minimal
}

Write-Output "Beta release-candidate checks passed."
