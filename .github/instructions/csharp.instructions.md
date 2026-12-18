---
applyTo: "src/**/*.cs,tests/**/*.cs"
---
- .NET isolated worker; DI via `Program.cs`; options pattern; `CancellationToken` on every async method.
- Detectors implement `IWasteDetector`. Load KQL from embedded `.kql` resources.
- Tests: xUnit + FluentAssertions + NSubstitute; Arrange/Act/Assert; no network calls in unit tests.
