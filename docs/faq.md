# Frequently asked questions

**Does the watcher delete or change my resources?**
No. It reads resource metadata through Azure Resource Graph and metrics through Azure Monitor, then reports findings. It has Reader and Monitoring Reader roles only.

**Which resources does it check?**
Unattached managed disks, public IP addresses and network interfaces with no attached resource, VMs stopped but not deallocated, and idle VMs. See [detectors.md](./detectors.md).

**How is the monthly cost calculated?**
Each finding is priced using the Azure Retail Prices API, which returns public list prices in USD. If the API is unavailable, the bundled fallback table is used. Prices are list prices and do not include negotiated discounts, reservations, or savings plans. See [cost-model.md](./cost-model.md).

**Why does a Windows VM show a lower cost than expected?**
The idle VM estimate currently assumes a Linux VM. Windows licence costs are not included, so Windows VMs are underpriced. See [ADR 0008](./adr/0008-cost-alerting-reporting.md).

**How do I stop a resource from being reported?**
Add the tag `finops-exempt` with any value. Exempt resources are dropped before pricing and never appear in reports or alerts.

**Why was a finding marked Low confidence?**
For idle VMs, Low confidence means the metric data covers less than 80% of the lookback window. Low findings are reported but never alerted. Rules are in [detectors.md](./detectors.md#idle-vm).

**Can I run it without sending alerts?**
Yes. Call `GET /api/scan?dryRun=true`. Detection and pricing run, but alerts and report writes are skipped. See the [runbook](./runbook.md#2-triggering-a-scan-manually).

**Does it work across many subscriptions?**
Yes. Subscriptions are configured as a list of GUIDs. Each subscription is isolated, so a failure in one does not stop the others. For large estates, see the scale item in the [roadmap](./roadmap.md).

**Does it use secrets?**
No connection strings or keys are stored. The function uses its system-assigned managed identity. The only secret is the optional Teams webhook, which is held in Key Vault. See [security.md](./security.md).

**Where are the reports stored?**
In the `finops-reports` blob container, at `yyyy/MM/dd/scan-{runId}.json` and `.csv`. Storage uses identity-based access with shared keys disabled.

**Which Azure regions and plans are supported?**
The function runs on Flex Consumption (FC1). Choose a region where FC1 and .NET 10 are available. If .NET 10 is not available, the fallback is .NET 8 LTS, recorded in [ADR 0003](./adr/0003-function-host-and-manual-trigger.md).

**How much does the watcher itself cost?**
It is designed to cost very little: a Flex Consumption function that scales to zero, a small storage account, and Application Insights ingestion. Estimate your own cost with the Azure pricing calculator. See [cost-model.md](./cost-model.md).

**How do I deploy it?**
Run the Azure DevOps pipelines in `.azuredevops/`, or use `scripts/deploy-local.ps1` for a single environment. Setup steps are in [azure-devops-setup.md](./azure-devops-setup.md).
