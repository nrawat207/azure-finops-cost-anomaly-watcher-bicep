---
mode: 'agent'
description: 'Step 2 — Function app core: models, options, DI, orchestrator, triggers.'
---
Implement in `src/FinOpsWatcher.Function`:
- **Models**: `WasteFinding(Id, Name, ResourceType, Category[OrphanedDisk|OrphanedPublicIp|OrphanedNic|StoppedNotDeallocatedVm|IdleVm], SubscriptionId, ResourceGroup, Location, SkuOrSize, AgeDays, EstimatedMonthlyCostUsd, Confidence, Reason, Tags, Recommendation)`; `ScanResult(RunId, StartedUtc, Duration, SubscriptionsScanned, Findings, TotalEstimatedMonthlySavingsUsd, Errors)`.
- **Options** (bound from app settings, validated at startup with `ValidateOnStart`): `ScanOptions { SubscriptionIds[] (empty = all accessible), ManagementGroupId?, OrphanedDiskMinAgeDays=7, IdleVm { LookbackDays=7, AvgCpuPercentThreshold=5, MaxCpuPercentThreshold=15, NetworkBytesPerSecThreshold=1000 }, ExemptTagName="finops-exempt", EnabledDetectors[] }`, `AlertOptions { TeamsWebhookUrl?, MinMonthlyCostUsdToAlert=5 }`, `StorageOptions { AccountName, ReportsContainer="finops-reports" }`.
- **Contracts**: `IWasteDetector { string Name; Task<IReadOnlyList<WasteFinding>> DetectAsync(ScanContext, CancellationToken) }`, `ICostEstimator`, `IFindingPublisher`, `IReportWriter`.
- **ScanOrchestrator**: resolves subscriptions, runs enabled detectors in parallel with per-detector try/catch (collect errors, never abort), applies exempt-tag filter, estimates cost, publishes, writes report, returns `ScanResult`.
- **Functions**: `DailyScanTimer` (CRON from `%ScanSchedule%`, default `0 0 6 * * *`, `RunOnStartup=false`) and `ManualScanHttp` (`GET /api/scan?dryRun=true|false`, `AuthorizationLevel.Function`, returns JSON; dryRun skips alerts/report writes).
- `Program.cs`: `ConfigureFunctionsWebApplication`, App Insights worker telemetry, `DefaultAzureCredential` singleton (use `ManagedIdentityCredential` in Azure, allow local dev via env), typed `HttpClient` with Polly-style retry via `Microsoft.Extensions.Http.Resilience`.
Validate: build + unit tests for orchestrator error isolation and exempt-tag filtering.
