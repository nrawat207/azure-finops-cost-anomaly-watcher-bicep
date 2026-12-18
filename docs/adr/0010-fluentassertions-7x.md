# ADR 0010: Pin FluentAssertions to 7.x

## Status

Accepted

## Context

The test project uses FluentAssertions for readable assertions. FluentAssertions 8.x changed its licence to a commercial model for commercial use. This repository is a reference accelerator that clients will copy, so a paid licence dependency would add a cost and a legal review for each adopter.

## Decision

Pin `FluentAssertions` to `7.2.2` in `Directory.Packages.props`. Version 7.x remains under the Apache 2.0 licence.

## Consequences

- Clients can use the tests without buying a licence.
- The package will not receive new features. Security fixes should be reviewed when they appear.
- Upgrading to 8.x is a licence decision and must be recorded in a new ADR.
