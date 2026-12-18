using '../main.bicep'

param workloadName = 'finops'
param environmentName = 'prod'
param location = 'eastus2'

// Empty = scan the hosting subscription. List explicit IDs to widen the scan.
param scanSubscriptionIds = []

// Replace with the FinOps alert distribution list before deploying.
param alertEmailAddresses = []

// Daily at 02:00 UTC, outside business hours to limit metric query load.
param scanSchedule = '0 0 2 * * *'

param logRetentionInDays = 90
param minMonthlyCostUsdToAlert = 10
param totalSavingsThresholdUsd = 500
param singleFindingThresholdUsd = 100

// Set to the Key Vault secret URI of the Teams webhook when Teams alerts are wanted.
param teamsWebhookSecretUri = ''
param deployKeyVault = true
param deployWorkbook = true

param tags = {
  owner: 'replace-with-owner-team'
  costCenter: 'replace-with-cost-center'
}
