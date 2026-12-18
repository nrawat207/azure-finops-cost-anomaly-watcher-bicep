targetScope = 'resourceGroup'

@description('Short workload name used in resource names (lowercase letters and digits, 3 to 12 characters).')
@minLength(3)
@maxLength(12)
param workloadName string = 'finops'

@description('Deployment environment. Drives naming, retention and schedule defaults in the parameter files.')
@allowed([
  'dev'
  'uat'
  'prod'
])
param environmentName string

@description('Azure region for all resources. Defaults to the resource group location.')
param location string = resourceGroup().location

@description('Subscription IDs the scan reads. Empty means the subscription that hosts the Function App.')
param scanSubscriptionIds array = []

@description('Email addresses notified by the alert action group. Leave empty to create the action group without receivers.')
param alertEmailAddresses array = []

@description('NCRONTAB expression (six fields, seconds first) for the daily scan timer, e.g. "0 0 6 * * *".')
param scanSchedule string = '0 0 6 * * *'

@description('Log Analytics and Application Insights retention in days.')
@minValue(30)
@maxValue(730)
param logRetentionInDays int = 30

@description('Minimum estimated monthly USD saving for a finding to be included in Teams alerts.')
@minValue(0)
param minMonthlyCostUsdToAlert int = 5

@description('Full URI of a Key Vault secret holding the Teams incoming webhook, e.g. https://<vault>.vault.azure.net/secrets/teams-webhook. Empty disables Teams alerts.')
param teamsWebhookSecretUri string = ''

@description('Deploy a Key Vault in this resource group and grant the Function identity read access to its secrets.')
param deployKeyVault bool = false

@description('Deploy the Azure Workbook that charts waste by category, subscription and trend.')
param deployWorkbook bool = true

@description('Resource tags. Include owner and costCenter; workload, env and managedBy are added automatically.')
param tags object = {}

@description('Total estimated savings in USD that trigger the total-savings alert.')
param totalSavingsThresholdUsd int = 500

@description('Estimated monthly USD for one finding that triggers the single-finding alert.')
param singleFindingThresholdUsd int = 100

var resourceToken = toLower(uniqueString(subscription().id, resourceGroup().id, workloadName, environmentName))
var namePrefix = '${workloadName}-${environmentName}-${resourceToken}'
var allTags = union(tags, {
  workload: workloadName
  env: environmentName
  managedBy: 'bicep'
})

// An empty list means "scan the hosting subscription", so the explicit list is used everywhere below.
var effectiveSubscriptionIds = empty(scanSubscriptionIds) ? [subscription().subscriptionId] : scanSubscriptionIds

// Scan__SubscriptionIds is a list; .NET binds it from indexed keys (Scan__SubscriptionIds__0, ...).
var scanSubscriptionSettings = toObject(
  range(0, length(effectiveSubscriptionIds)),
  i => 'Scan__SubscriptionIds__${i}',
  i => effectiveSubscriptionIds[i]
)

var teamsSettings = empty(teamsWebhookSecretUri)
  ? {}
  : {
      Alerts__TeamsWebhookUrl: '@Microsoft.KeyVault(SecretUri=${teamsWebhookSecretUri})'
    }

var workloadAppSettings = union(
  scanSubscriptionSettings,
  teamsSettings,
  {
    ScanSchedule: scanSchedule
    Alerts__MinMonthlyCostUsdToAlert: string(minMonthlyCostUsdToAlert)
    Storage__AccountName: storage.outputs.storageAccountName
    Storage__ReportsContainer: storage.outputs.reportsContainer
  }
)

module monitoring 'modules/monitoring.bicep' = {
  name: 'monitoring-${environmentName}'
  params: {
    location: location
    namePrefix: namePrefix
    retentionInDays: logRetentionInDays
    tags: allTags
  }
}

module storage 'modules/storage.bicep' = {
  name: 'storage-${environmentName}'
  params: {
    location: location
    storageAccountName: 'st${resourceToken}'
    tags: allTags
  }
}

module functionApp 'modules/function-app.bicep' = {
  name: 'function-app-${environmentName}'
  params: {
    location: location
    functionAppName: 'func-${namePrefix}'
    planName: 'plan-${namePrefix}'
    deploymentBlobEndpoint: storage.outputs.blobEndpoint
    deploymentContainerName: storage.outputs.deploymentContainer
    storageAccountName: storage.outputs.storageAccountName
    appInsightsConnectionString: monitoring.outputs.appInsightsConnectionString
    workloadAppSettings: workloadAppSettings
    tags: allTags
  }
}

module rbacStorage 'modules/rbac-storage.bicep' = {
  name: 'rbac-storage-${environmentName}'
  params: {
    storageAccountName: storage.outputs.storageAccountName
    principalId: functionApp.outputs.principalId
  }
}

// Reader and Monitoring Reader are granted at each scanned subscription scope.
module rbacSubscription 'modules/rbac-subscription.bicep' = [for subscriptionId in effectiveSubscriptionIds: {
  name: 'rbac-sub-${uniqueString(subscriptionId, environmentName)}'
  scope: subscription(subscriptionId)
  params: {
    principalId: functionApp.outputs.principalId
  }
}]

module keyVault 'modules/keyvault.bicep' = if (deployKeyVault) {
  name: 'keyvault-${environmentName}'
  params: {
    location: location
    keyVaultName: 'kv${resourceToken}'
    functionPrincipalId: functionApp.outputs.principalId
    tags: allTags
  }
}

module alerts 'modules/alerts.bicep' = {
  name: 'alerts-${environmentName}'
  params: {
    location: location
    namePrefix: namePrefix
    appInsightsId: monitoring.outputs.appInsightsId
    alertEmailAddresses: alertEmailAddresses
    totalSavingsThresholdUsd: totalSavingsThresholdUsd
    singleFindingThresholdUsd: singleFindingThresholdUsd
    tags: allTags
  }
}

module workbook 'modules/workbook.bicep' = if (deployWorkbook) {
  name: 'workbook-${environmentName}'
  params: {
    location: location
    appInsightsId: monitoring.outputs.appInsightsId
    tags: allTags
  }
}

@description('Name of the Function App.')
output functionAppName string = functionApp.outputs.functionAppName

@description('Default host name of the Function App. Manual scan: https://<host>/api/scan.')
output functionAppHostName string = functionApp.outputs.defaultHostName

@description('Name of the storage account that holds reports and the deployment package.')
output storageAccountName string = storage.outputs.storageAccountName

@description('Resource ID of the Application Insights component.')
output appInsightsId string = monitoring.outputs.appInsightsId

@description('Resource ID of the alert action group.')
output actionGroupId string = alerts.outputs.actionGroupId
