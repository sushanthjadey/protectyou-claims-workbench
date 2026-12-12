---
name: cross-repo-contract-governance
description: Coordinate specifications, frontend and backend repositories using one canonical OpenAPI contract and explicit compatibility governance.
---


# Cross-Repository Contract Governance

## Rules
- `protectyou-claims-workbench-specs` (`specs`) owns canonical OpenAPI.
- Frontend and backend contract files are snapshots, not independent sources of truth.
- API changes begin in specs; review impact before propagation.
- Preserve contract version and source commit in each consuming repository.
- Generate clients only from an approved contract; never edit generated output.
- For a breaking change, propose versioning/migration and update both consumers.
- Every PR states affected requirement IDs and contract version.

## Workflow
1. Update OpenAPI in specs.
2. Validate syntax, schemas, examples and error responses.
3. Obtain human contract approval (G3).
4. Propagate the exact file/version to frontend and backend.
5. Backend implements provider behaviour and contract tests.
6. Frontend implements consumer behaviour and generated/client types.
7. Run integration/compatibility checks before feature acceptance.

Do not claim a cross-repo change is complete until both sides and the canonical contract agree.
