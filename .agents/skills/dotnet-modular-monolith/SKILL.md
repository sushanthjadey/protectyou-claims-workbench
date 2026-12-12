---
name: dotnet-modular-monolith
description: Implement and review .NET modules with explicit dependency direction, domain invariants, application services and infrastructure adapters.
---


# .NET Modular Monolith

- Read backend AGENTS.md, HLD, LLD, ADRs and affected ACs first.
- Keep domain code free of ASP.NET Core, EF Core and vendor dependencies.
- Organize by business capability; do not create arbitrary microservices.
- Use DTOs at API boundaries; never expose EF entities.
- Put invariants in domain policies/entities, not controllers.
- Keep transactions at application use-case boundaries.
- Persist claim status and event atomically.
- Use optimistic concurrency for mutable claims.
- Keep infrastructure concerns behind ports/adapters.
- Use cancellation tokens and async I/O consistently.
- Validate configuration on startup and avoid hard-coded secrets.
- Add unit, integration and API contract tests.
