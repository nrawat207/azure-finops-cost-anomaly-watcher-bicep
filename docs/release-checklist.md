# Release checklist

Use this checklist before tagging a release. Each item names the command or file that proves it.

## 1. Code and tests

- [ ] `dotnet build FinOpsWatcher.slnx -warnaserror` exits 0.
- [ ] `dotnet test FinOpsWatcher.slnx --no-build` reports `failed: 0`.
- [ ] Coverage gate passes: `dotnet test FinOpsWatcher.slnx --coverage --coverage-output-format cobertura --coverage-output coverage.cobertura.xml`, then `python scripts/check-coverage.py coverage.cobertura.xml --threshold 80`.

## 2. Infrastructure

- [ ] `az bicep build --file infra/main.bicep` exits 0 with no warnings.
- [ ] `az bicep lint --file infra/main.bicep` exits 0.
- [ ] `powershell -NoProfile -ExecutionPolicy Bypass -File tests/infra/validate-bicep.ps1` passes for `main.bicep` and all three `.bicepparam` files.
- [ ] Dev what-if (requires an existing resource group and an active `az login`):

  ```powershell
  pwsh -File scripts/deploy-local.ps1 -Environment dev -ResourceGroup <rg-name> -Location eastus2
  ```

  Review the what-if output for unexpected deletions or RBAC changes before deploying.

## 3. Pipelines

- [ ] All YAML under `.azuredevops/` parses.
- [ ] Variable groups `finops-watcher-dev`, `finops-watcher-uat`, `finops-watcher-prod` exist. Their contents are described in [azure-devops-setup.md](./azure-devops-setup.md).
- [ ] Environments `finops-watcher-dev`, `finops-watcher-uat`, `finops-watcher-prod` exist with approvals on UAT and prod.
- [ ] The gitleaks image tag in `ci.yml` resolves.

## 4. Security

- [ ] No subscription IDs, tenant IDs, emails, webhook URLs or keys are committed. Check with `git grep` for `AccountKey=`, `SharedAccessSignature` and private key headers.
- [ ] Teams webhook is supplied only through Key Vault (`teamsWebhookSecretUri`).
- [ ] The Function identity has Reader and Monitoring Reader at the scan scope only.
- [ ] Storage has shared key access disabled and public blob access disabled.

## 5. Documentation

- [ ] Links in `README.md` and `docs/` resolve.
- [ ] `README.md` settings match `src/FinOpsWatcher.Function/Options/*.cs`.
- [ ] `BUILD_STATUS.md` is fully ticked.
- [ ] `CHANGELOG.md` has an entry for the release.

## 6. Tag the release

```bash
git switch main
git pull --ff-only
git tag -a v1.0.0 -m "FinOps Cost Anomaly Watcher v1.0.0"
git push origin v1.0.0
```

Do not move an existing tag. If a release needs a fix, publish `v1.0.1`.

## 7. After deployment

- [ ] Run a dry scan: `curl "https://<functionAppHostName>/api/scan?dryRun=true&code=<function-key>"`. Expect HTTP 200 and a JSON `ScanResult`.
- [ ] Confirm reports appear in the `finops-reports` container.
- [ ] Confirm the `FinOpsScanSummary` event appears in Application Insights.
