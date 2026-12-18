---
mode: 'agent'
description: 'Step 6 — Modular Bicep infrastructure, RBAC, parameters per environment.'
---
Load skill `.github/skills/bicep-module-standards/SKILL.md`. Create under `infra/`:
- `main.bicep` (targetScope `resourceGroup`) with params: `workloadName`, `environmentName` (dev|uat|prod), `location`, `scanSubscriptionIds` (array; default current), `alertEmailAddresses` (array), `scanSchedule`, `teamsWebhookSecretUri` (optional), `tags`.
- `modules/monitoring.bicep` (Log Analytics + workspace-based App Insights, retention param).
- `modules/storage.bicep` (StorageV2, no shared key, no public blob, TLS1.2, containers `finops-reports` and function deployment container `app-package`).
- `modules/function-app.bicep` (Flex Consumption plan FC1 + Function App, system-assigned identity, `functionAppConfig` with blob deployment storage via managed identity, app settings from params, HTTPS only, minTls 1.2, ftps disabled).
- `modules/rbac-storage.bicep` (Storage Blob Data Owner/Contributor, Queue/Table as required by Functions host).
- `modules/rbac-subscription.bicep` (`targetScope = 'subscription'`; assigns **Reader** and **Monitoring Reader** to the Function identity for each scanned subscription; loops over `scanSubscriptionIds`). Invoke it from `main.bicep` via `scope: subscription(id)`.
- `modules/alerts.bicep` (Action Group with email receivers; `scheduledQueryRules` on App Insights/Log Analytics firing when `FinOpsScanSummary` total savings >= threshold; optional per-category alert).
- `modules/keyvault.bicep` (optional, RBAC mode, `deployKeyVault` bool) for Teams webhook secret + Key Vault reference.
- `modules/workbook.bicep` (optional) — Azure Workbook showing waste by category/subscription/trend using the custom events.
- `parameters/dev|uat|prod.bicepparam` with realistic values (dev: 30-day retention, prod: 90-day, different schedules).
- `main.json` is NOT committed; generated in CI for the Deploy-to-Azure button.
Validate: `az bicep build/lint` for all files and param files; add `scripts/deploy-local.ps1` + `.sh` wrapping `az deployment group what-if/create`.
