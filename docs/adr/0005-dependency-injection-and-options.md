# ADR 0005: Dependency injection and options validation

## Status
Accepted

## Context
Every detector, estimator, publisher and report writer must be swappable in tests. Configuration errors should surface at startup, not during a scan.

## Decision
- Options are bound with `AddOptions<T>().Bind(...).ValidateOnStart()`.
- Validation uses `IValidateOptions<T>` implementations (`ScanOptionsValidator`, `AlertOptionsValidator`, `StorageOptionsValidator`). `Microsoft.Extensions.Options.DataAnnotations` was not added.
- `ScanOrchestrator` receives its collaborators as interfaces. Each detector is registered by one line in `Program.cs`.
- `ICostEstimator` is required by the orchestrator but is registered in step 05. Until then the host cannot construct the orchestrator.

## Consequences
- Adding a detector means one class and one registration line, as the repository rules require.
