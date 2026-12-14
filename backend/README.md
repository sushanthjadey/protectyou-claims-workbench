# ProtectYou Claims Workbench — Backend

Independent C# / ASP.NET Core repository for the ProtectYou Claims Workbench assessment.

## Scope
- Claims API and lifecycle policy.
- Domain/application modules.
- PostgreSQL persistence and migrations.
- Private document storage abstraction.
- Communication records.
- Exposure read model (formula pending approval).
- Authorization, validation, Problem Details and observability.

## Solution layout

```text
ProtectYou.Claims.sln
src/
  ProtectYou.Claims.Api/
  ProtectYou.Claims.Application/
  ProtectYou.Claims.Domain/
  ProtectYou.Claims.Infrastructure/
tests/
  ProtectYou.Claims.UnitTests/
  ProtectYou.Claims.IntegrationTests/
```

The Domain project has no project references. Application depends on Domain; Infrastructure depends on Application and Domain; the API composes Application and Infrastructure. Infrastructure owns the EF Core context, PostgreSQL mappings and migrations. Persistence does not add API business operations.

## Source of truth
Product requirements, domain model, architecture, security and canonical OpenAPI live in `../specs/`. `contracts/openapi.yaml` is a synchronized snapshot only.

## Before implementation
Read `AGENTS.md`, approved HLD/LLD/ADRs, security architecture, domain model and OpenAPI. The repository pins the .NET SDK in `global.json`; install that SDK before building.

## Local PostgreSQL and configuration

1. Copy `.env.example` to `.env` and set locally generated `POSTGRES_PASSWORD` and `POSTGRES_APP_PASSWORD` values. `.env` is ignored by Git. The first password is only for the local PostgreSQL administrator; the API uses the restricted `claims_app` role.
2. Start PostgreSQL with `docker compose up -d` and wait for its health check.
3. Store the matching API connection string outside source control:

   ```powershell
   dotnet user-secrets set "ConnectionStrings:ClaimsDatabase" "Host=localhost;Port=5432;Database=protectyou_claims;Username=claims_app;Password=YOUR_APP_PASSWORD" --project src/ProtectYou.Claims.Api
   ```

   `ConnectionStrings__ClaimsDatabase` may be used instead for environment-based configuration. EF tooling reads the same user-secret key or environment variable. No password is present in tracked application settings.

Apply the checked-in migrations explicitly:

```powershell
dotnet tool restore
dotnet tool run dotnet-ef database update --project src/ProtectYou.Claims.Infrastructure --startup-project src/ProtectYou.Claims.Api
```

Application startup does not create or update the schema. Claim document binaries are not stored in PostgreSQL; document rows only hold metadata and opaque private-storage references.

## Local commands

From this directory, run `dotnet restore`, `dotnet build`, and `dotnet test`. Run the API with `dotnet run --project src/ProtectYou.Claims.Api`. In Development, OpenAPI JSON is at `/openapi/v1.json` and Swagger UI is at `/swagger`.

The PostgreSQL persistence integration tests use `ConnectionStrings__ClaimsDatabase`. Point it at the `protectyou_claims_test` database created by Compose before running the integration test project; the tests apply migrations and write synthetic test records:

```powershell
$env:ConnectionStrings__ClaimsDatabase = "Host=localhost;Port=5432;Database=protectyou_claims_test;Username=claims_app;Password=YOUR_APP_PASSWORD"
dotnet test tests/ProtectYou.Claims.IntegrationTests
```

Configuration uses the standard ASP.NET Core providers: `appsettings.json`, environment-specific JSON, environment variables and user secrets in Development. Do not store secrets in tracked settings files. Logs use the built-in JSON console provider. `/health` reports process health only; database health probes are not configured yet.

Business API routes use ASP.NET Core MVC controllers organized by capability. Controllers own HTTP binding, request validation and response mapping; application services own use-case behavior. The controller actions and generated OpenAPI preserve the canonical operation names and schemas.

In Development, when `ConnectionStrings:ClaimsDatabase` is configured, the API exposes claims query, lifecycle, document and repairer communication operations using the fixed `demo-adjuster` identity and claim-assignment checks. `GET /api/v1/markets` returns distinct market codes on claims assigned to that demo adjuster; the code is also used as `displayName`, with no currency or locale inferred. Communication operations are `POST` and `GET /api/v1/claims/{claimId}/communications`; they record and retrieve interactions only and do not send messages. History is ordered by occurrence time. The status update requires the current detail ETag in `If-Match`; status and its audit event are persisted atomically. The demo identity is local-only and cannot be selected by a request. These claim and market operations are not mapped outside Development; production access remains gated on configured authentication and authorization.

## Current phase
BE-01 scaffolding, BE-03 persistence, BE-04 claims query APIs, BE-05 claim lifecycle management, BE-07 document management and BE-08 repairer communications are implemented within their approved scopes. See `docs/BACKEND-IMPLEMENTATION-SPEC.md` for boundaries and decisions.
