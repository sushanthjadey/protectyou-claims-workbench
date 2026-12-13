# Backend Implementation Specification

**Status:** The user approved the baseline for BE-01 scaffolding, BE-03 Claims Persistence, and BE-04 Claims Query APIs on 2026-12-13. BE-03/BE-04 approval is limited to the recorded scopes and acceptance criteria; other business features remain gated by their own approved specifications.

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

## BE-04 Claims Query APIs — approved scope

**Human decision:** On 2026-12-13, the user approved the canonical OpenAPI contract as the baseline, the BE-04 query scope/G4 readiness, and a Development-only demo adjuster identity. Production query routes remain disabled until authentication is configured.

**Operations:** Implement only `GET /claims` (`listClaims`) and `GET /claims/{claimId}` (`getClaim`) exactly as defined in the canonical OpenAPI. Do not change operation, parameter or response definitions. Do not implement claim modifications.

**Acceptance criteria:**

1. `GET /claims` returns `PagedClaims` for claims assigned to the current Development demo adjuster. It supports the contract's search, status, claim type, market, page, page size, sort and direction parameters.
2. Defaults and bounds match OpenAPI: page 1, page size 20; page >= 1; page size 1–100; sort `reportedAt`, `lastActivityAt` or `claimReference`; direction `asc` or `desc`; search length <= 100; market code length <= 10.
3. Invalid query values return HTTP 400 using Problem Details. Unknown or unassigned claim IDs return HTTP 404 using Problem Details.
4. The detail response uses `ClaimDetail` fields supported by persisted data and includes an ETag derived from the aggregate version. Unavailable optional fields are omitted; no synthetic business values are supplied.
5. List and detail queries are asynchronous, accept cancellation, project only response data, and do not issue per-row follow-up queries. Pagination uses stable ordering with claim ID as a tie-breaker.
6. In non-Development environments, these operations are not mapped until an authenticated current-adjuster context is configured. The Development demo identity is never accepted from request input.
7. Integration tests cover assigned-claim scope, search, filters, sorting, pagination, invalid parameters, missing/unassigned IDs, detail schema and ETag.

**Proposed implementation assumptions (not new contract definitions):** `search` performs a case-insensitive partial match on claim reference. `lastActivityAt` is the latest persisted status-event or communication timestamp, falling back to `reportedAt`; document rows have no activity timestamp. Exposure output uses the newest snapshot and omits unapproved `outstandingAmount` and undefined `isStale`. The current domain has no loss date, and claimant cardinality is unresolved, so those optional detail fields are omitted.

**Proposed implementation assumption:** `numeric(28,8)` is a storage capacity choice; it does not define currency rounding or exposure formulas. Claim-reference uniqueness remains unconfigured until its scope is decided.

## API
Implement only approved operations from the canonical OpenAPI contract. Contract draft is not implementation authorization.

## Security
Apply server-side object authorization; validate file bytes and limits; private storage; secrets externalized; no PII in logs; use safe error responses.

## Tests
Domain transition tests, application transaction tests, PostgreSQL integration tests, OpenAPI conformance, authorization tests, upload abuse/failure tests and endpoint error tests.

## Not included
No claims business endpoints, entities, repositories, persistence configuration or migrations are included in BE-01. The API project contains host setup, OpenAPI/Swagger UI, health checks and exception handling only.


## BE-05 Claim Lifecycle Management — approved implementation scope

**Human implementation approval:** On 2026-12-13, the user explicitly requested BE-05 implementation with the scope and test cases recorded in this section. The transition graph and candidate states remain governed by the approved `specs/docs/02-domain/CLAIM-LIFECYCLE.md`; API shapes remain governed by `specs/docs/06-api/openapi.yaml`. No canonical endpoint or schema changes are authorized by this implementation task.

**Operations:** Implement only the existing canonical `PATCH /claims/{claimId}/status` (`updateClaimStatus`) and `GET /claims/{claimId}/events` (`listClaimEvents`) operations. Do not add status values, operations, request fields or response fields.

**Acceptance criteria:**

1. The status command accepts only the seven approved lifecycle states and transition edges in the claim lifecycle specification. Existing domain invariants remain centralized in `Claim.ChangeStatus`.
2. `PATCH /claims/{claimId}/status` requires the current strong version ETag in `If-Match`, accepts the canonical `UpdateClaimStatusRequest`, returns `ClaimDetail` plus a new ETag on success, returns `409` for a domain transition conflict and `412` for a stale version. Missing or out-of-scope claims return a safe `404` Problem Details response under the operation's default error response.
3. `GET /claims/{claimId}/events` returns the canonical `ClaimEvent[]` representation in ascending event-time order and does not expose events for claims outside the current adjuster's assignment. The authorization check and event projection share a repeatable-read snapshot so reassignment cannot race the history read.
4. The current Development demo adjuster identity is the actor context for local synthetic-data use only. Both lifecycle routes are mapped only in Development when the database connection is configured; they are not production authentication.
5. A status change and its `ClaimEvent` are saved in one explicit PostgreSQL transaction. The claim version is the EF Core optimistic-concurrency token; concurrent stale writes return `412` and cannot create duplicate status events.
6. Integration tests cover the complete approved transition path, invalid transitions, missing/out-of-scope claims, concurrent writes, failed event persistence/rollback, event history and OpenAPI response/header shapes.

**Explicitly unresolved lifecycle preconditions:** The approved lifecycle document does not define a separate minimum-data checklist beyond the already required core claim fields, nor the predicates/evidence for assessment decision recording, settlement conditions or closure checks. BE-05 must not invent those fields or predicates. Existing domain reason requirements for `AwaitingInformation`, `Declined` and information-received transitions remain in force.

**Verification note:** Implementation and test source are added, but runtime build/formatter/integration evidence must be recorded only after executing the commands in an environment with the pinned .NET 10 SDK and a dedicated PostgreSQL test database.
