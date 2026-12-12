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

## Source of truth
Product requirements, domain model, architecture, security and canonical OpenAPI live in `../specs/`. `contracts/openapi.yaml` is a synchronized snapshot only.

## Before implementation
Read `AGENTS.md`, approved HLD/LLD/ADRs, security architecture, domain model and OpenAPI. Verify installed .NET SDK and database tooling before scaffolding.

## Current phase
Documentation and scaffold planning only. No .NET solution or source code has been generated.
