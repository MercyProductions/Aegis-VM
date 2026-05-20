param(
    [string]$Configuration = "Release",
    [string]$Runtime = "win-x64",
    [string]$Version = "0.17.0-beta.8",
    [ValidateSet("dev", "alpha", "beta", "stable")]
    [string]$Channel = "beta",
    [string]$OutputDirectory = "",
    [switch]$Zip
)

$ErrorActionPreference = "Stop"
$env:MSBUILDDISABLENODEREUSE = "1"
$root = Resolve-Path (Join-Path $PSScriptRoot "..\..")

if ([string]::IsNullOrWhiteSpace($OutputDirectory)) {
    $OutputDirectory = Join-Path $root "artifacts\portable\AegisVM"
}

$resolvedOutputParent = Resolve-Path -Path (Split-Path -Parent $OutputDirectory) -ErrorAction SilentlyContinue
if ($null -eq $resolvedOutputParent) {
    New-Item -ItemType Directory -Force -Path (Split-Path -Parent $OutputDirectory) | Out-Null
    $resolvedOutputParent = Resolve-Path -Path (Split-Path -Parent $OutputDirectory)
}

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

New-Item -ItemType File -Force -Path (Join-Path $OutputDirectory "portable.aegisvm") | Out-Null

if ($Zip) {
    $zipPath = Join-Path $root "artifacts\portable\AegisVM-$Version-$Channel-$Runtime.zip"
    if (Test-Path $zipPath) {
        Remove-Item -LiteralPath $zipPath
    }

    Compress-Archive -Path (Join-Path $OutputDirectory "*") -DestinationPath $zipPath
    Write-Output "Portable archive created: $zipPath"
}
else {
    Write-Output "Portable publish created: $OutputDirectory"
}
