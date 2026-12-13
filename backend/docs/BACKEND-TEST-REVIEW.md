# Backend Cross-Feature Test Review

**Review date:** 2026-12-14  
**Scope:** Backend quality validation for the approved implementation slices. This is a test-evidence review, not a production-readiness certification.

## Executive summary

| Result | Evidence |
|---|---|
| ✅ Build | `dotnet build` succeeded with 0 warnings and 0 errors. |
| ✅ Full test suite | 43 unit tests and 47 integration-project tests passed; 0 failed and 0 skipped when run with the dedicated PostgreSQL test connection. |
| ✅ PostgreSQL persistence | Aggregate round-trip, foreign-key transaction rollback, and optimistic concurrency tests ran against the configured PostgreSQL test database. |
| ✅ Financial domain | 22 `FinancialValueObjectTests` cases passed. They validate representation and invariants, not an outstanding-liability formula. |
| ✅ EF model drift | `dotnet ef migrations has-pending-model-changes` reported no model changes. |
| ✅ Canonical contract mirror | Canonical and backend OpenAPI files are byte-identical (SHA-256 `771B3941DFB9FA59124E3BB69FA9FEBB7F041122542B8CB4AD9F4D105D1AD1D3`). |
| ⚠️ Formatting | SDK style verification passed. Full CSharpier check reports three files that are not formatted; no files were formatted in this read-only review. |
| ⚠️ Remaining validation gaps | Application-only tests, several persistence/security failure paths, full OpenAPI lint/conformance, and integration-test isolation need follow-up. |

The first default `dotnet test` run passed the 43 unit tests and six non-database integration tests, but skipped 41 PostgreSQL-gated tests because `ConnectionStrings__ClaimsDatabase` was unset. The suite was then rerun with that variable set only for the test process from the ignored local configuration, targeting the dedicated `protectyou_claims_test` database. The final result is the 90 passing tests above. No credentials are recorded here.

## Scope and source hierarchy

The review covers BE-03 Claims Persistence, BE-04 Claims Query APIs, BE-05 Claim Lifecycle Management, BE-07 Claim Document Management, and BE-08 Repairer Communications within their approved scopes. It also checks the approved BE-06 safe financial slice: currency-aware persisted values and projections, without an unapproved liability formula or cross-currency aggregate.

Sources reviewed:

- [Backend implementation specification](BACKEND-IMPLEMENTATION-SPEC.md)
- [Backend instructions](../AGENTS.md)
- [Requirements catalogue](../../specs/docs/01-requirements/REQUIREMENTS.md)
- [User stories and acceptance criteria](../../specs/docs/01-requirements/USER-STORIES-AND-ACCEPTANCE.md) — these criteria are initial candidates unless separately approved in a feature scope
- [Claim lifecycle](../../specs/docs/02-domain/CLAIM-LIFECYCLE.md)
- [Test strategy](../../specs/docs/08-quality/TEST-STRATEGY.md)
- [Requirements traceability matrix](../../specs/docs/08-quality/TRACEABILITY-MATRIX.md)
- [Canonical OpenAPI](../../specs/docs/06-api/openapi.yaml)
- [Threat model](../../specs/docs/07-security/THREAT-MODEL.md)

The checkout already contained uncommitted edits to the communications controller and its integration test. They were not changed during this review and were included in the validation run. Documentation changes made for this deliverable are limited to this report and the AI Working Journal entry.

## Backend test pyramid

```mermaid
flowchart BT
    unit["Domain / unit<br/>43 passed<br/>22 financial cases"]
    app["Application / use case<br/>0 isolated tests"]
    integration["API + persistence integration<br/>47 passed<br/>41 PostgreSQL-gated"]
    e2e["Browser E2E<br/>0 · outside backend suite"]

    unit --> app --> integration --> e2e
    detail["Integration breakdown:<br/>43 API/contract · 3 direct persistence · 1 local storage"]
    detail -.-> integration

    classDef strong fill:#dff3e4,stroke:#27864a,color:#163d24
    classDef gap fill:#fff0d6,stroke:#b87500,color:#4d3100
    class unit,integration strong
    class app,e2e gap
```

> **How to read the counts:** The 43 API/contract cases include 38 PostgreSQL-backed workflows and five host/metadata checks. The integration total also includes three direct PostgreSQL persistence cases and one local-storage adapter case. Thus, the 41 PostgreSQL-gated tests are three persistence tests plus 38 API/workflow tests; layer counts overlap and should not be added together.

| Layer | Current evidence | Assessment |
|---|---|---|
| **Domain / unit** | 43 tests in [UnitTests](../tests/ProtectYou.Claims.UnitTests/). Lifecycle transitions, invalid transitions, version checks, aggregate ownership, UTC rules, currency shape, decimal precision and mixed-currency rejection are exercised. | Healthy base for currently modeled invariants. Financial calculations are intentionally absent because their formula and eligibility rules are unapproved. |
| **Application / use case** | No dedicated application test project; the unit-test project references only Domain. Application flows are exercised through the API test host and PostgreSQL. | Missing isolation: use-case behavior is coupled to database-backed HTTP tests, making narrow failure diagnosis and fast application-level testing harder. |
| **Persistence / integration** | Three direct PostgreSQL tests in [ClaimsPersistenceTests](../tests/ProtectYou.Claims.IntegrationTests/ClaimsPersistenceTests.cs), plus PostgreSQL-backed workflow tests that exercise persistence through HTTP. | Round-trip, one FK-triggered `SaveChanges` rollback and a stale EF concurrency token are tested. Several relational constraints and fresh-database migration behaviors are not asserted directly. |
| **API / contract integration** | 47 integration-project tests overall, including claims queries, lifecycle, communications, document workflows, workbench summary, health/error responses and selected generated OpenAPI assertions. | Strong vertical coverage across currently implemented routes. OpenAPI checks validate selected generated operations/schemas, not full canonical-file conformance. |
| **End-to-end / browser** | Not applicable to this backend-only review; no browser workflow tests are in the backend solution. | Frontend and cross-browser behavior remain outside this report. |
| **Non-functional / security** | Authorization-scope, Development-only route-gating, upload validation, safe download headers, error shape, transaction-failure and concurrency scenarios are represented in integration tests. | Production authentication is not implemented by approved scope. No rate-limit, malware-scanning, or production identity tests are claimed. |

### Coverage inventory

| Category requested | Evidence and result |
|---|---|
| Domain unit tests | 43/43 passed. `ClaimAggregateTests` covers approved lifecycle paths, rejected transitions, reasons, stale versions and aggregate ownership. |
| Application tests | Use cases are reached by HTTP integration tests. **No isolated application-service test suite exists.** |
| Persistence integration | 3 direct PostgreSQL persistence tests passed; additional API tests persist and query claims, events, communications, documents and exposure snapshots. |
| API integration and response schemas | Database-backed API tests and non-database scaffold tests passed. Selected OpenAPI operation IDs, response codes, parameters and schema properties are asserted against `/openapi/v1.json`. |
| Financial tests | 22 focused value-object test cases passed, plus PostgreSQL precision/time round-trip and API projection tests in the integration suite. No liability formula test is appropriate until product decisions approve the formula and inputs. |
| Document upload/retrieval | Tests cover accepted signed content, list/download, unsafe display name normalization, spoofed/unsupported files, over-limit file, claim/document scope, safe response headers, partial local storage writes and metadata-save compensation. |
| Security regression | Tests cover assigned-claim isolation, Production route absence, invalid query/request fields, spoofed files, size rejection and download `nosniff`/attachment behavior. This validates the approved local demo boundary, not production authentication. |
| Concurrency and failure | Tests cover stale EF updates, competing lifecycle HTTP updates, status/event rollback on event-insert failure, document metadata failure compensation, and local storage partial-write cleanup. |
| OpenAPI | Backend mirror matches canonical OpenAPI byte-for-byte; generated API schema assertions passed in the full integration run. No standalone OpenAPI parser/linter or complete canonical-versus-generated diff was run. |

## Approved requirement traceability

| Approved slice / requirement | Test evidence | Review result and uncovered acceptance evidence |
|---|---|---|
| **BE-03 / FR-003, FR-006, FR-007, FR-012, FR-013; NFR-004, NFR-005, NFR-010** — persistence mappings, relationships, exact decimals/UTC, transaction atomicity, concurrency and metadata-only documents | `Aggregate_RoundTripsMetadataEventsUtcAndFinancialPrecision`, `SaveChanges_IsAtomicWhenClaimantForeignKeyFails`, `VersionConcurrencyToken_RejectsAStaleAggregateUpdate`; EF model drift command | Core round-trip, atomicity and concurrency scenarios passed. No direct DB tests assert each check constraint/delete behavior, prove binary content is absent from the schema, or migrate a newly created empty database twice. |
| **BE-04 / FR-001, FR-002, FR-009; AC-001–007; NFR-006, NFR-010** — query filters, paging, details, ETag, errors and Development-only scope | `ClaimsQueryApiTests` covers assigned scope, defaults, filters, wildcard escaping, sorting/tie-breaker, validation, detail, ETag, missing/unassigned scope, route gating and selected OpenAPI schemas | API behavior was exercised against PostgreSQL. AC-004 query projection/N+1 behavior is not measured by query-count assertions or SQL instrumentation; cancellation propagation is not explicitly tested. |
| **BE-05 / FR-003, FR-011; AC-008–011; NFR-004** — status transitions, event history, stale version handling | `ClaimAggregateTests`; `ClaimLifecycleApiTests` covers valid/declined paths, invalid transition no-mutation, missing/out-of-scope IDs, malformed `If-Match`, concurrent updates and failed event persistence | Core lifecycle and resilience cases passed. No isolated application-command test layer exists; approved transition tests remain at domain and HTTP/persistence layers. |
| **BE-06 safe slice / FR-007; AC-018–020; NFR-005** — currency and as-of context, no mixed-currency computation | `FinancialValueObjectTests`, persistence round-trip, `WorkbenchSummaryApiTests` and query projection tests | Implemented invariants and projections passed. Outstanding-liability calculation, status eligibility, stale threshold, FX conversion and caseload financial totals remain unapproved and are therefore **not implemented or claimed as tested**. |
| **BE-07 / FR-004, FR-012; AC-012–015, AC-021–022; NFR-007** — private upload/list/download, validation, authorization and safe errors | `ClaimDocuments_*` methods in `ClaimsQueryApiTests`, including the storage-compensation and private authorized content scenarios | Major positive, negative, scope, header and metadata-failure flows passed. Missing: empty/malformed upload coverage, exact 10 MiB boundary, API-level storage-write failure/no-metadata assertion, compensation-failure/log assertion, cancellation, and proof that download filename headers remain safe for hostile display values. |
| **BE-08 / FR-005, FR-013; AC-016–017; AC-021–022** — internal repairer communication records and scoped history | `ClaimCommunicationApiTests` covers OpenAPI fields, create/list, chronological ordering, default occurrence time, validation, missing/out-of-scope claims and Production route absence | Record-only behavior is explicit and `deliveryStatus` is omitted. No injected persistence failure verifies the communication row and claim-version update are atomic; equal-time ordering by ID and cancellation are not explicitly asserted. |
| **Cross-cutting / AC-022–023; NFR-010** — Problem Details, error correlation, negative and concurrency coverage | Invalid query/request tests; lifecycle failure test; scaffold unmatched-route Problem Details test | Error shapes and key failure cases passed. There are no explicit API tests for database unavailability, transient database failures, or logging redaction under failure. |

### Traceability observations

- The traceability matrix still labels some BE-03 evidence as pending despite the tests having run, and does not provide a BE-05 API acceptance table or a BE-08 acceptance-evidence table. This is a documentation gap, not evidence that the feature tests failed.
- Current test names and approved-scope acceptance criteria are discoverable in the implementation specification and test files, but there is no automated requirement-ID-to-test mapping or enforcement that every approved criterion has evidence.
- The test strategy's “minimum assessment test scenarios” include UI states and accessibility; those are outside the backend repository and are not represented as backend passes.

## Findings and recommended follow-up

### Medium — PostgreSQL tests silently skip when the connection variable is absent

`PostgreSqlFactAttribute` marks each PostgreSQL test skipped when `ConnectionStrings__ClaimsDatabase` is unset. The first plain `dotnet test` therefore returned success while skipping 41 of 47 integration-project tests.

**Evidence:** Initial run: 43 unit passed; integration project 6 passed, 41 skipped, 0 failed. With the dedicated connection set: 43 unit and 47 integration passed, 0 skipped.  
**Next action:** CI/release validation should require a dedicated PostgreSQL test connection and fail the job if PostgreSQL-backed tests are skipped.

### Medium — Application use cases lack an isolated test layer

The unit-test project references only the Domain assembly. Application behavior is exercised from API integration tests against PostgreSQL, but there are no focused tests around use-case orchestration, validation branches, cancellation, or dependency failures.

**Next action:** After approval, add focused application tests for important orchestration and failure cases, keeping integration tests for persistence/provider behavior.

### Medium — Persistence constraints and clean migration lifecycle are under-asserted

The three direct persistence tests verify representative round-trip, FK atomicity and concurrency behavior. They do not directly assert all approved status/direction/size/version/currency constraints or delete behaviors. The migration command reported no pending model changes, but that is not proof of clean-database migration repeatability.

**Next action:** After approval, add targeted database constraint and fresh-database migration tests; do not broaden schema rules beyond the approved BE-03 criteria.

### Medium — Transaction and storage failure coverage is uneven

Lifecycle event insertion and document metadata persistence failures are injected and verified. Communications have no failure-injection test for atomic claim-version/communication persistence. Document storage partial-write cleanup is tested directly, but there is no API workflow asserting a storage write failure leaves no metadata; compensation-failure logging and cancellation are also unverified.

**Next action:** After approval, add narrowly scoped failure-injection tests for the uncovered BE-07/BE-08 paths, asserting both persisted state and safe operational logging.

### Medium — OpenAPI validation is selected-schema validation, not full contract conformance

The canonical and backend mirror hashes match. Runtime tests assert selected generated operations and schema shapes, but there is no configured standalone YAML/OpenAPI lint command, and no full diff checks that all canonical operations, parameters, constraints and responses match the generated API.

**Next action:** After approval, select a repository-supported OpenAPI validator and add a reproducible contract check; validate the canonical source and provider output without modifying contract definitions.

### Low — Integration fixtures accumulate data in a shared dedicated database

The integration fixture seeds synthetic rows using unique markers but does not remove them after each test or reset the test database. This can grow the database and weaken isolation over repeated/parallel test runs; the current single run passed.

**Next action:** Consider isolated schemas/containers or deterministic cleanup after confirming all test fixtures use only the dedicated test database.

### Low — CSharpier reports formatting drift

`dotnet csharpier check .` reported three unformatted files: `tests/ProtectYou.Claims.IntegrationTests/WorkbenchSummaryApiTests.cs`, `src/ProtectYou.Claims.Infrastructure/Persistence/ClaimsLifecycleService.cs`, and `tests/ProtectYou.Claims.IntegrationTests/ClaimLifecycleApiTests.cs`. No application code was modified or formatted during this initial review.

**Next action:** Review the existing diff and formatting ownership, then apply CSharpier only with approval; do not reformat unrelated files silently.

## Explicitly out of scope or not established

- Production authentication/authorization is not implemented; business endpoints using the demo adjuster remain Development-only. Tests confirm route absence outside Development, not production identity behavior.
- Liability formulas, eligibility, cross-claim financial aggregation, stale thresholds, FX conversion, and currency minor-unit rules are unapproved. Their absence is a product decision, not a test failure.
- Malware scanning/quarantine, retention/deletion policy, production object storage, rate limiting, and production security certification are not established by this test run.
- No repeat-run stability study, coverage percentage, SAST/secret-history scan, or browser end-to-end execution was performed as part of this review.

## Commands and actual results

Executed from `backend/` with .NET SDK `10.0.405` and target framework `net10.0`:

| Command | Actual result |
|---|---|
| `dotnet restore` | `All projects are up-to-date for restore.` |
| `dotnet build` | `Build succeeded. 0 Warning(s), 0 Error(s).` |
| `dotnet test` (without DB connection) | Unit: `Failed: 0, Passed: 43, Skipped: 0, Total: 43`; Integration: `Failed: 0, Passed: 6, Skipped: 41, Total: 47`. |
| `dotnet test` (with process-scoped connection to dedicated `protectyou_claims_test`) | Unit: `Failed: 0, Passed: 43, Skipped: 0, Total: 43`; Integration: `Failed: 0, Passed: 47, Skipped: 0, Total: 47`. |
| `dotnet test tests\ProtectYou.Claims.UnitTests\ProtectYou.Claims.UnitTests.csproj --filter "FullyQualifiedName~FinancialValueObjectTests"` | `Failed: 0, Passed: 22, Skipped: 0, Total: 22`. |
| `dotnet ef migrations has-pending-model-changes --project src\ProtectYou.Claims.Infrastructure\ProtectYou.Claims.Infrastructure.csproj --startup-project src\ProtectYou.Claims.Api\ProtectYou.Claims.Api.csproj --no-build` | `No changes have been made to the model since the last migration.` |
| `dotnet format style ProtectYou.Claims.sln --verify-no-changes --no-restore` | Exit code 0; no diagnostics. |
| `dotnet csharpier check .` | Exit code 1; three formatting findings listed above. |
| SHA-256 comparison of canonical and backend mirror | Both `771B3941DFB9FA59124E3BB69FA9FEBB7F041122542B8CB4AD9F4D105D1AD1D3`; byte-identical. |
| `git diff --check` | No whitespace errors; Git warned that the journal's LF endings will be converted to CRLF on a future write. |

The database-enabled rerun used existing ignored `backend/.env` values only within the test process and targeted the dedicated local PostgreSQL database. No credentials or database values are included in this report.

## Approval gate

This is the initial review and documentation pass requested by the user. No application code, tests, or canonical contract were changed to address the findings. The findings above are ready for prioritization and approval before any fixes are implemented. No commit was created.
