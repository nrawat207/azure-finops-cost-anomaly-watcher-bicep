# ADR 0002: Credential selection

## Status
Accepted

## Context
The function must query Azure Resource Graph, Azure Resource Manager and Azure Monitor without secrets. Local development also needs to run the function against real subscriptions.

## Decision
- Register a singleton `TokenCredential` backed by `DefaultAzureCredential`.
- In Azure, `DefaultAzureCredential` uses the function's system-assigned managed identity. Locally it uses `az login` or the Visual Studio/VS Code credential.
- No client secrets, connection strings with keys, or shared keys are used anywhere.

## Consequences
- The deployed identity needs Reader and Monitoring Reader at the scan scope (see the Bicep step).
- `ManagedIdentityCredential` was not chosen because it would break local development.
