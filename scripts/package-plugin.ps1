param(
    [ValidateSet("Debug", "Release")]
    [string]$Configuration = "Release"
)

$ErrorActionPreference = "Stop"
$repoRoot = Split-Path -Parent $PSScriptRoot
$project = Join-Path $repoRoot "AnalogSignalEffects\AnalogSignalEffects.csproj"
$targetFramework = "net10.0-windows10.0.19041.0"
$pluginDll = Join-Path $repoRoot "AnalogSignalEffects\bin\$Configuration\$targetFramework\AnalogSignalEffects.dll"
$stage = Join-Path $repoRoot "artifacts\package-stage"
$version = "0.1.0"
$output = Join-Path $repoRoot "artifacts\AnalogSignalEffects-$version.ymme"

if (-not (Test-Path $pluginDll)) {
    throw "Plugin assembly was not found: $pluginDll. Build the solution before packaging."
}

if (Test-Path $stage) {
    Remove-Item $stage -Recurse -Force
}
New-Item -ItemType Directory -Path $stage -Force | Out-Null
Copy-Item $pluginDll (Join-Path $stage "AnalogSignalEffects.dll")
Copy-Item (Join-Path $repoRoot "README.md") (Join-Path $stage "README.md")

New-Item -ItemType Directory -Path (Split-Path -Parent $output) -Force | Out-Null
if (Test-Path $output) {
    Remove-Item $output -Force
}
Compress-Archive -Path (Join-Path $stage "*") -DestinationPath $output -CompressionLevel Optimal
Remove-Item $stage -Recurse -Force

Write-Host "Created YMM4 plugin installer package: $output"
