---
name: claims-api-contract
description: Design and implement the Claims API against the canonical OpenAPI contract, including paging, Problem Details and concurrency semantics.
---


# Claims API Contract

1. Read canonical OpenAPI and contract version note.
2. Do not independently redefine endpoint shape, field names or status codes.
3. Ensure DTOs match schema and date/time/money semantics.
4. Implement Problem Details with correlation/trace ID and no internal details.
5. Implement If-Match/ETag semantics exactly as specified.
6. Enforce authorization and validation on server.
7. Add provider contract tests for success and errors.
8. Update canonical OpenAPI first if an actual requirement needs a contract change; human approval is required.

Report any mismatch rather than quietly making the backend and frontend diverge.
