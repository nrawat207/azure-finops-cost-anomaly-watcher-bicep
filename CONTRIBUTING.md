# Contributing

Thanks for helping improve the FinOps Cost Anomaly Watcher.

## Development setup

| Tool | Version |
|---|---|
| .NET SDK | 10.0 (pinned in `global.json`) |
| Azure CLI | 2.60 or later, with Bicep CLI |
| Azure Developer CLI (optional) | latest |

## Build and test

```powershell
dotnet restore FinOpsWatcher.slnx
dotnet build FinOpsWatcher.slnx -warnaserror
dotnet test FinOpsWatcher.slnx
az bicep build --file infra/main.bicep
az bicep lint --file infra/main.bicep
```

Warnings are treated as errors. Fix analyzer warnings rather than suppressing them.

## Conventions

- **Commits**: use [Conventional Commits](https://www.conventionalcommits.org/) (`feat:`, `fix:`, `docs:`, `chore:`, `ci:`, `test:`).
- **C#**: file-scoped namespaces, nullable enabled, `async` and `CancellationToken` throughout, `ILogger` message templates.
- **Detectors**: implement `IWasteDetector`, then register the class in DI. KQL lives in embedded `Queries/*.kql` files.
- **Bicep**: one module per concern, `@description` on every parameter, and no hard-coded subscription IDs, tenant IDs, or emails.
- **Tests**: add focused unit tests for new behaviour in the existing test project.

## Pull requests

1. Fork the repo and create a topic branch.
2. Keep changes surgical and update the relevant docs.
3. Make sure build, tests, and Bicep lint pass locally.
4. Fill in the pull request template.

By contributing you agree that your contributions are licensed under the MIT License.
