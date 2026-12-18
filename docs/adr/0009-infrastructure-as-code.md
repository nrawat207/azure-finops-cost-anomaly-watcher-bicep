# ADR 0009: Infrastructure as code layout, RBAC scope and alerting

## Status
Accepted

## Context
Step 06 deploys the Function App, its storage, monitoring, optional Key Vault, alerts and workbook. The template must work for dev, uat and prod, and must not contain subscription IDs, tenant IDs or secrets.

## Decision
- `infra/main.bicep` is deployed at resource-group scope. Each module covers one concern: `monitoring`, `storage`, `function-app`, `rbac-storage`, `rbac-subscription`, `keyvault`, `alerts` and `workbook`.
- Hosting is Flex Consumption (FC1). The runtime is `dotnet-isolated` `10.0`. Learn lists this as supported on FC1, so no .NET 8 fallback is needed.
- Storage uses identity-based access only: `allowSharedKeyAccess` is false, public blob access is disabled, and TLS 1.2 is required. The Function identity gets Blob Data Owner, Queue Data Contributor and Table Data Contributor on the storage account. The `AzureWebJobsStorage__accountName` setting selects identity-based storage.
- `rbac-subscription.bicep` is a subscription-scope module. `main.bicep` calls it once for each entry in `scanSubscriptionIds` with `scope: subscription(id)`. The Function identity gets Reader and Monitoring Reader. When the list is empty, the hosting subscription is scanned. Role assignments are never made at tenant or management-group scope.
- Key Vault is optional (`deployKeyVault`). It uses RBAC mode, purge protection and soft delete. The Function identity gets Key Vault Secrets User. The Teams webhook is read through a Key Vault reference. If an external vault is used, the operator must grant the role manually.
- Alerts are two scheduled query rules, both reading the App Insights custom events from ADR 0008: total savings from `FinOpsScanSummary`, and single findings from `FinOpsFinding`. Both use hourly evaluation, a 6-hour window and a 12-hour mute. Email goes through one action group.
- Environment differences are set in `infra/parameters/{dev,uat,prod}.bicepparam`. Dev skips Key Vault and the workbook and runs on weekdays. UAT and prod enable Key Vault.
- `scripts/deploy-local.ps1` and `scripts/deploy-local.sh` run what-if by default and deploy only with `-Deploy` or `--deploy`.

## Consequences
- The storage account allows network access from all networks (`defaultAction: Allow`), because Flex needs to reach it without private endpoints. Add private endpoints in a hardened environment.
- `scheduledQueryRules` uses API `2023-03-15-preview`, the only version that exposes the properties needed here. Bicep lint passes with no findings.
- Bicep builds with `az bicep 0.46.1`. Runtime values such as `dotnet-isolated` `10.0` are not checked by the compiler and were confirmed against Learn instead.
- The `owner` and `costCenter` tags in the parameter files are placeholders and must be set per deployment.
