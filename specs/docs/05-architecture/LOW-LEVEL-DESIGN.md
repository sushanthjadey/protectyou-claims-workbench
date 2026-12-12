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
- DTOs are separate from EF entities/domain objects.
- Consistent RFC 9457 Problem Details responses.
- Paging parameters have documented defaults and maximums.
- Use ETags/`If-Match` for concurrency where supported.
- Dates/times use ISO 8601 UTC instants; market-local display is a frontend formatting concern.
- Monetary amounts use decimal precision and ISO currency code; never binary floating point.

## Persistence

- PostgreSQL with EF Core provider is proposed.
- Migrations are committed with backend repo.
- Add indexes based on measured query paths: claim reference, status, market, reported date and assignment key (when assignment model is confirmed).
- Use row version or explicit version column for optimistic concurrency.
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
