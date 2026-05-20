param(
    [switch]$SkipBuild
)

$ErrorActionPreference = "Stop"
$root = Resolve-Path (Join-Path $PSScriptRoot "..\..")

$required = @(
    "docs\23-phase-18-product-ecosystem-licensing-support.md",
    "docs\product\README.md",
    "docs\product\quick-start.md",
    "docs\product\troubleshooting.md",
    "docs\product\licensing.md",
    "docs\product\privacy-security.md",
    "docs\product\support.md",
    "docs\product\release-notes.md",
    "docs\specs\license-file.schema.json",
    "docs\specs\feature-flags.schema.json",
    "docs\specs\release-notes.schema.json",
    "tools\product\aegisvm-license.sample.json",
    "tools\product\aegisvm-feature-flags.sample.json",
    "tools\product\aegisvm-release-notes.sample.json"
)

foreach ($relative in $required) {
    $path = Join-Path $root $relative
    if (-not (Test-Path $path)) {
        throw "Missing productization artifact: $relative"
    }
}

$license = Get-Content -Raw -Path (Join-Path $root "tools\product\aegisvm-license.sample.json") | ConvertFrom-Json
$flags = Get-Content -Raw -Path (Join-Path $root "tools\product\aegisvm-feature-flags.sample.json") | ConvertFrom-Json
$releaseNotes = Get-Content -Raw -Path (Join-Path $root "tools\product\aegisvm-release-notes.sample.json") | ConvertFrom-Json

foreach ($property in @("licenseId", "subject", "tier", "issuedUtc", "expiresUtc", "features", "signature")) {
    if (-not ($license.PSObject.Properties.Name -contains $property)) {
        throw "Sample license is missing $property."
    }
}

if (-not ($license.features -contains "vm.create")) {
    throw "Sample license must include vm.create."
}

if (-not ($flags.PSObject.Properties.Name -contains "flags") -or $flags.flags.Count -eq 0) {
    throw "Feature flag sample must contain flags."
}

$autoUploadText = Get-Content -Raw -Path (Join-Path $root "docs\product\privacy-security.md")
if ($autoUploadText -notmatch "No automatic upload") {
    throw "Privacy documentation must state that support upload is not automatic."
}

if (-not $releaseNotes.highlights -or -not $releaseNotes.knownIssues) {
    throw "Release notes sample must include highlights and known issues."
}

if (-not $SkipBuild) {
    dotnet build (Join-Path $root "AegisVM.slnx") -m:1
}

Write-Output "Productization checks passed."
