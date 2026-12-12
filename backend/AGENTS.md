# Backend Repository Instructions

## Scope and boundaries
- This repository owns only the C#/.NET backend, persistence, infrastructure adapters and backend tests.
- Do not create or modify Angular source.
- Canonical product/domain/security/architecture/API specifications live in `../specs/`.
- `contracts/openapi.yaml` is a synchronized snapshot. Contract changes start in specs and require approval.

## Required workflow
1. Read approved requirement/AC IDs, domain model, lifecycle, HLD/LLD, ADRs, threat model and canonical OpenAPI.
2. Confirm G4 implementation readiness.
3. Plan endpoint, application use case, domain policy, persistence transaction, authorization and tests.
4. Use local `dotnet-modular-monolith`, `claims-api-contract`, `secure-document-handling`, `security-threat-review` and `test-evidence-and-review` skills.
5. Implement a small vertical slice.
6. Run build, analyzers, unit, integration and contract tests.
7. Update docs and AI Working Journal through coordinated specs repo change.

## Engineering rules
- C# / ASP.NET Core on the .NET 10 LTS baseline; verify installed SDK and current servicing patch before scaffolding.
- Start as a modular monolith; do not create microservices without an approved ADR.
- Keep Domain independent of ASP.NET Core and EF Core.
- DTOs are not persistence entities.
- Use async I/O and propagate CancellationToken.
- Use server-side authorization for every protected resource operation.
- Use transactions for claim status + event writes.
- Use optimistic concurrency to prevent lost updates.
- Validate external input; use parameterized queries/EF Core.
- Keep uploaded files in private storage via abstraction; never trust file names or MIME headers.
- Use Problem Details and correlation IDs; do not return stack traces or log PII.
- Secrets belong in local user secrets/environment variables, not source control.

## Quality gates
- `dotnet build` passes.
- Unit and integration tests pass.
- OpenAPI/provider contract checks pass.
- Database migrations are repeatable.
- Security/dependency/secret scans pass or have documented approved waivers.
- No unresolved critical/high finding without explicit risk acceptance.

## Current phase
Do not create a .NET solution, projects, controllers, entities or migrations until G0–G4 are approved.
