# Requirements Traceability Matrix

Fill implementation and test links as repositories are developed. A blank cell is an outstanding traceability item, not implied completion.

| Requirement | Acceptance criteria | Spec/design | Frontend area | Backend area | Test evidence |
|---|---|---|---|---|---|
| FR-001 | AC-001–004 | UX-001, HLD | caseload | claims query | Pending |
| FR-002 | AC-005–007 | UX-002, domain model | claim overview | claim detail query | Pending |
| FR-003 | AC-008–011 | claim lifecycle, sequence diagram | status dialog | status command/policy | Pending |
| FR-004 | AC-012–015 | document upload sequence, threat model | document uploader | documents module/storage | Pending |
| FR-005 | AC-016–017 | UX-005 | communication feature | communications module | Pending |
| FR-007 | AC-018–020 | exposure domain model | exposure panel | exposure query | Pending |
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
| FR-007 | AC-018–020 | Exposure snapshot and currency-consistent amounts | `ClaimAggregateTests` covers mixed-currency rejection | Formulas and read model remain pending |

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
| BE04-AC-001 — `GET /claims` returns a page scoped to the Development demo adjuster | FR-001, FR-009 | Claims query endpoint and `IClaimsQueryService` | Added `ListClaims_ReturnsOnlyAssignedClaimsWithContractEnvelope` and `ListClaims_UsesContractDefaults`; execution pending because the authoring environment has no .NET SDK. |
| BE04-AC-002 — contract filters, defaults, page bounds and sort values are validated and applied | FR-009 | Query parameter validator and EF Core filters/order | Added search/filter, wildcard-escaping, reported/activity sorting, pagination and invalid-query integration cases; execution pending because the authoring environment has no .NET SDK. |
| BE04-AC-003 — `GET /claims/{claimId}` returns available contract detail and version ETag; unavailable optional values are omitted | FR-002, AC-005–007 | Projection over ClaimsDbContext and contract-aligned response schemas | Added detail/ETag, omitted-optional-fields, missing/unassigned-ID and OpenAPI schema assertions for canonical properties and required sets; execution pending because the authoring environment has no .NET SDK. |
| BE04-AC-004 — reads are async, cancellation-aware, projected and free of per-record follow-up queries | NFR-010 | Application query contract and Infrastructure query service | Async query contracts and cancellation propagation are present; projections and bounded batch exposure loading were reviewed statically. PostgreSQL execution/query-plan evidence remains pending. |
| BE04-AC-005 — read routes are unavailable outside Development until authentication is configured | NFR-006 | Environment-gated route mapping | Existing Production route-gating integration test retained; execution pending because the authoring environment has no .NET SDK. |

## BE-05 claim lifecycle management acceptance traceability

| Acceptance criterion | Requirements | Backend implementation | Verification evidence |
|---|---|---|---|
| BE05-AC-001 — only approved lifecycle statuses and transition edges can be applied | FR-003, AC-008–009 | Existing `Claim.ChangeStatus` domain transition guard reused by `IClaimLifecycleService` | Domain transition unit tests already cover the approved path and invalid transitions; BE-05 HTTP integration tests exercise the full approved path and a rejected transition. Execution pending because the authoring environment has no .NET SDK. |
| BE05-AC-002 — status update requires the current claim ETag and returns canonical success/conflict responses | FR-003, AC-008, AC-010, NFR-004 | `PATCH /claims/{claimId}/status`, strict strong `If-Match` parsing, EF version concurrency token | Added tests for malformed/missing ETags and competing requests; PostgreSQL execution pending because the authoring environment has no .NET SDK and no configured test database. |
| BE05-AC-003 — claim status and its audit event persist atomically | FR-003, AC-008, AC-011 | `ClaimsLifecycleService` wraps aggregate update and event insert in one PostgreSQL transaction and one `SaveChangesAsync` | Added failure-injection trigger test asserting both status/version rollback and absence of the event; execution pending. |
| BE05-AC-004 — audit history is retrievable and scoped to the assigned adjuster | FR-003, AC-011 | `GET /claims/{claimId}/events` projects persisted `ClaimEvent` records to canonical `ClaimEvent[]` | Added history, missing-claim and unassigned-claim API coverage; execution pending. |
| BE05-AC-005 — lifecycle operations match canonical OpenAPI without modifying endpoint definitions | FR-003, AC-008–011 | API route metadata and generated OpenAPI transformers for `updateClaimStatus` and `listClaimEvents` | Added assertions for operation IDs, required `If-Match`, response sets and event operation metadata; execution pending. |
