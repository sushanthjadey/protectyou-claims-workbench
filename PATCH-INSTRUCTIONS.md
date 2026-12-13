# BE-05 Claim Lifecycle Management Patch

## Apply order

This is an incremental patch based on the repository state after applying the previously delivered `BE-04-Claims-Query-APIs-Patch.zip`.

1. Ensure the BE-04 patch has already been applied to the repository.
2. Extract this ZIP into the repository root, preserving the included relative paths and allowing the listed modified files to be overwritten.
3. Review `git status` and the changed-file list before committing. This patch does not create a commit.

## Changes

- Adds the canonical `PATCH /api/v1/claims/{claimId}/status` and `GET /api/v1/claims/{claimId}/events` operations.
- Reuses the approved domain transition graph and existing Claim/ClaimEvent persistence mappings.
- Requires the current strong version ETag in `If-Match` and returns the updated ETag.
- Writes the claim version/status and audit event in one PostgreSQL transaction; database concurrency conflicts map to HTTP 412.
- Restricts the lifecycle routes to Development and the existing server-side `demo-adjuster` identity. Production authentication is not added by BE-05.
- Adds PostgreSQL integration tests for lifecycle transitions, invalid transitions, missing/unassigned claims, concurrent requests, failed event insertion/rollback, request validation, audit consistency and OpenAPI metadata.
- Updates implementation notes, traceability and the AI working journal.

No database migration is included because the existing schema already contains the claim version concurrency token and claim-event table. The canonical lifecycle specification and both OpenAPI files are unchanged.

## Validation to run locally

From `backend/` using the repository-pinned .NET 10 SDK:

```powershell
dotnet restore
dotnet build
dotnet csharpier check .
dotnet format style ProtectYou.Claims.sln --verify-no-changes --no-restore

dotnet test tests/ProtectYou.Claims.UnitTests
$env:ConnectionStrings__ClaimsDatabase = "Host=localhost;Port=5432;Database=protectyou_claims_test;Username=claims_app;Password=YOUR_APP_PASSWORD"
dotnet test tests/ProtectYou.Claims.IntegrationTests
```

The PostgreSQL integration suite requires the dedicated test database configured in `backend/README.md`. Build, formatter and database-backed test execution were not possible in the patch-authoring environment because the .NET SDK was unavailable.
