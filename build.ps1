$ErrorActionPreference = "Stop"

$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$outDir = Join-Path $scriptDir "bin\Release"
if (-not (Test-Path $outDir)) {
    New-Item -ItemType Directory -Path $outDir -Force | Out-Null
}

$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path $csc)) {
    throw "C# compiler not found at $csc"
}

$sources = Get-ChildItem -Path (Join-Path $scriptDir "src") -Filter "*.cs" -Recurse | ForEach-Object { $_.FullName }
$exePath = Join-Path $outDir "TapeLabelGenerator.exe"
$manifestPath = Join-Path $scriptDir "app.manifest"

Write-Host "Building TapeLabelGenerator.exe..." -ForegroundColor Cyan

$argsList = @(
    "/nologo",
    "/target:winexe",
    "/optimize+",
    "/platform:anycpu",
    "/out:$exePath",
    "/win32manifest:$manifestPath",
    "/reference:System.dll",
    "/reference:System.Core.dll",
    "/reference:System.Drawing.dll",
    "/reference:System.Windows.Forms.dll"
) + $sources

& $csc @argsList
if ($LASTEXITCODE -ne 0) {
    throw "Compilation failed with exit code $LASTEXITCODE"
}

Write-Host "Build succeeded: $exePath" -ForegroundColor Green
