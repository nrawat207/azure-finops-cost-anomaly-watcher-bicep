# Azure FinOps Cost Anomaly Watcher (Bicep)

![.NET 10](https://img.shields.io/badge/.NET-10.0-512BD4)
![IaC](https://img.shields.io/badge/IaC-Bicep-0078D4)
![CI/CD](https://img.shields.io/badge/CI%2FCD-Azure%20DevOps-0078D7)
![Security](https://img.shields.io/badge/Security-Managed%20Identity-success)
![FinOps](https://img.shields.io/badge/FinOps-Waste%20Detection-orange)

> **Executive Summary:** Unattached disks, orphaned public IPs and idle VMs keep billing after projects end, and nobody is told. This Bicep accelerator deploys an Azure Function that scans Azure Resource Graph and Azure Monitor daily, estimates the monthly waste in USD for each finding, and alerts the owning team by email or Teams. It is read-only: it reports waste and never deletes anything.

---

## 1. Business Problem & Use Cases
- **The Challenge:** Orphaned managed disks, unassociated public IPs, stopped-but-not-deallocated VMs and idle VMs keep billing after projects end. Manual portal audits are infrequent, inconsistent, and rarely reach the people who own the spend.
- **Ideal For:** Platform/Cloud Center of Excellence teams, FinOps practitioners, MSPs managing many subscriptions, and mid-market enterprises with growing Azure estates.
- **Key Outcomes:**
  - **Proactive Waste Alerts:** Daily scans with a USD-estimated monthly leak per finding.
  - **Zero Hardcoded Secrets:** Managed Identity only; read-only RBAC (`Reader`, `Monitoring Reader`).
  - **Repeatable Environments:** Dev/UAT/Prod through parameterized Bicep and Azure DevOps approvals.
  - **Safe by Design:** The watcher only reports; it never deletes. Opt out per resource with the `finops-exempt` tag.

## 2. Solution Architecture

```mermaid
flowchart LR
    T([Timer: daily CRON]) --> FN
    U([Manual: GET /api/scan]) --> FN
    FN[Azure Function<br/>Flex Consumption .NET 10] -->|Managed Identity| ARG[Azure Resource Graph]
    FN -->|Managed Identity| MET[Azure Monitor Metrics]
    FN -->|Public API| PRICE[Azure Retail Prices API]
    FN -->|JSON / CSV| BLOB[(Blob: finops-reports)]
    FN -->|Custom events| AI[Application Insights]
    AI --> ALERT[Scheduled Query Alert]
    ALERT --> AG[Action Group: Email]
    FN -.->|Optional Adaptive Card| TEAMS[Microsoft Teams]
    KV[Key Vault: optional] -.->|Webhook secret| FN
```

### Architecture Decision Highlights
- **Compute:** Flex Consumption scales to zero, so you pay only while a scan runs.
- **Discovery:** Azure Resource Graph scans many subscriptions in a few queries instead of thousands of ARM calls.
- **Identity:** The Function's system-assigned identity gets read-only roles at the scanned subscriptions; storage uses identity-based access with shared keys disabled.
- **Alerting:** Findings become App Insights custom events, so the same data drives alerts, workbooks, and dashboards.

## 3. Estimated Monthly Azure Cost (FinOps)

The watcher's own running cost is small because the Function uses Flex Consumption (scale to zero) and one scan per day. This repo does not publish dollar figures for it: they depend on region, retention and scan frequency. Use the [Azure Pricing Calculator](https://azure.microsoft.com/pricing/calculator/) with the resources the Bicep deploys, and see [`docs/cost-model.md`](docs/cost-model.md).

| Environment | Main levers | Cost optimisation lever |
| :--- | :--- | :--- |
| **Dev / Sandbox** | Weekday scan (`dev.bicepparam`), 30-day retention | Keep the schedule weekday-only |
| **UAT** | Alert email group, 30-day retention | Tune `minMonthlyCostUsdToAlert` to cut noise |
| **Production** | 90-day retention, optional Key Vault and Workbook | Set the Log Analytics daily cap; tune the scan schedule |

Each finding's waste estimate is a list-price estimate from the Azure Retail Prices API, with a bundled fallback table. Treat it as an estimate, not a bill.

## 4. Quickstart Deployment

### Prerequisites
- Azure subscription where you hold `Contributor` and `User Access Administrator` (the template assigns roles)
- [Azure CLI](https://learn.microsoft.com/cli/azure/install-azure-cli) with Bicep, [PowerShell 7](https://learn.microsoft.com/powershell/scripting/install/installing-powershell), [.NET 10 SDK](https://dotnet.microsoft.com/download), [Azure Functions Core Tools v4](https://learn.microsoft.com/azure/azure-functions/functions-run-local)

### Provision and publish
```powershell
git clone https://github.com/<your-username>/azure-finops-cost-anomaly-watcher-bicep.git
cd azure-finops-cost-anomaly-watcher-bicep
az login
# What-if only (default)
./scripts/deploy-local.ps1 -Environment dev -ResourceGroup rg-finops-dev -Location eastus2
# Create the resources
./scripts/deploy-local.ps1 -Environment dev -ResourceGroup rg-finops-dev -Location eastus2 -Deploy
# Publish the Function code
cd src/FinOpsWatcher.Function
func azure functionapp publish <functionAppName output>
```

Before deploying, edit `infra/parameters/dev.bicepparam` to set `alertEmailAddresses` and, if you use one, `scanSubscriptionIds`. An empty `scanSubscriptionIds` scans only the subscription that hosts the Function App.

> `azure.yaml` describes the Function and infrastructure for `azd`, but this repo does not wire `azd` parameters, so `azd up` is not the supported path yet. Use the script above.

### Verify the deployment
```powershell
$rg   = 'rg-finops-dev'
$func = az functionapp list -g $rg --query "[0].name" -o tsv
$key  = az functionapp function keys list -g $rg -n $func --function-name ManualScanHttp --query default -o tsv
curl "https://$func.azurewebsites.net/api/scan?dryRun=true&code=$key"
```

`dryRun=true` runs the full scan without publishing or writing reports.

## 5. CI/CD with Azure DevOps (Step by Step)
1. **Import** this repo into an Azure DevOps project (Repos → Import) or connect the GitHub repo.
2. **Bootstrap** the identity and service connection prerequisites:
   ```powershell
   ./scripts/bootstrap-devops.ps1 -SubscriptionId <subscription-guid> -AdoOrganization <org-name> -AdoOrganizationId <org-guid> -AdoProject <project-name>
   ```
   It creates the resource groups, an Entra app with a federated credential, and prints the values for the service connection.
3. **Create the service connection** `sc-finops-watcher`: Project Settings → Service connections → *Azure Resource Manager* → *Workload identity federation (manual)*. Paste the values the script printed.
4. **Create Environments** `finops-watcher-dev`, `finops-watcher-uat`, `finops-watcher-prod`. Add **Approvals and checks** on UAT and Prod.
5. **Create variable groups** `finops-watcher-dev`, `finops-watcher-uat`, `finops-watcher-prod` with the pipeline variables `resourceGroupName`, `location`, `functionAppName` and `functionAppHostName`. The last two come from the deployment outputs `functionAppName` and `functionAppHostName`.
6. **Create pipelines** from `.azuredevops/ci.yml` (PR validation) and `.azuredevops/cd.yml` (Dev → UAT → Prod).
7. **Run `cd.yml`.** Each environment stage runs a what-if, deploys the infrastructure, publishes the Function, and runs a smoke test against `/api/scan?dryRun=true`.

Full click-by-click guide: [`docs/azure-devops-setup.md`](docs/azure-devops-setup.md).

## 6. Configuration

Infrastructure is configured through the Bicep parameters in `infra/parameters/<env>.bicepparam`. The Function reads the app settings that Bicep writes.

| Bicep parameter | Default | Description |
| :--- | :--- | :--- |
| `scanSchedule` | `0 0 6 * * *` | NCRONTAB expression for the daily scan (app setting `ScanSchedule`) |
| `scanSubscriptionIds` | `[]` (deployment subscription) | Subscriptions the scan reads (app settings `Scan__SubscriptionIds__<n>`) |
| `alertEmailAddresses` | `[]` | Action group email receivers |
| `minMonthlyCostUsdToAlert` | `5` | Minimum estimated monthly USD for a finding to be included in Teams alerts (`Alerts__MinMonthlyCostUsdToAlert`) |
| `teamsWebhookSecretUri` | empty | Key Vault secret URI for the Teams webhook (`Alerts__TeamsWebhookUrl`) |
| `logRetentionInDays` | `30` | Log Analytics and App Insights retention |
| `totalSavingsThresholdUsd` / `singleFindingThresholdUsd` | `500` / `100` | Alert thresholds |

Further scan options are set in app settings and documented in [`docs/configuration.md`](docs/configuration.md):

| App setting | Default | Description |
| :--- | :--- | :--- |
| `Scan__OrphanedDiskMinAgeDays` | `7` | Ignore recently detached disks |
| `Scan__IdleVm__LookbackDays` | `7` | Metrics window for idle VM detection |
| `Scan__IdleVm__AvgCpuPercentThreshold` | `5` | Average CPU below this is "idle" |
| `Scan__IdleVm__MaxCpuPercentThreshold` | `15` | Peak CPU must also stay below this |
| `Scan__ExemptTagName` | `finops-exempt` | Resources with this tag (any value) are never reported |

Exempt a resource by adding the tag `finops-exempt` to it.

If you use a Key Vault for the Teams webhook, the Function identity still needs the `Key Vault Secrets User` role on that vault. The template does not assign it for an external vault.

## 7. What It Detects

| Category | Signal | Source |
| :--- | :--- | :--- |
| Orphaned disks | `diskState = Unattached`, no `managedBy`, age ≥ threshold | Azure Resource Graph |
| Orphaned public IPs | No IP configuration or NAT gateway | Azure Resource Graph |
| Orphaned NICs | Not attached to a VM or private endpoint | Azure Resource Graph |
| Stopped, not deallocated VMs | `PowerState/stopped` (still billing compute) | Azure Resource Graph |
| Idle VMs | Low avg and max CPU plus network over lookback | Azure Monitor Metrics |

Cost figures are estimates from the Azure Retail Prices API with a bundled fallback table.

### Sample output
`GET /api/scan?dryRun=true` returns a `ScanResult`. Enum values such as `category` are serialized as numbers (the enum ordinal), with `0` for `OrphanedDisk`. Abbreviated example:
```json
{
  "runId": "5f1c0a2e",
  "subscriptionsScanned": 1,
  "totalEstimatedMonthlySavingsUsd": 73.37,
  "findings": [
    {
      "id": "/subscriptions/.../disks/disk-sql-old-01",
      "name": "disk-sql-old-01",
      "resourceType": "Microsoft.Compute/disks",
      "category": 0,
      "skuOrSize": "Premium_LRS",
      "sizeGb": 512,
      "ageDays": 94,
      "estimatedMonthlyCostUsd": 73.37,
      "confidence": 2,
      "costSource": "RetailApi",
      "recommendation": "Snapshot, then delete after owner confirmation"
    }
  ],
  "errors": []
}
```

Reports are written to the `finops-reports` blob container as JSON and CSV. Teams alerts include only findings at or above `minMonthlyCostUsdToAlert` with confidence above Low.

## 8. Security
- System-assigned Managed Identity; no keys, passwords, or connection strings in code.
- Least privilege: `Reader` and `Monitoring Reader` at scan scope only. **Read-only: never deletes.**
- Storage: shared-key access disabled, no public blob access, TLS 1.2+.
- Function HTTP endpoint protected by function key; HTTPS only; FTPS disabled.
- Optional Key Vault for the Teams webhook secret.

## 9. Repository Structure
```text
├── azure.yaml                    # azd service and infra definition
├── infra/                        # Bicep: main.bicep, modules/, parameters/{dev,uat,prod}.bicepparam
├── src/FinOpsWatcher.Function/   # Function app: Detectors/, Services/, Queries/*.kql, Functions/, Publishing/
├── tests/                        # Unit tests (FinOpsWatcher.Tests) and infra/validate-bicep.ps1
├── .azuredevops/                 # ci.yml, cd.yml and templates/
├── .github/                      # Copilot instructions, agent, prompts, skills
├── scripts/                      # deploy-local, bootstrap-devops, check-coverage
└── docs/                         # Architecture, runbook, security, cost model, ADRs
```

## 10. Troubleshooting

| Symptom | Likely Cause | Fix |
| :--- | :--- | :--- |
| Scan returns no findings and `errors` is not empty | Identity lacks `Reader` on the subscription | Check the role assignments created by the deployment for each scanned subscription |
| `Scan:SubscriptionIds contains an invalid subscription id` on startup | Value is not a GUID | Correct `scanSubscriptionIds` and redeploy |
| No idle VMs found | Lookback too short or metrics missing | Increase `Scan__IdleVm__LookbackDays`; check the VM has platform metrics |
| No alert email | Action group email not confirmed | Confirm the receiver email and check alert rule state |
| `func azure functionapp publish` fails | Core Tools not logged in, or wrong app name | Run `az login`, then use the `functionAppName` output |

## 11. Roadmap
Approval-gated auto-remediation, snapshot-before-delete, tag-based owner routing, management-group scale, unused App Service plans and idle SQL detectors.

---

## Need Help Implementing This in Production?
Built and maintained by **Narendra Rawat**, Senior .NET, Azure & Agentic AI Architect (15+ years experience).
- **Architecture Audits & Custom Implementations:** [LinkedIn Profile URL] | [Portfolio / Booking Link]
- **Video Walkthroughs:** [YouTube Channel Link]
