# Architecture

The FinOps Cost Anomaly Watcher is a single Azure Function app on Flex Consumption (FC1). It queries Azure Resource Graph (ARG) and Azure Monitor, estimates the monthly list-price cost of waste, and publishes the results.

## Context

```mermaid
flowchart LR
    Owner[FinOps / platform team] -->|Teams card, email| Alerts
    Owner -->|Workbook, blob reports| Reports
    Timer[Timer trigger<br/>ScanSchedule CRON] --> Func
    Http[HTTP trigger<br/>/api/scan, function key] --> Func
    Func[FinOps Function app<br/>.NET 10 isolated] -->|Resource Graph| ARG[(Azure Resource Graph)]
    Func -->|Metrics API| Mon[(Azure Monitor metrics)]
    Func -->|Public, unauthenticated| Retail[(Azure Retail Prices API)]
    Func -->|Custom events| AI[(Application Insights)]
    Func -->|JSON and CSV| Reports[(Blob container finops-reports)]
    Func -->|Webhook| Teams[Teams channel]
    AI --> Alerts[Scheduled query alerts]
    Alerts --> AG[Action group, email]
```

## Scan sequence

```mermaid
sequenceDiagram
    participant T as Trigger
    participant O as ScanOrchestrator
    participant D as Detectors
    participant A as ArgClient
    participant M as Metrics client
    participant P as Cost estimator
    participant Pub as Publishers
    participant W as Report writers

    T->>O: RunAsync(dryRun)
    O->>O: Resolve subscriptions (configured list or ARM enumeration)
    par Each detector (isolated)
        O->>D: DetectAsync(subscriptions)
        D->>A: Paged KQL query ($skipToken)
        D->>M: Metrics for running VMs (idle detector only)
        D-->>O: WasteFinding list or error
    end
    O->>O: Drop findings with finops-exempt tag
    O->>P: Estimate monthly USD (skipped when no findings)
    P-->>O: Cost and CostSource per finding
    alt dryRun is false
        O->>Pub: App Insights events, Teams card (errors recorded)
        O->>W: JSON and CSV reports (errors recorded)
    end
    O-->>T: ScanResult (findings, errors, totals)
```

Each detector, publisher and writer runs in isolation. One failure is recorded in the scan result and does not stop the others.

## Deployment topology

```mermaid
flowchart TB
    subgraph RG[Resource group: finops-watcher-env]
        Plan[Flex Consumption plan FC1]
        Func[Function app<br/>system-assigned identity]
        St[Storage account<br/>identity-based access, no shared keys]
        AI[Log Analytics + App Insights]
        AG[Action group]
        Rules[Scheduled query alerts x2]
        WB[Workbook]
        KV[Key Vault, optional]
    end
    subgraph Scope[Scan scope: subscriptions]
        Reader[Reader role]
        MonReader[Monitoring Reader role]
    end
    Func --> Plan
    Func --> St
    Func --> AI
    Rules --> AI
    Rules --> AG
    WB --> AI
    Func -. Key Vault Secrets User .-> KV
    Func -. assigned .-> Reader
    Func -. assigned .-> MonReader
```

Infrastructure is defined in `infra/main.bicep`. Deployment is described in [azure-devops-setup.md](./azure-devops-setup.md) and [adr/0009-infrastructure-as-code.md](./adr/0009-infrastructure-as-code.md).

## Key decisions

| Topic | Decision | Record |
|---|---|---|
| Hosting | Flex Consumption, scale to zero | [ADR 0001](./adr/0001-solution-format-and-test-runner.md) and [ADR 0003](./adr/0003-function-host-and-manual-trigger.md) |
| Resource discovery | ARG KQL, not per-resource SDK calls | [ADR 0006](./adr/0006-arg-detector-rules.md) |
| Auth | System-assigned managed identity only | [ADR 0002](./adr/0002-managed-identity-credential.md) |
| Idle VMs | Metrics classification with coverage-based confidence | [ADR 0007](./adr/0007-idle-vm-detection.md) |
| Pricing, alerts, reports | Retail Prices API with fallback, App Insights, Teams, blob | [ADR 0008](./adr/0008-cost-alerting-reporting.md) |
