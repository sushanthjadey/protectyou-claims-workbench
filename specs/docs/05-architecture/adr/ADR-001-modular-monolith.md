# ADR-001: Use a Modular Monolith for the Assessment

- **Status:** Proposed — approval required
- **Context:** The assessment timebox is 2–3 hours target, 5 hours maximum. It requires full-stack integration and local execution, not independent service deployment.
- **Decision:** Use one ASP.NET Core deployable with explicit business modules and dependency boundaries.
- **Alternatives:** Microservices; layered monolith without module boundaries.
- **Rationale:** Lower operational complexity and simpler local transactions while preserving a path to extraction if independent scaling/ownership becomes necessary.
- **Consequences:** Modules must avoid direct access to another module's persistence internals. Cross-module calls use application-level contracts.
- **Revisit when:** Scale, independent release cadence, team ownership or regulatory isolation justifies service extraction.
