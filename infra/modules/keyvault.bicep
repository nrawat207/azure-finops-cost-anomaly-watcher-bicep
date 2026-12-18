@description('Azure region for the Key Vault.')
param location string

@description('Globally unique Key Vault name (3-24 alphanumerics and hyphens).')
@minLength(3)
@maxLength(24)
param keyVaultName string

@description('Principal ID of the Function App identity, granted read access to secrets.')
param functionPrincipalId string

@description('Resource tags applied to the Key Vault.')
param tags object

// Built-in role: Key Vault Secrets User.
var keyVaultSecretsUserRoleId = '4633458b-17de-408a-b874-0445c86b69e6'

resource keyVault 'Microsoft.KeyVault/vaults@2023-07-01' = {
  name: keyVaultName
  location: location
  tags: tags
  properties: {
    tenantId: subscription().tenantId
    sku: {
      family: 'A'
      name: 'standard'
    }
    enableRbacAuthorization: true
    enableSoftDelete: true
    softDeleteRetentionInDays: 90
    enablePurgeProtection: true
    publicNetworkAccess: 'Enabled'
    networkAcls: {
      defaultAction: 'Allow'
      bypass: 'AzureServices'
    }
  }
}

resource secretsUser 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  name: guid(keyVault.id, functionPrincipalId, keyVaultSecretsUserRoleId)
  scope: keyVault
  properties: {
    principalId: functionPrincipalId
    principalType: 'ServicePrincipal'
    roleDefinitionId: subscriptionResourceId('Microsoft.Authorization/roleDefinitions', keyVaultSecretsUserRoleId)
  }
}

@description('Resource ID of the Key Vault.')
output keyVaultId string = keyVault.id

@description('Vault URI, e.g. https://<name>.vault.azure.net/.')
output vaultUri string = keyVault.properties.vaultUri
