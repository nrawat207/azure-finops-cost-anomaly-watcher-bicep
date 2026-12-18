# ADR 0004: Analyzer policy

## Status
Accepted

## Context
`Directory.Build.props` enables warnings as errors with latest-recommended analyzers. Three rules produce noise that does not reflect real defects in this codebase.

## Decision
The following rules are set to `none` in `.editorconfig`:
- **CA1716** (identifiers should not match keywords): the `Function` namespace segment comes from the project name `FinOpsWatcher.Function`, which is a required name.
- **CA1848** (use LoggerMessage delegates): the logging paths are low-volume (one line per detector or per scan), so plain `ILogger` message templates are acceptable.
- **CA1873** (avoid expensive argument evaluation in logging): the same low-volume reasoning applies.

All other analyzer findings are fixed in code, not suppressed.

## Consequences
- Revisit CA1848 and CA1873 if per-resource logging is added in the detectors.
