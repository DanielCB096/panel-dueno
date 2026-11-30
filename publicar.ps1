param(
    [string]$Runtime = "win-x64",
    [switch]$NoSingleFile
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$project = Join-Path $root "src\PanelDueno\PanelDueno.csproj"
$output = Join-Path $root "artifacts\publish"

if (Test-Path $output) { Remove-Item $output -Recurse -Force }

$arguments = @(
    "publish", $project,
    "-c", "Release",
    "-r", $Runtime,
    "--self-contained", "true",
    "-o", $output
)
if (-not $NoSingleFile) {
    $arguments += "-p:PublishSingleFile=true"
    $arguments += "-p:IncludeNativeLibrariesForSelfExtract=true"
}

& dotnet @arguments
if ($LASTEXITCODE -ne 0) {
    Write-Error "No se pudo publicar el panel."
    exit 1
}

Write-Host "Listo: $output\PanelDueno.exe"
