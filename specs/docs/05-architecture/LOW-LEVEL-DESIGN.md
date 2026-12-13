# Low-Level Design

## Backend module layout (proposed)

- `Claims`: Claim aggregate, status transition policy, commands/queries and API endpoints.
- `Documents`: file validation, metadata, storage provider interface and upload orchestration.
- `Communications`: communication record lifecycle and persistence.
- `Exposure`: exposure DTOs, currency-aware calculations only after formula approval.
- `Markets`: market reference data and display metadata.
- `Shared`: Problem Details, clock abstraction, correlation ID, result/validation primitives.

Avoid creating a shared "Common" project containing domain logic. Shared code must be genuinely cross-cutting.

## Dependency direction

API endpoints depend on application services. Application services depend on domain abstractions and repository/storage ports. Infrastructure implements persistence and storage adapters. Domain must not depend on ASP.NET Core, EF Core, or vendor SDKs.

## Frontend layout (proposed)

- `core`: app shell, route guards, interceptors, error handling, configuration.
- `shared`: presentational components, pipes, directives and shared types.
- `features/caseload`
- `features/claim-detail`
- `features/claim-activity`
- `features/documents`
- `features/communications`
- `features/status-change`
- `data-access`: generated or contract-aligned API clients and query state.
- `design-system`: tokens and reusable UI patterns.

Keep feature state close to the feature. Adopt RxJS for asynchronous streams and Angular Signals for local synchronous view state where appropriate; do not introduce a global state framework without demonstrated need.

## API design

- Versioned base path `/api/v1`.
- Resource-oriented routes.
- BE-04 list/detail reads use an Application query contract and Infrastructure projections; the API does not return tracked entities.
- DTOs are separate from EF entities/domain objects.
- Consistent RFC 9457 Problem Details responses.
- Paging parameters have documented defaults and maximums.
- Use ETags/`If-Match` for concurrency where supported.
- Dates/times use ISO 8601 UTC instants; market-local display is a frontend formatting concern.
- Monetary amounts use decimal precision and ISO currency code; never binary floating point.

## Persistence

- PostgreSQL with the EF Core provider is the approved BE-03 baseline; EF mappings and migrations live in backend Infrastructure.
- Store claims and claim-owned events, document metadata, communications and exposure snapshots with foreign keys to the claim. Restrict deletion where it would erase history or metadata.
- Store claimant references in a join table with FKs to claims and claimants, preserving the domain's unresolved cardinality. Claim policy association is optional; repairer association on a communication is optional.
- Keep claim reference indexed but non-unique until its uniqueness scope is confirmed. Index approved query dimensions (status, market, reported timestamp, assigned adjuster), child claim/timestamp paths, policy number and repairer links. Revisit using observed query plans.
- Store lifecycle enums as text with checks against approved values. Enforce non-negative version and document size; require all three exposure measures to use the same currency.
- Store exposure measures in PostgreSQL `numeric(28,8)`. **Proposed implementation assumption:** this is a physical storage capacity only; no rounding, currency precision, formula or sign rule is implied.
- Store UTC instants as `timestamp with time zone`; domain constructors continue to reject non-UTC offsets. Market-local display remains a frontend concern.
- Use the explicit aggregate `Version` as the EF concurrency token. One `SaveChanges` call atomically writes claim status and its status event; stale updates surface as EF concurrency exceptions.
- Document rows contain metadata and opaque storage keys only. Binary content remains in private file storage and is not mapped to a relational column.
- Local PostgreSQL runs through Docker Compose with a dedicated restricted application role and separate local administrator credentials. Supply credentials through an ignored local `.env`, user secrets or environment variables; never place a real password in tracked settings.
- EF migrations are committed in the backend repository and applied explicitly; application startup does not mutate schema.
- Do not expose EF tracked entities to API clients.

## Document storage adapter

Interface responsibilities:
- Write a stream under a generated key.
- Retrieve a stream only after authorization.
- Delete/quarantine a partially completed write.
- Return metadata needed to persist content identity and size.

Local implementation stores files in a configurable directory outside `wwwroot`. Production implementation can later use S3 or an approved enterprise store without changing domain logic.

## Error handling

- Validation: 400 with field-level details.
- Unauthenticated: 401.
- Unauthorized: 403.
- Missing resource: 404.
- Business rule / stale version: 409 or 412 according to the documented contract.
- Unexpected failure: 500 with opaque message and correlation ID.
- Never return stack traces or raw database errors to the browser.
