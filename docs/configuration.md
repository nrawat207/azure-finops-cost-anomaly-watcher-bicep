# Configuration

Settings are read from Function app settings. Nested sections use `__` (for example `Scan__IdleVm__LookbackDays`). Options are validated at startup, and an invalid value stops the host with a clear message.

## Application settings

### Scan

| Setting | Default | Validation | Description |
|---|---|---|---|
| `Scan__SubscriptionIds__0`, `__1`, ... | Hosting subscription (set by Bicep) | Valid GUIDs | Subscriptions to scan. Empty means every subscription the identity can read. |
| `Scan__OrphanedDiskMinAgeDays` | 7 | 0 or more | Minimum age of an unattached disk before it is reported. |
| `Scan__ExemptTagName` | `finops-exempt` | Not empty | Tag name that excludes a resource. Any value works. |
| `Scan__EnabledDetectors__0`, ... | All | | Detector names to run. |
| `Scan__IdleVm__LookbackDays` | 7 | 1 to 90 | Metric window for idle VM detection. |
| `Scan__IdleVm__AvgCpuPercentThreshold` | 5 | At or below Max CPU threshold | Average CPU threshold. |
| `Scan__IdleVm__MaxCpuPercentThreshold` | 15 | | Maximum CPU threshold. |
| `Scan__IdleVm__NetworkBytesPerSecThreshold` | 1000 | 0 or more | Network threshold. |
| `Scan__IdleVm__MaxConcurrency` | 8 | 1 to 64 | Parallel metric queries. |
| `Scan__IdleVm__SkipProdTagged` | false | | Skip VMs tagged `environment=prod`. |
| `ScanSchedule` | `0 0 6 * * *` | Six-field NCRONTAB | Timer trigger schedule (UTC). |

### Alerts

| Setting | Default | Validation | Description |
|---|---|---|---|
| `Alerts__TeamsWebhookUrl` | Not set | Absolute HTTPS URL when set | Teams incoming webhook. Stored as a Key Vault reference when Bicep is given `teamsWebhookSecretUri`. Never logged. |
| `Alerts__MinMonthlyCostUsdToAlert` | 5 | | Findings below this estimate are not sent to Teams. |

### Storage

| Setting | Default | Validation | Description |
|---|---|---|---|
| `Storage__AccountName` | Set by Bicep | | Account for JSON and CSV reports. Empty disables report writing. |
| `Storage__ReportsContainer` | `finops-reports` | 3 to 63 characters, lowercase letters, digits, hyphens | Report container. |

### Platform

| Setting | Set by | Description |
|---|---|---|
| `AzureWebJobsStorage__accountName` | Bicep | Identity-based host storage. No connection string. |
| `APPLICATIONINSIGHTS_CONNECTION_STRING` | Bicep | App Insights ingestion. |

## Bicep parameters

Defined in [infra/main.bicep](../infra/main.bicep) and set per environment in `infra/parameters/{dev,uat,prod}.bicepparam`.

| Parameter | Default | Purpose |
|---|---|---|
| `environmentName` | Required | `dev`, `uat` or `prod`. Drives names and tags. |
| `workloadName` | `finops` | Name prefix. |
| `scanSubscriptionIds` | `[]` | Subscriptions to scan. Empty means the hosting subscription. |
| `scanSchedule` | `0 0 6 * * *` | Timer schedule. |
| `alertEmailAddresses` | `[]` | Action group email recipients. |
| `minMonthlyCostUsdToAlert` | 5 | Alert floor. |
| `totalSavingsThresholdUsd` | 500 | Total savings alert threshold. |
| `singleFindingThresholdUsd` | 100 | Single finding alert threshold. |
| `teamsWebhookSecretUri` | `''` | Key Vault secret URI for the Teams webhook. |
| `deployKeyVault` | false | Deploy a vault for the webhook. |
| `deployWorkbook` | true | Deploy the Azure Workbook. |
| `tags` | `{}` | Extra tags. Include `owner` and `costCenter`. |

## Changing settings after deployment

Change the value in the parameter file and redeploy through the pipeline, or edit the app setting directly for a quick test. Direct edits are overwritten on the next deployment.
