# Security

## Identity

- The Function app uses a **system-assigned managed identity**. There are no client secrets, certificates, or connection strings with keys ([ADR 0002](./adr/0002-managed-identity-credential.md)).
- Storage is accessed through identity (`AzureWebJobsStorage__accountName`). Shared-key access is disabled on the account.
- The CI/CD service connection uses workload identity federation, so no secret is stored in Azure DevOps ([azure-devops-setup.md](./azure-devops-setup.md)).

## RBAC

Least privilege. Roles are assigned by Bicep modules.

| Role | Scope | Why |
|---|---|---|
| Reader | Each scan subscription | Run ARG queries |
| Monitoring Reader | Each scan subscription | Read VM metrics |
| Storage Blob Data Owner | Storage account | Host deployment and reports |
| Storage Queue Data Contributor | Storage account | Host coordination |
| Storage Table Data Contributor | Storage account | Host coordination |
| Key Vault Secrets User | Vault, only when a vault is used | Read the Teams webhook reference |

The Key Vault role is not assigned automatically for an external vault. Grant it to the Function identity before using a Key Vault reference.

## Data handling

- **What is read:** resource metadata from ARG (IDs, names, SKUs, tags, power state, disk state) and aggregated VM metrics. No resource content, disk data, or application data is read.
- **What is stored:** App Insights custom events (`FinOpsFinding`, `FinOpsScanSummary`) and report files. Tags are not sent to App Insights, so owner and cost-center values do not leave the scan scope.
- **Report access:** the reports container is private. No SAS tokens are generated. The Teams "View full report" link works only for users with storage access ([ADR 0008](./adr/0008-cost-alerting-reporting.md)).
- **Outbound calls:** ARM and Azure Monitor (managed identity), the Azure Retail Prices API (public, unauthenticated), and the Teams webhook (HTTPS only).

## Secure defaults in Bicep

- HTTPS only, TLS 1.2 minimum, FTP disabled.
- Storage public blob access and shared-key access disabled.
- The HTTP trigger uses function-key authorization.
- The Teams webhook is stored as a Key Vault reference or pipeline secret, never in source.

## Known risks and mitigations

| Risk | Mitigation |
|---|---|
| Leaked function key runs scans | Rotate the key (see [runbook.md](./runbook.md)). A scan is read-only and dry-run is available. |
| Webhook URL leaks | The URL is never logged and never included in error messages. Rotate it in Teams and Key Vault. |
| CSV formula injection | Values starting with `= + - @` are prefixed with an apostrophe. |
| Over-broad storage network access | `defaultAction` is Allow in this version. Restrict with a private endpoint or IP rules for production (see [roadmap.md](./roadmap.md)). |
| Secret committed to source | gitleaks runs in CI on every pull request. |

## Threat model (summary)

| Asset | Threat | Control |
|---|---|---|
| Resource metadata | Read by unauthorized user | Function key on HTTP trigger, private report container, Reader scope limited to scan subscriptions |
| Scan results | Tampered in transit | HTTPS only, managed identity tokens |
| Cost estimates | Inaccurate pricing misleads owners | Cost source recorded per finding, list-price label on reports |
| Availability | ARG throttling, metric throttling | Paging, retry on 429, per-subscription isolation |
| Credentials | Stolen from pipeline | Federated credential, no stored secret |

## Reporting a vulnerability

See [SECURITY.md](../SECURITY.md).
