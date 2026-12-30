param(
    [ValidateSet("Debug", "Release")]
    [string]$Configuration = "Release"
)

$ErrorActionPreference = "Stop"
$repoRoot = Split-Path -Parent $PSScriptRoot
$targetFramework = "net10.0-windows10.0.19041.0"
$candidateDlls = @(
    (Join-Path $repoRoot "AnalogSignalEffects\bin\$Configuration\$targetFramework\AnalogSignalEffects.dll"),
    (Join-Path $repoRoot "AnalogSignalEffects\bin\x64\$Configuration\$targetFramework\AnalogSignalEffects.dll")
)
$pluginDll = $candidateDlls | Where-Object { Test-Path $_ } | Select-Object -First 1
$stage = Join-Path $repoRoot "artifacts\package-stage"
$projectFile = Join-Path $repoRoot "AnalogSignalEffects\AnalogSignalEffects.csproj"
$projectText = Get-Content $projectFile -Raw
$versionMatch = [regex]::Match($projectText, '<Version>([^<]+)</Version>')
if (-not $versionMatch.Success) { throw "Project version was not found in $projectFile." }
$version = $versionMatch.Groups[1].Value
$output = Join-Path $repoRoot "artifacts\AnalogSignalEffects-$version.ymme"

if ([string]::IsNullOrWhiteSpace($pluginDll) -or -not (Test-Path $pluginDll)) {
    throw "Plugin assembly was not found: $pluginDll. Build the solution before packaging."
}

if (Test-Path $stage) {
    Remove-Item $stage -Recurse -Force
}
New-Item -ItemType Directory -Path $stage -Force | Out-Null
Copy-Item $pluginDll (Join-Path $stage "AnalogSignalEffects.dll")

New-Item -ItemType Directory -Path (Split-Path -Parent $output) -Force | Out-Null
if (Test-Path $output) {
    Remove-Item $output -Force
}
Compress-Archive -Path (Join-Path $stage "*") -DestinationPath $output -CompressionLevel Optimal

Add-Type -AssemblyName System.IO.Compression.FileSystem
$archive = [System.IO.Compression.ZipFile]::OpenRead($output)
try {
    $entries = @($archive.Entries)
    if ($entries.Count -ne 1 -or $entries[0].FullName -ne "AnalogSignalEffects.dll") {
        throw "The .ymme package must contain exactly one root-level AnalogSignalEffects.dll."
    }
}
finally {
    $archive.Dispose()
}

Remove-Item $stage -Recurse -Force

Write-Host "Created YMM4 plugin installer package: $output"
