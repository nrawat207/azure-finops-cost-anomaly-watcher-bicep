# Security Policy

## Supported versions

Only the latest release on the `main` branch receives security fixes.

## Reporting a vulnerability

Please **do not** open a public GitHub issue for security problems.

Report vulnerabilities privately through GitHub's
[private vulnerability reporting](https://docs.github.com/en/code-security/security-advisories/guidance-on-reporting-and-writing-information-about-vulnerabilities/privately-reporting-a-security-vulnerability)
for this repository. Include:

- A description of the issue and its impact
- Steps to reproduce, or a proof of concept
- Affected files or components

You can expect an acknowledgement within 5 business days.

## Security design notes

- The Function uses a **system-assigned managed identity only**. The repo contains no secrets, keys, or connection strings.
- Storage shared-key access, public blob access, FTP, and HTTP (non-TLS) access are disabled by default in the Bicep templates.
- The Teams webhook URL is treated as a secret. It must be supplied through Key Vault or a pipeline secret variable and must never be logged.
- Resources tagged `finops-exempt` are excluded from reports.
