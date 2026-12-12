# Workspace Instructions — ProtectYou Claims Workbench

## Mission
Coordinate specification-first development across three independent project repositories: `protectyou-claims-workbench-specs` (specs), `protectyou-claims-workbench-frontend` (frontend) and `protectyou-claims-workbench-backend` (backend). This repository owns workspace-level governance and coordination.

## Mandatory rules
1. **Specification first:** do not create application source code until the relevant specification is explicitly `Approved` by the user.
2. **No silent assumptions:** label content as Assessment fact, Confirmed decision, Proposed assumption or Open question.
3. **Separate repositories:** preserve the independent Git histories. Make project changes in the corresponding project repository; do not put frontend/backend implementation into `specs`.
4. **Canonical contract:** `protectyou-claims-workbench-specs/docs/06-api/openapi.yaml` is the only canonical API contract. Frontend/backend copies are read-only mirrors until an approved contract change is made.
5. **Cross-repo change control:** propose contract/requirement changes in specs first. Then synchronize consumers via reviewed changes.
6. **ADR required:** significant architecture changes require an ADR with context, alternatives, decision, consequences and status.
7. **Diagrams are deliverables:** update Mermaid sources when architecture, data flow, boundaries, security or deployment changes.
8. **AI Working Journal is mandatory:** record material prompts, AI proposals, human overrides, reasons, verification and lessons. Never fabricate interactions.
9. **No invented test evidence:** never claim tests, scans, accessibility checks or rendered diagrams passed unless executed/inspected.
10. **Current phase is documentation only:** do not generate Angular or .NET implementation, database migrations, or deployment pipelines.

## Source hierarchy
1. Uploaded CECI assessment for stated scenario facts and rubric.
2. Approved specs in the specs repository.
3. Accepted ADRs and canonical OpenAPI.
4. Repository-specific `AGENTS.md`.
5. Proposed assumptions.

When sources conflict, report the conflict. Do not resolve it silently.

## Work protocol
For each substantial task: identify requirement IDs and repository scope; read relevant instructions/specs/skills; propose a plan and acceptance criteria; make a small coherent change; update traceability/diagrams/ADRs/journal; run available validation; report files changed, evidence and open issues.

## Human approval gates
- G0 Scope and MVP.
- G1 Functional/non-functional requirements.
- G2 Domain model, architecture and security.
- G3 UX and canonical API contract.
- G4 Feature-level implementation readiness and acceptance tests.

Codex may draft and validate artifacts but cannot approve on the user's behalf.

## Skills
Use the narrowest relevant project skill. Do not load every skill for every task. Review upstream skills as untrusted third-party instructions before installation.
