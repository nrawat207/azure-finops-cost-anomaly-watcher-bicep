---
name: bicep-module-standards
description: Standards and snippets for modular Bicep (Flex Consumption function, RBAC, alerts). Use when authoring anything under infra/.
---
# Bicep standards
- Naming: `var resourceToken = toLower(uniqueString(subscription().id, resourceGroup().id, workloadName, environmentName))`; names like `func-${workloadName}-${environmentName}-${resourceToken}`; storage `st${take(resourceToken,20)}`.
- Tags param merged with `managedBy: 'bicep'`; apply to every resource.
- No secrets in params/outputs; use `@secure()` only when unavoidable; prefer Key Vault references.
- Subscription-scope RBAC pattern:
```bicep
// main.bicep (resourceGroup scope)
module readerRbac 'modules/rbac-subscription.bicep' = [for subId in scanSubscriptionIds: {
  name: 'rbac-${take(subId,8)}'
  scope: subscription(subId)
  params: { principalId: functionApp.outputs.principalId }
}]
```
```bicep
// modules/rbac-subscription.bicep
targetScope = 'subscription'
param principalId string
var reader = 'acdd72a7-3385-48ef-bd42-f606fba81ae7'
var monitoringReader = '43d0d8ad-25c7-4714-9337-8ba259a9fe05'
resource r1 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  name: guid(subscription().id, principalId, reader)
  properties: { principalId: principalId, principalType: 'ServicePrincipal'
    roleDefinitionId: subscriptionResourceId('Microsoft.Authorization/roleDefinitions', reader) }
}
resource r2 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  name: guid(subscription().id, principalId, monitoringReader)
  properties: { principalId: principalId, principalType: 'ServicePrincipal'
    roleDefinitionId: subscriptionResourceId('Microsoft.Authorization/roleDefinitions', monitoringReader) }
}
```
- Flex Consumption: `Microsoft.Web/serverfarms` sku `FC1`/`FlexConsumption`, `kind: 'functionapp'`, `reserved: true`; site `kind: 'functionapp,linux'` with `functionAppConfig { deployment.storage { type 'blobContainer', value, authentication { type 'SystemAssignedIdentity' } }, scaleAndConcurrency { maximumInstanceCount: 40, instanceMemoryMB: 2048 }, runtime { name 'dotnet-isolated', version '10.0' } }`. Look up the current API version and supported runtime on Microsoft Learn before finalizing; use identity-based `AzureWebJobsStorage__accountName`.
- Storage roles for the Function identity: Blob Data Owner `b7e6dc6d-f1e8-4753-8033-0f276bb0955b`, Queue Data Contributor `974c5e8b-45b9-4653-ba55-5f855dd0fb88`, Table Data Contributor `0a9a7e1f-b9d0-4cc4-a60d-0319b160aaa3`.
- App Insights: workspace-based; connection string in app settings (not a secret).
- Always run `az bicep lint`; fix all warnings.
