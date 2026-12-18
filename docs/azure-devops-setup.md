# Azure DevOps setup

This guide sets up the Azure DevOps pipelines in `.azuredevops/` for the FinOps Cost Anomaly Watcher.
It covers the project, the repo, a workload identity federation service connection, environments with
approvals, variable groups and the first run.

## Prerequisites

- An Azure DevOps organization and project.
- An Azure subscription where you are Owner, or Contributor plus User Access Administrator.
- Azure CLI 2.60 or later, signed in with `az login`.
- PowerShell 7 or Windows PowerShell 5.1.

## 1. Import the repository

1. In Azure DevOps, open **Repos > Import a repository** and import the GitHub repository, or push the existing repo.
2. Open **Pipelines > New pipeline > Azure Repos Git** (or GitHub), then pick **Existing Azure Pipelines YAML file**.
3. Select `/.azuredevops/ci.yml`, save, and rename the pipeline `finops-watcher-ci`.
4. Create a second pipeline from `/.azuredevops/cd.yml` and rename it `finops-watcher-cd`.

## 2. Create the Azure resources and service connection

Run the bootstrap script from the repo root. It creates `finops-watcher-<env>-rg` for dev, uat and prod,
and an Entra app with a federated credential for the service connection. It also assigns Contributor and User
Access Administrator on each resource group. No client secret is created.

```powershell
./scripts/bootstrap-devops.ps1 `
    -SubscriptionId <subscription-guid> `
    -AdoOrganization <org-name> `
    -AdoOrganizationId <org-guid> `
    -AdoProject <project-name> `
    -ServiceConnectionName sc-finops-watcher `
    -Location eastus2
```

The org GUID is in **Organization settings > Overview**. The script prints the values for the next step.

Create the service connection in Azure DevOps:

1. **Project settings > Service connections > New service connection > Azure Resource Manager**.
2. Choose **Workload identity federation (manual)**.
3. Enter the Service Principal ID, Tenant ID and Subscription ID that the script printed.
4. Name it exactly as `-ServiceConnectionName` (default `sc-finops-watcher`). The federated subject depends on this name.
5. Select **Verify and save**.

The `cd.yml` parameter `azureServiceConnection` defaults to `sc-finops-watcher`. Change it at queue time if you used another name.

## 3. Create the environments and approvals

1. **Pipelines > Environments > New environment**. Create `finops-watcher-dev`, `finops-watcher-uat` and `finops-watcher-prod`.
   Choose **None** as the resource type.
2. On `finops-watcher-uat`, open **Approvals and checks > Approvals** and add at least one approver.
3. On `finops-watcher-prod`, add approvers and optionally a **Business hours** check.

The deployment jobs in `cd.yml` target these environment names, so approvals run before the deploy steps and after the what-if job.

## 4. Create the variable groups

Create one variable group per environment under **Pipelines > Library > + Variable group**.
Mark no values as secret. The pipeline reads no secrets from these groups.

| Group | Variable | Example value |
|---|---|---|
| `finops-watcher-dev` | `resourceGroupName` | `finops-watcher-dev-rg` |
| `finops-watcher-dev` | `location` | `eastus2` |
| `finops-watcher-uat` | `resourceGroupName` | `finops-watcher-uat-rg` |
| `finops-watcher-uat` | `location` | `eastus2` |
| `finops-watcher-prod` | `resourceGroupName` | `finops-watcher-prod-rg` |
| `finops-watcher-prod` | `location` | `eastus2` |

Authorize each group for the pipelines (**Pipeline permissions**).

The Bicep parameter files in `infra/parameters/` hold the environment settings (owner, cost centre, alert addresses).
Edit them in the repo, not in the variable groups. Do not put email addresses or webhook URLs in the repo.
Put a Teams webhook in Key Vault and reference it from the parameter file. See [the infra ADR](./adr/0009-infrastructure-as-code.md).

## 5. First run

1. Run `finops-watcher-ci`. It builds, runs tests, lints Bicep and scans for secrets.
2. Run `finops-watcher-cd` from `main`. The **Build** stage runs first. Then **Deploy_Dev** runs its what-if job, and the deployment job creates the infrastructure, deploys the package and runs the smoke test.
3. Review the what-if output before you approve UAT and Prod.
4. The smoke test calls `GET /api/scan?dryRun=true` with the function key read at runtime. Dry-run skips alerts and report writes, so no owner is notified.

If the Key Vault reference for the Teams webhook fails, grant the Function identity **Key Vault Secrets User** on the vault.
This role is not assigned automatically when the vault is outside the deployment.

## Troubleshooting

| Symptom | Cause | Fix |
|---|---|---|
| `AADSTS700213` or federated token rejected | Subject does not match the service connection name | Check the federated credential subject matches `sc://<org>/<project>/<connection>` |
| `AuthorizationFailed` on role assignments | The deploying identity lacks User Access Administrator | Re-run the bootstrap script as an Owner |
| Smoke test returns 401 | Function key not yet available after deploy | The smoke test retries six times, 20 seconds apart |
| Smoke test returns 503 or 500 | The app has not finished starting, or a configuration setting is missing | Check Application Insights and the Function App log stream |
