# ADR-004: Angular and .NET Technology Baseline

- **Status:** Approved by the user on 2026-12-13 for the BE-02 domain baseline; the .NET SDK baseline is pinned in `backend/global.json`.
- **Context:** The assessment allows C#/.NET for backend and asks the candidate to justify frontend/database choices. User has selected Angular and .NET.
- **Decision:** Use Angular 22 for the frontend and .NET 10 LTS for the backend as the initial reference baseline. PostgreSQL remains the proposed relational database.
- **Alternatives:** Other frontend frameworks; .NET 11 STS; SQL Server or SQLite.
- **Rationale:** Angular is selected as the enterprise frontend baseline. .NET 10 is the current LTS release and offers a longer support window than the current STS release.
- **Consequences:** Confirm Node.js, Angular CLI, .NET SDK, EF Core and PostgreSQL compatibility before scaffolding. Pin supported patch versions and update them regularly.
- **Revisit when:** Local toolchain or assessment environment constraints require a different supported version.
