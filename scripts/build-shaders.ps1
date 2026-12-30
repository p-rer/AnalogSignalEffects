param(
    [ValidateSet("Debug", "Release")]
    [string]$Configuration = "Release"
)

$ErrorActionPreference = "Stop"
$repoRoot = Split-Path -Parent $PSScriptRoot
$shaderRoot = Join-Path $repoRoot "AnalogSignalEffects.Shader"
$outputRoot = Join-Path $repoRoot $Configuration

$sdkBin = Join-Path "${env:ProgramFiles(x86)}" "Windows Kits\10\bin"
$fxc = Get-ChildItem -Path $sdkBin -Filter "fxc.exe" -Recurse -ErrorAction SilentlyContinue |
    Where-Object { $_.FullName -match "\\x64\\fxc\.exe$" } |
    Sort-Object FullName -Descending |
    Select-Object -First 1

if (-not $fxc) {
    throw "fxc.exe was not found in the Windows 10 SDK. Install the Windows SDK with the DirectX shader compiler."
}

New-Item -ItemType Directory -Path $outputRoot -Force | Out-Null
$shaderFiles = Get-ChildItem -Path $shaderRoot -Filter "*.hlsl" | Sort-Object Name
if ($shaderFiles.Count -ne 10) {
    throw "Expected 10 effect shaders, found $($shaderFiles.Count)."
}

foreach ($shader in $shaderFiles) {
    $output = Join-Path $outputRoot ($shader.BaseName + ".cso")
    Write-Host "Compiling $($shader.Name)"
    & $fxc.FullName /nologo /Ges /O3 /T ps_4_1 /E main /I $shaderRoot /Fo $output $shader.FullName
    if ($LASTEXITCODE -ne 0) {
        throw "HLSL compilation failed for $($shader.Name) with exit code $LASTEXITCODE."
    }
}

Write-Host "Compiled $($shaderFiles.Count) pixel shaders to $outputRoot"
