@description('Azure region for the plan and Function App.')
param location string

@description('Name of the Function App (globally unique).')
param functionAppName string

@description('Name of the Flex Consumption plan.')
param planName string

@description('Blob endpoint of the deployment storage account, e.g. https://<name>.blob.core.windows.net/.')
param deploymentBlobEndpoint string

@description('Name of the deployment package container.')
param deploymentContainerName string

@description('Storage account name used for identity-based AzureWebJobsStorage.')
param storageAccountName string

@description('Application Insights connection string.')
param appInsightsConnectionString string

@description('Additional app settings specific to this workload (scan options, alerts, reports).')
param workloadAppSettings object = {}

@description('Maximum number of Flex instances that can scale out.')
@minValue(40)
@maxValue(1000)
param maximumInstanceCount int = 100

@description('Memory per Flex instance in MB (512, 2048 or 4096).')
@allowed([
  512
  2048
  4096
])
param instanceMemoryMB int = 2048

@description('Resource tags applied to the plan and Function App.')
param tags object

resource plan 'Microsoft.Web/serverfarms@2024-04-01' = {
  name: planName
  location: location
  tags: tags
  kind: 'functionapp'
  sku: {
    tier: 'FlexConsumption'
    name: 'FC1'
  }
  properties: {
    reserved: true
  }
}

resource functionApp 'Microsoft.Web/sites@2024-04-01' = {
  name: functionAppName
  location: location
  tags: tags
  kind: 'functionapp,linux'
  identity: {
    type: 'SystemAssigned'
  }
  properties: {
    serverFarmId: plan.id
    httpsOnly: true
    functionAppConfig: {
      deployment: {
        storage: {
          type: 'blobContainer'
          value: '${deploymentBlobEndpoint}${deploymentContainerName}'
          authentication: {
            type: 'SystemAssignedIdentity'
          }
        }
      }
      scaleAndConcurrency: {
        maximumInstanceCount: maximumInstanceCount
        instanceMemoryMB: instanceMemoryMB
      }
      runtime: {
        name: 'dotnet-isolated'
        version: '10.0'
      }
    }
    siteConfig: {
      minTlsVersion: '1.2'
      ftpsState: 'Disabled'
      http20Enabled: true
      appSettings: [for setting in items(union(
        {
          AzureWebJobsStorage__accountName: storageAccountName
          APPLICATIONINSIGHTS_CONNECTION_STRING: appInsightsConnectionString
        },
        workloadAppSettings
      )): {
        name: setting.key
        value: string(setting.value)
      }]
    }
  }
}

@description('Resource ID of the Function App.')
output functionAppId string = functionApp.id

@description('Name of the Function App.')
output functionAppName string = functionApp.name

@description('Principal ID of the Function App system-assigned identity (used for RBAC).')
output principalId string = functionApp.identity.principalId

@description('Default host name of the Function App.')
output defaultHostName string = functionApp.properties.defaultHostName
