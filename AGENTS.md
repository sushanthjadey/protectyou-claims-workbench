# Workspace Instructions — ProtectYou Claims Workbench

## Mission
Coordinate specification-first development across three independent project repositories in `specs/`, `frontend/` and `backend/`. This repository owns workspace-level governance and coordination.

## Mandatory rules
1. **Specification first:** do not create application source code until the relevant specification is explicitly `Approved` by the user.
2. **No silent assumptions:** label content as Assessment fact, Confirmed decision, Proposed assumption or Open question.
3. **Separate repositories:** preserve the independent Git histories. Make project changes in the corresponding project repository; do not put frontend/backend implementation into `specs`.
4. **Canonical contract:** `specs/docs/06-api/openapi.yaml` is the only canonical API contract. Frontend/backend copies are read-only mirrors until an approved contract change is made.
5. **Cross-repo change control:** propose contract/requirement changes in specs first. Then synchronize consumers via reviewed changes.
6. **ADR required:** significant architecture changes require an ADR with context, alternatives, decision, consequences and status.
7. **Diagrams are deliverables:** update Mermaid sources when architecture, data flow, boundaries, security or deployment changes.
8. **AI Working Journal is mandatory:** record material prompts, AI proposals, human overrides, reasons, verification and lessons. Never fabricate interactions.
9. **No invented test evidence:** never claim tests, scans, accessibility checks or rendered diagrams passed unless executed/inspected.
10. **Current phase:** BE-03 Claims Persistence, BE-04 Claims Query APIs, BE-05 Claim Lifecycle Management and BE-07 Claim Document Management are approved for backend implementation within their recorded scopes. BE-04 query, BE-05 lifecycle and BE-07 document routes use only the Development demo adjuster and stay unavailable outside Development until authentication is configured. BE-07 uses a configured extension/media/signature allowlist, a 10 MiB file limit, private generated-key storage and authorized attachment downloads. Other features and all Angular work remain gated by their approved specifications and G0–G4 readiness.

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

## Code review and formatting skills
- For future code changes, use the applicable project-local review and language formatter skills before completing the task. In `backend/`, load `backend/.agents/skills/dotnet`, `code-review`, and `code-format`; for C# also load `csharpier` and `format`.
- Run the C# formatter and applicable language formatter after code edits, then run the documented build and tests. Run the code-review skill against the resulting diff before reporting completion.
- Keep formatter ownership explicit: CSharpier owns C# layout in `backend/`; use `dotnet format` only for the distinct analyzer/style surface described in `backend/AGENTS.md`.
- Do not install additional formatters or dependencies unless the relevant project skill and user request call for them.
- When Graphify is installed locally, use the project-local skill for cross-file architecture and dependency questions. Keep backend and frontend graphs separate; use the project-specific workflow and refresh only the affected project graph after structural code changes. Graphify skills, install locks, and generated graphs are local-only and gitignored; if absent, do not bootstrap them automatically.
- Use project-local `visualize` when an explanatory visual materially helps, and `plugin-management` only for plugin inventory/configuration tasks. These plugin-provided skills are copied to both project skill directories.
