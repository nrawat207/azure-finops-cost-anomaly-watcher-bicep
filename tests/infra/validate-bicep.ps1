# Lints and compiles infra/main.bicep and every parameter file under infra/parameters.
# Usage: pwsh ./tests/infra/validate-bicep.ps1
[CmdletBinding()]
param(
    [string]$TemplateFile,
    [string]$ParametersDirectory
)

$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
if (-not $TemplateFile) { $TemplateFile = Join-Path $repoRoot 'infra\main.bicep' }
if (-not $ParametersDirectory) { $ParametersDirectory = Join-Path $repoRoot 'infra\parameters' }

az bicep version
if ($LASTEXITCODE -ne 0) { throw 'Azure CLI with Bicep is required.' }

Write-Host "Linting $TemplateFile"
az bicep lint --file $TemplateFile
if ($LASTEXITCODE -ne 0) { throw "Bicep lint failed for $TemplateFile" }

Write-Host "Building $TemplateFile"
az bicep build --file $TemplateFile --stdout | Out-Null
if ($LASTEXITCODE -ne 0) { throw "Bicep build failed for $TemplateFile" }

$parameterFiles = Get-ChildItem -Path $ParametersDirectory -Filter *.bicepparam -File
if (-not $parameterFiles) { throw "No .bicepparam files found in $ParametersDirectory" }

foreach ($file in $parameterFiles) {
    Write-Host "Building $($file.FullName)"
    az bicep build-params --file $file.FullName --stdout | Out-Null
    if ($LASTEXITCODE -ne 0) { throw "Bicep parameter build failed for $($file.Name)" }
}

Write-Host "Bicep validation passed for $($parameterFiles.Count) parameter file(s)."
