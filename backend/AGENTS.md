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
4. Use local `dotnet-modular-monolith`, `claims-api-contract`skills.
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

## Review and formatter ownership
- For .NET work, use the project-local `dotnet` routing skill and `code-review` skill. Use `csharpier` for C# layout and `format` for SDK analyzer/style diagnostics.
- CSharpier is the sole owner of C# layout/whitespace. Run `dotnet csharpier check .` after C# changes; apply `dotnet csharpier format .` only when formatting the authorized diff.
- Use `dotnet format style ProtectYou.Claims.sln --verify-no-changes --no-restore` for SDK code-style diagnostics. Do not run `dotnet format whitespace` over C# files owned by CSharpier.
- Use `code-format` for non-C# files only when a formatter is already declared by that project; do not add a second formatter or package implicitly.
- After code edits, run the formatter checks, build, relevant unit/integration tests, and code-review workflow. Record exact commands and results in the AI Working Journal.

## Graphify
- When installed locally, use `.agents/skills/graphify/SKILL.md` and `PROJECT-WORKFLOW.md` for cross-file codebase questions and impact analysis. These Graphify files are gitignored; if absent, do not bootstrap automatically.
- Keep this graph scoped to `src` code. From the backend root, build/update with `graphify src --no-viz`, then run `graphify cluster-only src --no-viz`; query using `graphify query "<question>" --graph src/graphify-out/graph.json`.
- Do not include specification documents or call Graphify hooks, MCP, hosted services, or external graph databases unless separately authorized.

## Plugin-provided skills
- Use `.agents/skills/visualize` when an explanatory visual materially improves the answer; use `.agents/skills/plugin-management` only for plugin inventory or configuration tasks.

## Current phase
BE-03 Claims Persistence, BE-04 Claims Query APIs, BE-05 Claim Lifecycle Management, BE-07 Claim Document Management and BE-08 Repairer Communications are approved within `docs/BACKEND-IMPLEMENTATION-SPEC.md`. Business HTTP operations use ASP.NET Core MVC controllers grouped by capability; do not add Minimal API route handlers. Controller actions preserve canonical routes and operation IDs, and remain Development-only until production authentication is configured. BE-04 is limited to canonical `GET /claims` and `GET /claims/{claimId}` operations. BE-05 is limited to canonical `PATCH /claims/{claimId}/status` and `GET /claims/{claimId}/events`; lifecycle routes use a Development-only demo adjuster. BE-07 is limited to canonical claim-document listing/upload/download, uses configured file allowlist and a 10 MiB maximum, stores content privately under generated opaque keys, and uses the Development-only demo adjuster pending production authentication. BE-08 is limited to canonical communication create/list operations; records are internal only, history is assigned-claim scoped, and routes use the Development-only demo adjuster. Do not add lifecycle states, transition rules or unapproved preconditions, and do not begin unrelated features without their own approved specifications and G0–G4 readiness.
