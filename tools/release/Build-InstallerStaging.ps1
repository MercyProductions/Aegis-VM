param(
    [string]$Configuration = "Release",
    [string]$Runtime = "win-x64",
    [string]$Version = "0.17.0-beta.8",
    [ValidateSet("dev", "alpha", "beta", "stable")]
    [string]$Channel = "beta",
    [string]$OutputDirectory = ""
)

$ErrorActionPreference = "Stop"
$env:MSBUILDDISABLENODEREUSE = "1"
$root = Resolve-Path (Join-Path $PSScriptRoot "..\..")

if ([string]::IsNullOrWhiteSpace($OutputDirectory)) {
    $OutputDirectory = Join-Path $root "artifacts\installer-staging\AegisVM"
}

$parent = Split-Path -Parent $OutputDirectory
if (-not (Test-Path $parent)) {
    New-Item -ItemType Directory -Force -Path $parent | Out-Null
}

New-Item -ItemType Directory -Force -Path $OutputDirectory | Out-Null

$project = Join-Path $root "src\aegisvm-ui\AegisVM.Desktop.csproj"
dotnet publish $project `
    --configuration $Configuration `
    --runtime $Runtime `
    --self-contained true `
    -m:1 `
    -nr:false `
    -p:NuGetAudit=false `
    -p:UseSharedCompilation=false `
    -p:BuildInParallel=false `
    -p:PublishSingleFile=false `
    -p:PublishReadyToRun=true `
    --output $OutputDirectory

if (-not (Test-Path (Join-Path $OutputDirectory "AegisVM.Desktop.exe"))) {
    throw "Publish did not produce AegisVM.Desktop.exe in $OutputDirectory."
}

$manifestTemplate = Join-Path $PSScriptRoot "installer\AppxManifest.template.xml"
$manifestTarget = Join-Path $OutputDirectory "AppxManifest.xml"
if (Test-Path $manifestTemplate) {
    $manifest = Get-Content -Raw -Path $manifestTemplate
    $packageVersion = $Version -replace "[+-].*$", ""
    $versionParts = @($packageVersion.Split("."))
    while ($versionParts.Count -lt 4) {
        $versionParts += "0"
    }

    $packageVersion = ($versionParts | Select-Object -First 4) -join "."
    $manifest = $manifest.Replace("{{VERSION}}", $packageVersion)
    $manifest = $manifest.Replace("{{CHANNEL}}", $Channel)
    Set-Content -Path $manifestTarget -Value $manifest -Encoding UTF8
}

$layout = [ordered]@{
    productId = "aegisvm.desktop"
    version = $Version
    channel = $Channel
    runtime = $Runtime
    createdUtc = [DateTimeOffset]::UtcNow.ToString("O")
    packageKind = "installer-staging"
    stagingRoot = (Resolve-Path $OutputDirectory).Path
    installerTarget = "%LOCALAPPDATA%\Programs\AegisVM"
    dataRoot = "%LOCALAPPDATA%\AegisVM"
    portableMarker = $false
    safetyRules = @(
        "Installer staging does not install QEMU, drivers, certificates, or Windows optional features.",
        "User VM data is kept in LocalAppData and is not included in package output.",
        "Stable releases require signed binaries and a signed package before distribution."
    )
}

$layoutPath = Join-Path $OutputDirectory "install-layout.json"
$layout | ConvertTo-Json -Depth 6 | Set-Content -Path $layoutPath -Encoding UTF8

Write-Output "Installer staging created: $OutputDirectory"
Write-Output "Layout manifest: $layoutPath"
