# FE-03 API Integration Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Use the available Development backend for claims workbench screens, add the approved market reference endpoint, and verify frontend requests against actual backend routes.

**Architecture:** Keep `ClaimsDataProvider` as the frontend boundary and use its typed `HttpClient` implementation in the Development environment. Implement `GET /api/v1/markets` as an Application query backed by distinct market codes on claims assigned to the fixed Development demo adjuster; use each code as its display name and omit unavailable currency/locale values. Do not change canonical OpenAPI or the existing backend upload route.

**Tech Stack:** Angular 22, TypeScript, RxJS, ASP.NET Core MVC, EF Core, PostgreSQL, Vitest, xUnit.

**Spec:** Approved FE-03 request and the canonical OpenAPI v0.1.0 at `specs/docs/06-api/openapi.yaml`; backend market response follows its `Market` schema.

## Global Constraints

- Do not modify the canonical OpenAPI or its mirrors.
- Do not invent market names, currencies, locales, exposure formulas, or backend behavior.
- Backend business routes remain Development-only and use the fixed demo adjuster.
- Use only backend routes that exist; document the upload-route mismatch with canonical OpenAPI.
- Keep synthetic data clearly identified and never present it as backend data.
- Do not commit changes automatically.

## Review Focus

- Market listing must include only distinct codes from assigned claims and must not expose other adjusters' markets; test scope and deduplication in `MarketsApiTests`.
- An adjuster with no claims must receive an empty market list; test the query service with a unique, unseeded adjuster in `MarketsApiTests`.
- Production must not map the Development demo market route; test the route gate in `MarketsApiTests`.
- Dashboard market counts must include claims beyond the first 100-row page without using mock data; test multiple pages in `workbench-home.component.spec.ts`.
- HTTP request paths, query parameters, concurrency headers, multipart fields, blob responses, and Problem Details errors must match actual backend behavior; test them in `api-claims-data-provider.spec.ts`.

---

### Task 1: Add assigned-claim market reference endpoint

**Files:**
- Create: `backend/src/ProtectYou.Claims.Application/Markets/MarketsQueryContracts.cs`
- Create: `backend/src/ProtectYou.Claims.Infrastructure/Persistence/MarketsQueryService.cs`
- Create: `backend/src/ProtectYou.Claims.Api/Markets/MarketsController.cs`
- Modify: `backend/src/ProtectYou.Claims.Api/Program.cs` (OpenAPI Problem Details metadata)
- Modify: `backend/src/ProtectYou.Claims.Infrastructure/Persistence/ClaimsPersistenceServiceCollectionExtensions.cs`
- Create: `backend/tests/ProtectYou.Claims.IntegrationTests/MarketsApiTests.cs`
- Modify: `backend/tests/ProtectYou.Claims.IntegrationTests/ClaimsQueryApiTests.cs` (test fixture helper for a query-only empty assigned scope)
- Create: `backend/Markets.http`

**Interfaces:**
- Produces `IMarketsQueryService.GetAsync(string adjusterId, CancellationToken cancellationToken)`, returning `Task<IReadOnlyList<MarketResponse>>`.
- `MarketResponse` contains required `Code` and `DisplayName` fields only; both use the persisted market code.
- The MVC route is `GET /api/v1/markets`, operation ID `listMarkets`, scoped to `ClaimsDemoIdentity.AdjusterId`.

- [ ] **Step 1: Write failing PostgreSQL API tests** for distinct assigned market codes, code-as-display-name with no invented metadata, Production route gating, and the canonical OpenAPI operation/error response.
- [ ] **Step 2: Run the focused market tests** and verify they fail because the route is not mapped.
- [ ] **Step 3: Add the application contract, then write and run a failing query test** for an unseeded adjuster before implementing the EF Core distinct-code query, controller, and DI registration. Do not add a market table, seed data, or migration.
- [ ] **Step 4: Run the focused market tests** and verify all response, scope, and environment assertions pass.

### Task 2: Switch frontend to API and add HTTP contract tests

**Files:**
- Modify: `frontend/src/environments/environment.ts`
- Modify: `frontend/proxy.conf.json`
- Modify: `frontend/src/app/features/claims/data-access/api-claims-data-provider.ts`
- Create: `frontend/src/app/features/claims/data-access/api-claims-data-provider.spec.ts`
- Modify: `frontend/README.md`

**Interfaces:**
- Keep the existing `ClaimsDataProvider` public API and `/api/v1` base path.
- Development uses `ApiClaimsDataProvider`; proxy target matches backend launch profile port `5272`.
- Upload remains `POST /api/v1/claims/{claimId}/documents`, the route implemented by the backend.

- [ ] **Step 1: Write failing `HttpTestingController` tests** for summary/list/detail/markets/events/documents/communications/status routes, query parameters, ETag and If-Match, multipart upload, blob download, and Problem Details errors.
- [ ] **Step 2: Run the focused provider tests** and verify the missing-response-body case fails; the request-mapping cases also establish coverage for existing transport behavior.
- [ ] **Step 3: Set Development to API mode, correct the proxy target, and harden response-body mapping** so an unexpected empty successful response raises an explicit error rather than relying on a non-null assertion.
- [ ] **Step 4: Run the provider tests** and verify exact request shapes, headers, response mapping, and error mapping.

### Task 3: Load complete API-backed dashboard market counts

**Files:**
- Modify: `frontend/src/app/features/workbench/workbench-home/workbench-home.component.ts`
- Modify: `frontend/src/app/features/workbench/workbench-home/workbench-home.component.spec.ts`

**Interfaces:**
- Dashboard market counts continue to derive from the existing paged claims-list operation; `GET /markets` supplies market filter reference values, not claim counts.
- Page requests use the contract maximum `pageSize: 100` and stop when `totalCount` is reached.
- Existing loading, error, and component-destruction behavior remains intact.

- [ ] **Step 1: Add a component test** with more than 100 assigned claims and assert the dashboard counts all pages.
- [ ] **Step 2: Run the focused test** and verify API mode currently leaves market counts empty.
- [ ] **Step 3: Fetch subsequent claim pages sequentially with cancellation-safe RxJS composition** and aggregate only returned backend claims.
- [ ] **Step 4: Run dashboard tests** and verify both one-page and multi-page market counts, errors, and teardown behavior.

### Task 4: Document integration mappings and verify

**Files:**
- Create: `frontend/docs/API-INTEGRATION.md`
- Modify: `frontend/README.md`
- Modify: `specs/docs/09-governance/AI-WORKING-JOURNAL.md`

- [ ] **Step 1: Document endpoint mappings, Development configuration, Problem Details handling, remaining mock-only behavior, Development authentication gate, and the canonical/backend upload-route mismatch.**
- [ ] **Step 2: Run frontend build, tests, lint, and declared formatter checks.**
- [ ] **Step 3: Run backend formatter checks, build, and the focused PostgreSQL-backed market API test; run broader tests where the configured test database is available.**
- [ ] **Step 4: Record exact executed commands and results in the AI Working Journal; leave canonical specifications and contract snapshots unchanged.**
