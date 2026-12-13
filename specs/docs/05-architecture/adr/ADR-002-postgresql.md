# ADR-002: Use PostgreSQL as the Initial Relational Database

- **Status:** Approved by the user on 2026-12-13 as the relational persistence baseline.
- **Context:** The workbench needs relational claim, claimant, policy, event and document metadata with transactional status updates.
- **Decision:** Use PostgreSQL for local development and the reference implementation.
- **Alternatives:** SQL Server; SQLite; document database.
- **Rationale:** Strong relational constraints and transactions, local developer availability and a good fit for structured claims data.
- **Consequences:** EF Core migrations and PostgreSQL provider are required; local setup must be repeatable.
- **Revisit when:** Existing enterprise platform standards, licensing or hosting constraints are known.
