# API Guidelines

## Contract ownership
- Canonical OpenAPI is `docs/06-api/openapi.yaml` in this repository.
- Changes start here, are reviewed, then copied/published to both application repositories.
- Frontend/backend contract snapshots must match the approved contract version or commit.
- Do not hand-edit generated API clients.

## Conventions
- Base path: `/api/v1`.
- JSON uses camelCase.
- IDs are opaque UUIDs unless an external claim reference is explicitly required.
- Timestamps are ISO 8601 UTC instants.
- Monetary amounts use decimal-compatible JSON numbers plus ISO currency code.
- Use consistent paging envelope and stable sort behaviour.
- Use RFC 9457 Problem Details for errors.
- Use ETag/If-Match on mutable claim resources where concurrency protection is required.
- Idempotency-Key is recommended for retriable create operations.

## Status code guidance
- 200: successful read/update
- 201: resource created
- 204: successful operation with no response body
- 400: malformed or invalid request
- 401: unauthenticated
- 403: unauthorized
- 404: resource not found
- 409: business conflict
- 412: precondition / stale ETag
- 413: upload too large
- 415: unsupported media type
- 422: semantically invalid content where chosen consistently
- 500: unexpected server error

## Compatibility
- Additive optional response fields are usually non-breaking.
- Renaming/removing fields, changing types/semantics or tightening validation can break clients.
- Breaking changes require a new version or explicit migration plan.
- Contract linting and frontend/backend contract tests are merge gates.
