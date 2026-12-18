#Requires -Version 7.0
<#
.SYNOPSIS
    Runs a what-if (default) or a create deployment of infra/main.bicep for one environment.

.PARAMETER Environment
    Target environment: dev, uat or prod. Selects infra/parameters/<Environment>.bicepparam.

.PARAMETER ResourceGroup
    Resource group to deploy into. Created when it does not exist.

.PARAMETER Location
    Azure region used when the resource group must be created.

.PARAMETER Deploy
    When set, performs the deployment after the what-if. Without it, only the what-if runs.

.EXAMPLE
    ./scripts/deploy-local.ps1 -Environment dev -ResourceGroup rg-finops-dev -Location eastus2
.EXAMPLE
    ./scripts/deploy-local.ps1 -Environment dev -ResourceGroup rg-finops-dev -Location eastus2 -Deploy
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)][ValidateSet('dev', 'uat', 'prod')][string]$Environment,
    [Parameter(Mandatory)][string]$ResourceGroup,
    [Parameter(Mandatory)][string]$Location,
    [switch]$Deploy
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$template = Join-Path $root 'infra\main.bicep'
$parameters = Join-Path $root "infra\parameters\$Environment.bicepparam"

az account show --output none
if ($LASTEXITCODE -ne 0) { throw 'Not logged in. Run az login first.' }

az group create --name $ResourceGroup --location $Location --output none
if ($LASTEXITCODE -ne 0) { throw "Failed to create or verify resource group '$ResourceGroup'." }

az deployment group what-if `
    --resource-group $ResourceGroup `
    --template-file $template `
    --parameters $parameters `
    --result-format ResourceIdOnly
if ($LASTEXITCODE -ne 0) { throw 'What-if failed.' }

if (-not $Deploy) {
    Write-Host 'What-if complete. Re-run with -Deploy to create the resources.'
    return
}

$deploymentName = "finops-$Environment-$(Get-Date -Format 'yyyyMMddHHmmss')"
az deployment group create `
    --name $deploymentName `
    --resource-group $ResourceGroup `
    --template-file $template `
    --parameters $parameters `
    --output table
if ($LASTEXITCODE -ne 0) { throw 'Deployment failed.' }
