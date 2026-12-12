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

The Domain project has no project references. Application depends on Domain; Infrastructure depends on Application and Domain; the API composes Application and Infrastructure. Tests verify the Domain boundary and exercise only scaffold endpoints. No claims business operations are implemented.

## Source of truth
Product requirements, domain model, architecture, security and canonical OpenAPI live in `../specs/`. `contracts/openapi.yaml` is a synchronized snapshot only.

## Before implementation
Read `AGENTS.md`, approved HLD/LLD/ADRs, security architecture, domain model and OpenAPI. The repository pins the .NET SDK in `global.json`; install that SDK before building.

## Local commands

From this directory, run `dotnet restore`, `dotnet build`, and `dotnet test`. Run the API with `dotnet run --project src/ProtectYou.Claims.Api`. In Development, OpenAPI JSON is at `/openapi/v1.json` and Swagger UI is at `/swagger`.

Configuration uses the standard ASP.NET Core providers: `appsettings.json`, environment-specific JSON, environment variables and user secrets in Development. Do not store secrets in tracked settings files. Logs use the built-in JSON console provider. `/health` reports process health only; database and external dependency checks are not configured yet.

## Current phase
BE-01 solution and project scaffolding is in place. Do not implement business features until the relevant specifications and feature acceptance criteria are approved.
