using '../main.bicep'

param workloadName = 'finops'
param environmentName = 'dev'
param location = 'eastus2'

// Empty = scan the hosting subscription. List explicit IDs to widen the scan.
param scanSubscriptionIds = []

// Replace with the owner distribution list before deploying.
param alertEmailAddresses = []

// Weekdays at 08:00 UTC for quick feedback during development.
param scanSchedule = '0 0 8 * * 1-5'

param logRetentionInDays = 30
param minMonthlyCostUsdToAlert = 1
param totalSavingsThresholdUsd = 100
param singleFindingThresholdUsd = 25

// Set to the Key Vault secret URI of the Teams webhook when Teams alerts are wanted.
param teamsWebhookSecretUri = ''
param deployKeyVault = false
param deployWorkbook = true

param tags = {
  owner: 'replace-with-owner-team'
  costCenter: 'replace-with-cost-center'
}
