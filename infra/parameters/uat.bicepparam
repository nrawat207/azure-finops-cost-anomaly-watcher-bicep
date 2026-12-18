using '../main.bicep'

param workloadName = 'finops'
param environmentName = 'uat'
param location = 'eastus2'

// Empty = scan the hosting subscription. List explicit IDs to widen the scan.
param scanSubscriptionIds = []

// Replace with the UAT alert distribution list before deploying.
param alertEmailAddresses = []

// Daily at 06:00 UTC.
param scanSchedule = '0 0 6 * * *'

param logRetentionInDays = 60
param minMonthlyCostUsdToAlert = 5
param totalSavingsThresholdUsd = 250
param singleFindingThresholdUsd = 50

// Set to the Key Vault secret URI of the Teams webhook when Teams alerts are wanted.
param teamsWebhookSecretUri = ''
param deployKeyVault = true
param deployWorkbook = true

param tags = {
  owner: 'replace-with-owner-team'
  costCenter: 'replace-with-cost-center'
}
