# ADR 0001: Solution format, central package management and test runner

## Status
Accepted

## Context
The repository targets the .NET 10 SDK. On this SDK, `dotnet new sln` produces a `.slnx` file, and `dotnet test` with VSTest is no longer supported by Microsoft.Testing.Platform (MTP). Central package management (`Directory.Packages.props`) requires explicit versions on every `PackageReference`.

## Decision
- The solution file is `FinOpsWatcher.slnx`. All build and test commands target it.
- Package versions are pinned in `Directory.Packages.props`. `PackageReference` entries carry no version.
- `global.json` sets `"test": { "runner": "Microsoft.Testing.Platform" }`. The test project uses xunit.v3 without `xunit.runner.visualstudio`.
- Build with warnings as errors (`dotnet build FinOpsWatcher.slnx -warnaserror`), then run `dotnet test FinOpsWatcher.slnx --no-build`. Passing `-warnaserror` to `dotnet test` forwards it to the test host, which rejects it.

## Consequences
- CI must run build and test as two steps, or use `--no-build` after a warnings-as-errors build.
- Tooling works on .NET 10 without VSTest-specific packages.
