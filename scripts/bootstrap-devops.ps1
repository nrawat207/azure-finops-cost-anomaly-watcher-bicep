<#
.SYNOPSIS
    Bootstraps the Azure side of the Azure DevOps pipelines: resource groups per environment,
    an Entra app registration with a federated credential for the ADO service connection,
    and the RBAC needed by the Bicep deployment.

.DESCRIPTION
    Creates resource groups finops-watcher-<env>-rg for dev, uat and prod, creates an Entra app
    and service principal, adds a workload identity federation credential that trusts the Azure
    DevOps service connection, and grants Contributor and User Access Administrator on each
    resource group. It finishes by printing the values to enter when creating the service
    connection. It stores no secrets; federation means no client secret is created.

.PARAMETER SubscriptionId
    Azure subscription that hosts the FinOps watcher resources.

.PARAMETER AdoOrganization
    Azure DevOps organization name, e.g. 'contoso' (from https://dev.azure.com/contoso).

.PARAMETER AdoOrganizationId
    GUID of the Azure DevOps organization (Organization settings > Overview).

.PARAMETER AdoProject
    Azure DevOps project name that contains the pipelines.

.PARAMETER ServiceConnectionName
    Name of the Azure Resource Manager service connection to create in Azure DevOps.

.PARAMETER Location
    Azure region for the resource groups.

.PARAMETER Workload
    Short workload name used in resource group names.

.PARAMETER AppDisplayName
    Display name for the Entra app registration.

.EXAMPLE
    ./scripts/bootstrap-devops.ps1 -SubscriptionId <sub-guid> -AdoOrganization contoso `
        -AdoOrganizationId <org-guid> -AdoProject FinOpsWatcher
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$SubscriptionId,
    [Parameter(Mandatory)][string]$AdoOrganization,
    [Parameter(Mandatory)][string]$AdoOrganizationId,
    [Parameter(Mandatory)][string]$AdoProject,
    [string]$ServiceConnectionName = 'sc-finops-watcher',
    [string]$Location = 'eastus2',
    [string]$Workload = 'finops-watcher',
    [string]$AppDisplayName = 'sp-finops-watcher-ado'
)

$ErrorActionPreference = 'Stop'
$environments = @('dev', 'uat', 'prod')

function Invoke-Az {
    param([Parameter(ValueFromRemainingArguments)][string[]]$Arguments)
    $output = & az @Arguments
    if ($LASTEXITCODE -ne 0) { throw "az $($Arguments -join ' ') failed with exit code $LASTEXITCODE" }
    return $output
}

Invoke-Az account set --subscription $SubscriptionId | Out-Null
$tenantId = Invoke-Az account show --query tenantId -o tsv
$clientId = $null
$tempFile = Join-Path $env:TEMP "finops-federated-$([guid]::NewGuid()).json"

try {
    foreach ($envName in $environments) {
        $rg = "$Workload-$envName-rg"
        Write-Host "Ensuring resource group $rg in $Location"
        Invoke-Az group create --name $rg --location $Location --tags workload=$Workload env=$envName managedBy=bicep --output none | Out-Null
    }

    $existingAppId = Invoke-Az ad app list --display-name $AppDisplayName --query "[0].appId" -o tsv
    if ($existingAppId) {
        Write-Host "Reusing existing app registration $AppDisplayName ($existingAppId)"
        $clientId = $existingAppId
    }
    else {
        Write-Host "Creating app registration $AppDisplayName"
        $clientId = Invoke-Az ad app create --display-name $AppDisplayName --query appId -o tsv
    }
    $spObjectId = Invoke-Az ad sp list --filter "appId eq '$clientId'" --query "[0].id" -o tsv
    if (-not $spObjectId) {
        Invoke-Az ad sp create --id $clientId --output none | Out-Null
        $spObjectId = Invoke-Az ad sp list --filter "appId eq '$clientId'" --query "[0].id" -o tsv
    }

    # Azure DevOps workload identity federation: issuer is per organization, subject is per service connection.
    $subject = "sc://$AdoOrganization/$AdoProject/$ServiceConnectionName"
    $existingSubjects = Invoke-Az ad app federated-credential list --id $clientId --query "[].subject" -o tsv
    if ($existingSubjects -notcontains $subject) {
        $credential = [ordered]@{
            name        = 'ado-service-connection'
            issuer      = "https://vstoken.dev.azure.com/$AdoOrganizationId"
            subject     = $subject
            audiences   = @('api://AzureADTokenExchange')
            description = 'Azure DevOps service connection (workload identity federation)'
        }
        $credential | ConvertTo-Json | Set-Content -Path $tempFile -Encoding utf8
        Invoke-Az ad app federated-credential create --id $clientId --parameters "@$tempFile" --output none | Out-Null
        Write-Host "Added federated credential for subject $subject"
    }
    else {
        Write-Host "Federated credential for subject $subject already exists"
    }

    foreach ($envName in $environments) {
        $rg = "$Workload-$envName-rg"
        $scope = "/subscriptions/$SubscriptionId/resourceGroups/$rg"
        foreach ($role in @('Contributor', 'User Access Administrator')) {
            Write-Host "Assigning '$role' on $rg"
            Invoke-Az role assignment create --assignee-object-id $spObjectId --assignee-principal-type ServicePrincipal --role $role --scope $scope --output none | Out-Null
        }
    }
}
finally {
    if (Test-Path $tempFile) { Remove-Item $tempFile -Force }
}

Write-Host ''
Write-Host 'Configure the Azure DevOps service connection with these values:' -ForegroundColor Green
[pscustomobject]@{
    ConnectionType           = 'Azure Resource Manager'
    AuthenticationMethod     = 'Workload identity federation (manual)'
    ServiceConnectionName    = $ServiceConnectionName
    ServicePrincipalId      = $clientId
    TenantId                 = $tenantId
    SubscriptionId           = $SubscriptionId
    SubscriptionName         = (Invoke-Az account show --query name -o tsv)
    FederatedSubjectExpected = $subject
} | Format-List

Write-Host 'Create the variable groups finops-watcher-dev, finops-watcher-uat and finops-watcher-prod with'
Write-Host "resourceGroupName ($Workload-<env>-rg) and location ($Location). See docs/azure-devops-setup.md."
