# Backend Implementation Specification

**Status:** Planning baseline; implementation blocked until G0–G4 approvals.

## Technology baseline
- C# / ASP.NET Core on .NET 10 LTS baseline; verify `dotnet --list-sdks` and install the latest servicing patch before scaffolding.
- Entity Framework Core with PostgreSQL provider (proposed).
- OpenAPI as provider contract.
- RFC 9457 Problem Details for API errors.
- Local file storage adapter for the assessment; production object storage decision deferred.
- Unit/integration/contract testing strategy to be selected during scaffold approval.

## Proposed solution structure
```text
src/
  ProtectYou.Claims.Api/
  ProtectYou.Claims.Application/
  ProtectYou.Claims.Domain/
  ProtectYou.Claims.Infrastructure/
tests/
  ProtectYou.Claims.UnitTests/
  ProtectYou.Claims.IntegrationTests/
  ProtectYou.Claims.ContractTests/
migrations/
```

The exact number of projects is an ADR decision. A feature-folder structure within fewer projects may be more appropriate for the timebox; do not create a project per tiny module.

## Proposed business modules
- Claims: claim aggregate, status transition policy and queries/commands.
- Documents: upload orchestration, validation, metadata and storage port.
- Communications: repairer interaction records.
- Exposure: currency-aware read model; no formula until confirmed.
- Markets: market reference data.

## Persistence and transaction design
- Claim status update and ClaimEvent insert occur in one transaction.
- Optimistic concurrency through version/row-version token.
- Index query patterns based on approved filters and observed query plans.
- EF Core migrations committed in this repository.

## API
Implement only approved operations from the canonical OpenAPI contract. Contract draft is not implementation authorization.

## Security
Apply server-side object authorization; validate file bytes and limits; private storage; secrets externalized; no PII in logs; use safe error responses.

## Tests
Domain transition tests, application transaction tests, PostgreSQL integration tests, OpenAPI conformance, authorization tests, upload abuse/failure tests and endpoint error tests.

## Not included
No source files, .sln, .csproj, controllers, entities or migrations have been generated in this bootstrap phase.
