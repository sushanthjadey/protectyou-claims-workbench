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

## BE-06 Liability Exposure — safe implementation slice

**Human instruction:** On 2026-12-14, the user requested implementation of the BE-06 financial amount validation, currency-aware representation, claim-level exposure, dashboard aggregation support and financial tests, while reiterating that no unapproved formulas may be invented and currencies must not be mixed.

**Implemented scope:**

1. `CurrencyCode` enforces the canonical three-uppercase-ASCII-letter API shape without inventing a supported-currency catalogue.
2. `Money` stores `decimal` and rejects values that cannot be represented exactly by PostgreSQL `numeric(28,8)`; it does not round, apply minor-unit rules or impose a sign restriction.
3. `ExposureAmounts` preserves reserve, paid and recovery separately and rejects mixed currencies within a snapshot. The persistence model retains the matching database check constraint.
4. `GET /claims` and `GET /claims/{claimId}` return the latest persisted per-claim exposure measures with currency and UTC `asOf`; no outstanding amount or stale flag is synthesized.
5. `GET /workbench/summary` returns adjuster-scoped `totalClaims` and counts for the approved lifecycle statuses. Its optional `exposure` is omitted because cross-claim financial aggregation and multi-currency summary behavior remain unapproved. The route uses the Development demo-adjuster identity and is not mapped outside Development until authentication is configured.
6. Unit/integration tests cover currency format, exact decimal representability, mixed currencies, UTC valuation time, latest per-claim exposure projection, adjuster-scoped status counts, dashboard API metadata and route environment gating.

**Explicitly not implemented:** outstanding-liability formula, claim-status financial eligibility, monetary cross-claim aggregation, FX conversion, currency minor-unit rounding, sign semantics, staleness thresholds, source-write integration and multi-currency dashboard contract changes. These require approved financial-domain decisions. The current slice is not a declaration that all FR-007 / AC-018–020 behavior is complete.

**Contract:** The canonical OpenAPI in `../specs/docs/06-api/openapi.yaml` is unchanged. The existing `GET /workbench/summary` operation is implemented as already specified.

**Validation:** Source and tests were reviewed statically. The current execution environment does not expose the .NET SDK or PostgreSQL test connection, so build, formatter and PostgreSQL-backed test execution remain pending on the developer's workstation. No Git commit was created.

## BE-07 claim document management — approved scope

**Human decision:** On 2026-12-14, the user approved the BE-07 implementation and the proposed document-management decisions: a configurable extension/media-type/signature allowlist; a 10 MiB maximum file size; private local storage using server-generated opaque identifiers; `GET /claims/{claimId}/documents/{documentId}` for authorized attachment downloads; and Development-only demo-adjuster access until authentication is configured.

**Operations:** Implement only the canonical `GET /claims/{claimId}/documents`, `POST /claims/{claimId}/documents`, and `GET /claims/{claimId}/documents/{documentId}` operations. The latter is added to canonical OpenAPI. Do not implement document mutation/deletion or claim modifications.

**Acceptance criteria:**

1. Upload validates claim assignment before reading/persisting; unassigned or missing claims do not expose claim/document existence outside the authorized scope.
2. Upload accepts only configured allowlisted extension and detected content types/signatures. Client MIME is not trusted. Files larger than 10 MiB are rejected with 413; empty and malformed files are rejected with 415 or 400 according to the contract.
3. Client filenames are display metadata only. Storage paths use generated opaque keys, remain within a configured private root outside web root, and reject traversal-like storage keys.
4. Metadata persists the claim relationship, display filename, detected media type, byte size, optional description (maximum 500), upload time and uploader. File bytes are not stored in PostgreSQL.
5. Metadata listing is adjuster-scoped, asynchronous, cancellation-aware and projects only contract fields.
6. Download checks claim assignment and document ownership using both route IDs, returns 404 for missing or out-of-scope resources, streams as an attachment with a sanitized display filename, `X-Content-Type-Options: nosniff`, and a non-active media type where needed.
7. If metadata persistence fails after storage write, the stored object is deleted as compensation. Storage write failure creates no metadata. Compensation failure is logged with correlation/document identifiers only and leaves an operationally discoverable orphan.
8. Errors use the approved Problem Details response without file content, sensitive filename, storage paths or internal exception details in logs/responses.
9. Upload, listing and download routes are mapped only in Development with the fixed demo adjuster identity until production authentication and object authorization are configured.
10. Integration/security tests cover upload/list/download, invalid file signatures and spoofing, size limits, traversal-like filenames, assigned/unassigned claim access, missing claim/document, cancellation/failure compensation, safe headers and OpenAPI response schemas.

**Proposed implementation assumption approved for this feature:** The backend allowlist is explicitly configured and fails closed when empty or invalid. The checked-in local configuration permits PDF, PNG and JPEG after extension, configured media type and format signature agree. Malware scanning, quarantine workflow, retention/deletion policy and production object storage remain out of scope and must not be claimed as implemented.

**Contract:** The canonical OpenAPI adds `GET /claims/{claimId}/documents/{documentId}`. Backend mirror must be byte-for-byte synchronized with the approved canonical file. The existing upload and listing definitions remain unchanged.

**API response metadata:** Keep the existing `ClaimDocument` schema; `uploadedAt`, `uploadedBy`, and `description` are populated from persisted data, while storage keys are never exposed.

**Validation:** `dotnet build ProtectYou.Claims.sln --no-restore` succeeded with 0 warnings and 0 errors. `dotnet test ProtectYou.Claims.sln --no-build --no-restore --verbosity quiet` passed 42 unit tests and 41 PostgreSQL integration tests against the running Docker PostgreSQL 17 service. `dotnet csharpier check` passed for the BE-07 C# files; `dotnet format style ProtectYou.Claims.sln --verify-no-changes --no-restore` passed. Migration application was verified by the integration fixture against the existing test database. See the AI Working Journal for exact commands and limits.

## BE-08 Repairer Communications — approved implementation scope

**Human decision:** On 2026-12-14, the user approved the record-only communication scope for BE-08, based on FR-005/FR-013, AC-016/AC-017 and the canonical OpenAPI operations. Communications are internal records; no email, portal or other external delivery is performed.

**Operations:** Implement only canonical `POST /claims/{claimId}/communications` and `GET /claims/{claimId}/communications`. Do not change canonical OpenAPI or add communication modification/deletion or delivery operations.

**Acceptance criteria:**

1. Creation accepts the canonical `repairerReference`, `channel`, `direction`, optional `subject`, `summary` and optional `occurredAt` fields. Required fields and canonical subject/summary length limits are validated; direction is exactly `inbound` or `outbound`.
2. The record persists claim association, repairer reference and interaction details, UTC occurrence time, server recording time and trusted recording adjuster identity. When `occurredAt` is omitted, the server supplies the current UTC time.
3. Creation updates the claim aggregate version and persists the claim-owned communication row in one EF Core save/transaction. A failed claim save does not leave a detached communication row.
4. History checks claim assignment and returns only communications for that claim, ordered by occurrence time ascending and communication ID as a stable tie-breaker. Queries are asynchronous, cancellation-aware and project only response fields.
5. Errors use the API Problem Details format with trace ID and do not leak exception details. Missing and out-of-scope claims both return 404.
6. Routes are mapped only in Development using the fixed demo adjuster until production authentication and authorization are configured.
7. Unit and PostgreSQL integration tests cover domain validation, creation, association, chronological history, assigned-claim scope, missing claims, invalid fields, and required response metadata.

**Persistence migration:** Existing pre-BE-08 communication rows lack summary and recording metadata. The migration backfills an explicit “summary not captured” placeholder, uses the existing occurrence timestamp as the best available recorded timestamp, and marks the recorder as `unknown`. New API-created records always persist their supplied summary and actual server recording metadata.

**Contract:** Canonical OpenAPI remains unchanged. `deliveryStatus` is omitted because no delivery integration exists. The optional `Idempotency-Key` header remains as declared in OpenAPI; deduplication semantics are not defined by this approved scope and are not claimed as implemented.

## Backend API organization

**Human decision:** On 2026-12-14, the user directed the backend business API to use ASP.NET Core MVC controllers rather than Minimal API route handlers. All business HTTP operations are organized into capability-focused controllers while preserving canonical routes, operation IDs, schemas, validation and environment gates. `/health` remains the ASP.NET Core health-check endpoint. See [ADR-005](../../specs/docs/05-architecture/adr/ADR-005-controller-based-api.md).
