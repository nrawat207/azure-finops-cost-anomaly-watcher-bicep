# Changelog

All notable changes to this project are recorded here. The format follows
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and the project uses
[Semantic Versioning](https://semver.org/).

## [1.0.0] - Unreleased

### Added

- .NET 10 isolated Azure Function on Flex Consumption with a daily timer trigger and an authenticated on-demand HTTP trigger (`GET /api/scan`, supports `dryRun=true`).
- Detectors for orphaned managed disks, orphaned public IPs, orphaned NICs, stopped-not-deallocated VMs and idle VMs. Each detector runs in isolation per subscription.
- Idle VM confidence levels (Low, Medium, High) based on Azure Monitor CPU and network coverage. Low confidence findings are never alerted.
- Monthly cost estimate from the Azure Retail Prices API, with an embedded fallback table.
- Alerting through Application Insights custom events, an Azure Monitor scheduled-query alert and action group, and an optional Teams Adaptive Card.
- JSON and CSV reports per run in the `finops-reports` blob container.
- Modular Bicep for the Function, storage, Application Insights, alerts, RBAC and an optional workbook. Parameter files for dev, UAT and prod.
- Azure DevOps CI and CD pipelines, a service connection bootstrap script and local deployment script.
- Documentation: architecture, detectors, configuration, security, cost model, runbook, FAQ, roadmap, and ADRs 0001–0011.

### Known limitations

- Cost estimates use list prices and assume Linux VMs. Windows licence costs are not included. See [ADR 0008](./docs/adr/0008-cost-alerting-reporting.md).
- The ARG client paging path has limited unit-test coverage. See [ADR 0011](./docs/adr/0011-coverage-tooling-and-gate.md).
- Report JSON serializes enums as numbers. Consumers must map the values in the [detectors](./docs/detectors.md) reference.
- The storage network default action is `Allow`. Restrict it to private endpoints for production use.
- Pipelines and the bootstrap script have not been run against a live Azure tenant in this release.
