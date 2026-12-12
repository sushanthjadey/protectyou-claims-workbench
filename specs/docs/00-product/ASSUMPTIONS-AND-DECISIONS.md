# Assumptions and Decisions Register

| ID | Proposed assumption | Impact | State |
|---|---|---|---|
| A-001 | Backend begins as a modular monolith. | Service boundaries and deployment | Proposed |
| A-002 | Angular frontend and C#/.NET backend. | Technology baseline | User-selected |
| A-003 | PostgreSQL is the reference relational database. | Schema/local setup | Proposed |
| A-004 | Local filesystem storage behind an abstraction for assessment mode; cloud object storage is future-only. | Upload implementation | Proposed |
| A-005 | Claims are market-scoped and money is currency-labelled. | Access/data model | Proposed from six-market context |
| A-006 | Use synthetic demo data only. | Privacy and fixtures | Proposed safeguard |
| A-007 | No broker for MVP unless a real async requirement emerges. | Complexity | Proposed |
| A-008 | Repairer communications are recorded internally; no external delivery in MVP. | Integration scope | Proposed |
| A-009 | Claim status transitions are server-validated against an approved lifecycle. | Domain/API | Proposed |
| A-011 | Angular 22 and .NET 10 LTS are the initial technology baseline; validate local toolchain compatibility before scaffolding. | Toolchain | User-selected/proposed version baseline |
| A-010 | Use an OIDC-ready boundary; any demo authentication must be dev-only. | Security | Proposed |

No proposed assumption is approved until the user explicitly approves it.
