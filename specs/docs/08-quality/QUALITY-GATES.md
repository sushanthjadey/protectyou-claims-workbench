# Quality Gates and Approval Model

## Gate sequence

| Gate | Purpose | Required evidence | Approver |
|---|---|---|---|
| G0 — Scope baseline | Confirm requirement boundaries and assumptions | `specs/docs/00-product/PRD.md`, `PRODUCT-SCOPE.md`, `ASSUMPTIONS-AND-DECISIONS.md` | Human product owner |
| G1 — Specification | Requirements testable and traceable | Requirement IDs, use cases, acceptance criteria | Human |
| G2 — Architecture/UX | Design and cross-repo boundaries approved | HLD/LLD, diagrams, UX specs, ADRs | Human architect/designer |
| G3 — Contract | Frontend/backend contract agreed | OpenAPI lint, examples, compatibility note | Human API owner |
| G4 — Feature readiness | Work item ready for implementation | Acceptance criteria, dependencies, test cases | Human |
| G5 — Engineering quality | Code is correct and maintainable | Build, tests, lint, static/security scans | CI + human reviewer |
| G6 — Acceptance | Demonstrated behaviour meets requirement | Test evidence, demo checklist, traceability | Human product owner |

## Non-bypassable checks
- Build succeeds.
- Relevant tests pass.
- No unresolved critical/high security finding without explicit risk acceptance.
- API contract checks pass.
- No secrets detected.
- No undocumented breaking API change.
- Documentation and AI journal are updated.

## Human approvals
AI may draft or recommend decisions. It cannot self-approve G0–G4 or merge/release on behalf of the human. Human approval is recorded in a pull request or decision log.

## Waivers
A waiver must include: gate, finding, reason, impact, mitigation, owner, expiry/revisit date. No silent bypass or waiver for exposed secrets.
