# ADR 0011: Coverage tooling and quality gate

## Status

Accepted

## Context

The test platform is Microsoft.Testing.Platform (see [ADR 0001](./0001-solution-format-and-test-runner.md)). The coverlet.MTP and CodeCoverage 17.x packages did not register with platform 2.5.2 in this repository, so the tests could not produce coverage data with them. The pipeline needs a coverage number it can enforce.

## Decision

- Use `Microsoft.Testing.Extensions.CodeCoverage` 18.12.0. It produces Cobertura output through `--coverage`.
- Enforce a line-coverage gate of 80% with `scripts/check-coverage.py`. The script is standard-library Python so it runs on any agent. It merges duplicate Cobertura `<class>` entries by line using the highest hit count, and measures only `/Services/` and `/Detectors/`.
- Run the gate in `.azuredevops/templates/build-dotnet.yml`.

## Accepted gap

`ArgClient` paging and retry logic is not covered by unit tests. The current code has no transport seam, so testing it would require a change to production code. Guard clauses are tested. The gap is accepted for this release and is tracked in the [roadmap](../roadmap.md) as a refactor candidate.

## Consequences

- Coverage is measured on the code that carries the business rules, not on the host wiring.
- The 80% threshold can be raised in the pipeline template without code changes.
- If the CodeCoverage package changes behaviour with a platform update, the gate will show it. CI has not yet been run end to end against this version.
