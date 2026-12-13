# Requirements Traceability Matrix

Fill implementation and test links as repositories are developed. A blank cell is an outstanding traceability item, not implied completion.

| Requirement | Acceptance criteria | Spec/design | Frontend area | Backend area | Test evidence |
|---|---|---|---|---|---|
| FR-001 | AC-001–004 | UX-001, HLD | caseload | claims query | Pending |
| FR-002 | AC-005–007 | UX-002, domain model | claim overview | claim detail query | Pending |
| FR-003 | AC-008–011 | claim lifecycle, sequence diagram | status dialog | status command/policy | Pending |
| FR-004 | AC-012–015 | document upload sequence, threat model | document uploader | documents module/storage | Pending |
| FR-005 | AC-016–017 | UX-005 | communication feature | communications module | Pending |
| FR-007 | AC-018–020 | exposure domain model | exposure panel | per-claim exposure query; workload summary | `FinancialValueObjectTests`, `ClaimsQueryApiTests`, `WorkbenchSummaryApiTests` (execution pending) |
| FR-009 | AC-003 | UX-001, API contract | caseload filters | paged claims query | Pending |
| FR-010 | AC-004, AC-024 | UX spec, error guidelines | shared states | Problem Details | Pending |
| NFR-004 | AC-010 | ADR/status sequence | stale data UX | concurrency handling | Pending |
| NFR-007 | AC-013–015 | security architecture | upload UI | private storage validator | Pending |
| NFR-010 | AC-023 | test strategy | frontend tests | backend tests | Pending |

## BE-02 domain-model evidence

| Requirement | Acceptance criteria | Backend area | Test evidence | Scope note |
|---|---|---|---|---|
| FR-003 | AC-008–011 | Claim lifecycle and expected-version checks | `ClaimAggregateTests` covers the approved transition graph, rejection paths, version conflicts and status history | Persistence atomicity remains pending |
| FR-004 | AC-012–015 | Claim-owned document metadata | `ClaimAggregateTests` covers ownership and the non-negative size boundary | Upload, storage and authorization remain pending |
| FR-005 | AC-016–017 | Claim communication record | Communication direction, channel and ownership are modeled | Endpoint behavior remains pending |
| FR-006 | Assessment guiding question | Claim, Claimant, Policy, ClaimEvent and ClaimDocument | `ClaimAggregateTests` plus `DomainBoundaryTests` | Persistence and API integration remain pending |
| FR-007 | AC-018–020 | Exposure snapshot and currency-consistent amounts | `ClaimAggregateTests` covers mixed-currency rejection; `FinancialValueObjectTests` covers currency shape and exact decimal storage bounds | Supplied measures are preserved; outstanding formula, status treatment, staleness and caseload aggregation remain unapproved |

## BE-03 persistence acceptance traceability

| Acceptance criterion | Requirements | Backend implementation | Verification evidence |
|---|---|---|---|
| BE03-AC-001 — EF Core context maps the approved claim entities and relationships in Infrastructure | FR-003, FR-006, FR-012, FR-013 | `ClaimsDbContext`, entity configurations, claimant join table | PostgreSQL persistence integration tests; pending execution where PostgreSQL is unavailable |
| BE03-AC-002 — relational constraints and indexes protect keys, references and supported query paths without inventing claim-reference uniqueness scope | FR-006, FR-012, FR-013 | EF configurations and initial migration | Migration review and database integrity tests |
| BE03-AC-003 — financial amounts retain decimal precision and timestamps persist as UTC instants | FR-007, NFR-005 | Exposure complex-type mappings | PostgreSQL round-trip precision and UTC assertions |
| BE03-AC-004 — stale claim mutations are rejected and claim status plus event persist atomically | FR-003, FR-011, NFR-004 | `Claim.Version` concurrency token and one `SaveChanges` unit | PostgreSQL atomicity and concurrency tests |
| BE03-AC-005 — relational document records contain metadata and storage references only | FR-004, FR-012, NFR-007 | Claim document configuration | Migration inspection confirms no binary column |
| BE03-AC-006 — local PostgreSQL uses Docker Compose and external credentials | NFR-001 | `backend/docker-compose.yml`, ignored `.env` and user-secrets/environment configuration | Compose startup and migration application; pending because Docker is unavailable in this environment |
| BE03-AC-007 — migrations are repeatable and PostgreSQL integration tests cover persistence/integrity | NFR-010 | Initial EF migration and integration tests | `dotnet ef migrations has-pending-model-changes`; database execution pending |

## BE-04 claims query API acceptance traceability

| Acceptance criterion | Requirements | Backend implementation | Verification evidence |
|---|---|---|---|
| BE04-AC-001 — `GET /claims` returns a page scoped to the Development demo adjuster | FR-001, FR-009 | Claims query endpoint and `IClaimsQueryService` | PostgreSQL HTTP integration tests |
| BE04-AC-002 — contract filters, defaults, page bounds and sort values are validated and applied | FR-009 | Query parameter validator and EF Core filters/order | PostgreSQL HTTP filtering, sorting and invalid-query tests |
| BE04-AC-003 — `GET /claims/{claimId}` returns available contract detail and version ETag; unavailable optional values are omitted | FR-002, AC-005–007 | Projection over ClaimsDbContext | Detail schema, ETag, exposure and not-found integration tests |
| BE04-AC-004 — reads are async, cancellation-aware, projected and free of per-record follow-up queries | NFR-010 | Application query contract and Infrastructure query service | Review plus PostgreSQL integration tests |
| BE04-AC-005 — read routes are unavailable outside Development until authentication is configured | NFR-006 | Environment-gated route mapping | Production-environment route-gating integration test |

## BE-06 liability exposure — implementation evidence and open decisions

The 2026-12-14 BE-06 implementation request authorized the supported slice of financial validation, currency-aware representation, per-claim exposure projection and dashboard aggregation. The backend validates exact `numeric(28,8)` representability and the canonical currency-code shape, preserves reserve/paid/recovery separately, and returns the latest persisted per-claim snapshot with currency and `asOf`. The canonical `GET /workbench/summary` operation now returns adjuster-scoped total claims and counts by the approved lifecycle statuses. Its optional financial `exposure` is omitted: no outstanding-liability formula, claim-status financial eligibility, cross-claim financial aggregation scope, stale threshold or FX conversion strategy is approved, and the single-currency `WorkbenchSummary.exposure` cannot safely represent a multi-currency caseload. Unit and integration test sources cover the implemented invariants and API behavior; runtime execution remains pending in the current environment. See `backend/docs/BE-06-LIABILITY-EXPOSURE-SPECIFICATION-GAPS.md` for the detailed decision register.

## BE-07 claim document management — approved acceptance traceability

| Acceptance criterion | Requirements | Backend implementation | Verification evidence |
|---|---|---|---|
| BE07-AC-001 — assigned-claim scope is checked before upload, list or download | FR-004, AC-021 | Development demo adjuster authorization | PostgreSQL HTTP authorization tests |
| BE07-AC-002 — configured allowlist and detected signatures reject spoofed/unsupported files; 10 MiB limit enforced | AC-013, NFR-007 | Upload validator and request limits | HTTP invalid-signature, MIME spoof and size boundary tests |
| BE07-AC-003 — opaque generated storage keys, private root and safe filename handling prevent traversal | AC-015, NFR-007 | Private local storage adapter | Hostile filename and storage containment tests |
| BE07-AC-004 — metadata is associated with claim and content remains outside database | FR-004, FR-012, AC-012 | Document metadata persistence and claim FK | PostgreSQL upload/list integration tests |
| BE07-AC-005 — failed metadata save compensates private storage write | AC-014 | Upload orchestration compensation | Failure-injection storage/database tests |
| BE07-AC-006 — document download verifies claim ownership and emits safe attachment headers | FR-004, AC-015, AC-021 | Canonical authorized download operation | Cross-claim, missing resource and header tests |
| BE07-AC-007 — operations match canonical OpenAPI and Problem Details format | NFR-002, AC-022 | Provider API and synchronized contract | OpenAPI schema and HTTP error contract tests |

**Approval:** User approved the BE-07 decisions and scope on 2026-12-14. Malware scanning, retention/deletion policy, and production authentication/storage remain open/out of scope.

**Verification:** `dotnet build` passed with 0 warnings/errors; 42 unit and 41 PostgreSQL integration tests passed. Coverage includes file spoof/size rejection, traversal-like display names, private-storage partial-write cleanup, claim-scope enforcement, database-failure compensation, safe download headers and OpenAPI schemas.
