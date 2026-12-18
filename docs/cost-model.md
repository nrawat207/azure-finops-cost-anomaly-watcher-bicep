# Cost model

This page estimates what the watcher itself costs to run. It does not estimate the waste it finds. Figures are not quoted from the Azure price list here, so check them with the [Azure pricing calculator](https://azure.microsoft.com/pricing/calculator/) before budgeting.

## Cost components

| Component | Driver | Notes |
|---|---|---|
| Function app (FC1) | Executions and GB-seconds | Scale to zero. Runs once a day plus manual scans. Usually within the free monthly grant. |
| Storage account (LRS) | Reports and host data | Small: one JSON and one CSV per run. Transactions are few. |
| Log Analytics and App Insights | Ingested GB | One `FinOpsFinding` event per finding plus one summary per run. Small unless there are thousands of findings per day. |
| Scheduled query alerts | Number of rules | Two rules are deployed. |
| Action group | Email messages | Negligible. |
| Azure Monitor metrics | Metric API calls | Idle detector reads metrics for running VMs only. Cost is per query. |
| Azure Retail Prices API | None | Public and free. Cached for 24 hours. |

## Assumptions

- One scan per day at the default `ScanSchedule`, plus occasional dry-run and manual scans.
- Up to a few hundred findings per run in the typical environment. Each finding adds about 1 KB to App Insights ingestion.
- Between 50 and 500 running VMs in scan scope for the idle detector.
- Region is a single Azure region. Costs are in USD, list price, before any negotiated discount.

## Monthly estimate by environment

| Environment | Scan scope | Expected drivers | Estimate |
|---|---|---|---|
| dev | One subscription | Minimal ingestion, daily scan | Usually negligible, within free tiers |
| uat | One or two subscriptions | As dev, plus test runs | Usually negligible |
| prod | Production subscriptions | Log Analytics ingestion grows with findings | Validate with the pricing calculator using the drivers above |

## Recomputing

1. Enter the Function app on Flex Consumption with the expected execution count.
2. Enter the storage account as LRS with the expected transactions.
3. Enter Log Analytics pay-as-you-go with the expected GB per month.
4. Add the alert rules and action group.

## Keeping costs down

- Restrict `ScanSchedule` to once a day. Hourly scans add little value for slow-moving waste.
- Use `Scan__SubscriptionIds` to limit scope in dev and uat.
- Raise `Alerts__MinMonthlyCostUsdToAlert` to reduce noisy ingestion.
