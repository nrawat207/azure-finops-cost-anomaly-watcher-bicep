# ADR 0003: Function host model and manual scan trigger

## Status
Accepted

## Context
The step-02 prompt asked for `ConfigureFunctionsWebApplication` and a typed `HttpClient` with resilience. The manual trigger only needs to read a query string and return JSON.

## Decision
- Use `FunctionsApplication.CreateBuilder`, which already applies the isolated worker defaults. `ConfigureFunctionsWebApplication` was not added because it brings in ASP.NET Core integration that the isolated `HttpRequestData` model does not need.
- The typed `HttpClient` with `Microsoft.Extensions.Http.Resilience` is deferred to step 05, where the Retail Prices client is written.
- `GET api/scan` is protected with `AuthorizationLevel.Function`.
- The `dryRun` query parameter defaults to `false`, matching the timer trigger. A dry run skips publishing and report writing but still runs detectors and cost estimation.

## Consequences
- The `dryRun` default is an assumption. Operators who want a safe default can change it in one place.
- The cost estimator is not registered until step 05, so the timer and HTTP triggers fail dependency injection at runtime until then.
