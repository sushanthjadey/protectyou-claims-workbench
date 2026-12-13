# Backend Implementation Specification

**Status:** The user approved the baseline for BE-01 scaffolding and approved BE-03 Claims Persistence on 2026-12-13. BE-03 approval is limited to the scope and acceptance criteria below; other business features remain gated by their own approved specifications.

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

The BE-01 scaffold uses the six projects above. Business module folders and persistence projects remain out of scope until feature approval; do not create a project per tiny module.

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
- EF Core migrations are committed in this repository.

## BE-03 Claims Persistence — approved scope

**Human decision:** On 2026-12-13, the user approved implementation of the requested BE-03 scope. The approved domain and lifecycle rules remain unchanged. The canonical OpenAPI contract is unchanged.

**Acceptance criteria:**

1. Infrastructure owns the EF Core `ClaimsDbContext`, entity configurations and PostgreSQL provider. Domain has no EF Core dependency.
2. Claims, claimants, policies, events, document metadata, communications, repairers, claimant links and exposure snapshots have relational keys and explicit foreign-key/delete behavior.
3. Database constraints cover valid claim/event statuses, communication direction, non-negative claim version and document size, and same-currency exposure measures. Claim-reference uniqueness scope remains open, so no unique constraint is introduced.
4. Exposure amounts use `numeric(28,8)` storage without rounding/conversion rules. Timestamps use PostgreSQL `timestamp with time zone`; domain UTC validation remains authoritative.
5. Claim version is an EF concurrency token. Saving a claim aggregate and its status event uses one `SaveChanges` transaction; stale writes surface `DbUpdateConcurrencyException`.
6. Document rows contain metadata and an opaque storage key only. Relational schema contains no document binary/content column.
7. Local PostgreSQL is defined by Docker Compose with a separate restricted application role; administrator/application credentials are required from an ignored `.env` file, user secrets or environment variables and are absent from tracked settings.
8. A checked-in initial migration and PostgreSQL integration tests cover aggregate round-trip, relationships, transaction atomicity, precision/time behavior and optimistic concurrency.

**Proposed implementation assumption:** `numeric(28,8)` is a storage capacity choice; it does not define currency rounding or exposure formulas. Claim-reference uniqueness remains unconfigured until its scope is decided.

## API
Implement only approved operations from the canonical OpenAPI contract. Contract draft is not implementation authorization.

## Security
Apply server-side object authorization; validate file bytes and limits; private storage; secrets externalized; no PII in logs; use safe error responses.

## Tests
Domain transition tests, application transaction tests, PostgreSQL integration tests, OpenAPI conformance, authorization tests, upload abuse/failure tests and endpoint error tests.

## Not included
No claims business endpoints, entities, repositories, persistence configuration or migrations are included in BE-01. The API project contains host setup, OpenAPI/Swagger UI, health checks and exception handling only.
