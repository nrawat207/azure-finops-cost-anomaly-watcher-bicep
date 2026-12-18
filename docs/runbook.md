# Operations runbook

This runbook covers day-two operation of the FinOps Cost Anomaly Watcher: checking health, tuning thresholds, responding to alerts, troubleshooting scans, and rotating secrets.

## 1. Health checks

| Check | How | Healthy result |
|---|---|---|
| Timer ran | App Insights: `traces \| where message has "scan" \| order by timestamp desc` | A scan run every day at the configured `scanSchedule` (default 06:00 UTC) |
| Last scan summary | App Insights custom event `FinOpsScanSummary` | `errors` = 0 or only expected per-subscription failures |
| Reports written | Storage account, container `finops-reports`, path `yyyy/MM/dd/scan-{runId}.json` | One JSON and one CSV per run |
| Function responding | `GET https://<app>.azurewebsites.net/api/scan?dryRun=true` with the function key | HTTP 200 with a summary body |

Ad-hoc query for findings by day:

```kusto
customEvents
| where name == "FinOpsFinding"
| summarize findings = count(), monthlyUsd = sum(todouble(customDimensions.MonthlyCostUsd)) by bin(timestamp, 1d)
| order by timestamp desc
```

Numeric properties are stored as invariant strings, so cast them with `todouble()`.

## 2. Triggering a scan manually

Use the HTTP trigger for an on-demand run. Dry-run mode runs detection and cost estimation but skips alerts and report writes.

```powershell
$key = az functionapp function keys list -g <rg> -n <app> --function-name ManualScanHttp --query default -o tsv
Invoke-RestMethod -Method Get -Uri "https://<app>.azurewebsites.net/api/scan?dryRun=true" -Headers @{ "x-functions-key" = $key }
```

Remove `dryRun=true` to run in full mode and send alerts.

## 3. Tuning thresholds

Settings are documented in [configuration.md](./configuration.md). Change them through the Bicep parameter file for the environment, then redeploy. Avoid editing app settings in the portal, because the next deployment overwrites them.

| Symptom | Setting to change | Notes |
|---|---|---|
| Too many low-value alerts | `minMonthlyCostUsdToAlert` (raise from 5) | Filters the Teams card only; findings are still reported and the scheduled-query alert still uses the savings thresholds |
| Idle VM false positives | `Scan:IdleVm:*` thresholds (CPU average, CPU max, network) | Lower the CPU average or network threshold to be stricter |
| Want a detector off | `Scan:EnabledDetectors` | List of detector names; an empty list runs all detectors |
| Too few results | Check exemptions and subscription list | See section 5 |

Before tuning idle VM thresholds, review the `Confidence` value on recent `FinOpsFinding` events. Low confidence findings are never alerted, so a lot of Low results usually means the VM has short or missing metric history.

## 4. Responding to alerts

The scheduled-query alert fires when the saving thresholds are exceeded (`totalSavingsThresholdUsd`, default 500 USD, or `singleFindingThresholdUsd`, default 100 USD). For each alert:

1. Open the latest JSON report for the run ID in the alert.
2. Sort by `MonthlyCostUsd` descending. Check the resource's owner tag and the resource group.
3. Confirm the waste is real. For idle VMs, check the metric chart and any scheduled jobs that run out of hours.
4. Take action with the owner: deallocate or resize the VM, delete the disk or IP after you confirm it is unneeded, or tag the resource `finops-exempt` if it is intentionally kept.

The watcher never deletes or changes resources. All remediation is manual.

## 5. Troubleshooting

### Empty results

| Cause | Check | Fix |
|---|---|---|
| No subscriptions configured | `Scan__SubscriptionIds__0` app setting is missing | Set `subscriptionIds` in the parameter file and redeploy |
| Resources tagged `finops-exempt` | ARG query for that tag | Remove the tag if it should not be exempt |
| Scan Identity lacks Reader | Function identity in the Azure portal, scope role assignments | Re-run the infrastructure deployment so RBAC is applied |

### 403 Forbidden from Azure Resource Graph or Monitor

The managed identity is missing a role at the scan scope. It needs **Reader** and **Monitoring Reader** on each subscription. RBAC can take up to 10 minutes to propagate after assignment. Retry after the wait.

### 429 Too Many Requests

The Azure SDKs retry 429 and 503 responses with back-off. If 429 errors persist, reduce the scan frequency or split the subscription list across environments. Check `FinOpsScanSummary` for per-subscription errors.

### Pricing values look wrong

The Retail Prices API is cached for 24 hours. If the API is unreachable, the watcher falls back to the bundled `pricing-fallback.json`. These values are approximate. Check the scan logs for pricing fallback messages. Update the fallback file when prices change, and record the change in the release notes.

### Function fails to start

Options validation runs on start, so a bad setting stops the host. Check the startup exception in App Insights. Common causes are a non-GUID subscription ID or a missing required value.

## 6. Rotating secrets

### Teams webhook

1. Create a new incoming webhook in the Teams channel.
2. Write the new URL to the Key Vault secret used by the deployment. Use a new version of the same secret so the Key Vault reference keeps working.
3. Restart the function app so it picks up the new Key Vault secret version.
4. Delete the old webhook in Teams.

### Function key

The HTTP trigger uses a function key. To rotate it:

```powershell
az functionapp keys set -g <rg> -n <app> --key-type functionKeys --key-name default
```

Update any caller that uses the key, then confirm the old key no longer works.

## 7. Routine maintenance

- Review `Directory.Packages.props` and Dependabot pull requests each month.
- Review the fallback price table each quarter.
- Run `scripts/deploy-local.ps1 -WhatIf` after each Bicep change to see the planned resource changes.
- Rotate the function key and the webhook at least every 90 days.
