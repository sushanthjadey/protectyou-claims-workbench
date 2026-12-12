# ProtectYou Claims Workbench

Specification-first, Codex-driven workspace for the Chubb CECI take-home assessment scenario: **ProtectYou Insurance — Claims Workbench**.


## Independent projects and repositories

| Directory | Responsibility | Canonical ownership |
|---|---|---|
| `protectyou-claims-workbench-specs/` (`specs`) | Product and technical specifications | PRD, requirements, domain model, architecture, diagrams, ADRs, OpenAPI, AI Working Journal |
| `protectyou-claims-workbench-frontend/` (`frontend`) | Angular frontend | Angular implementation, UX components, frontend tests, accessibility |
| `protectyou-claims-workbench-backend/` (`backend`) | .NET backend | API, domain/application logic, persistence, authorization, backend tests |

This repository is the workspace and governance repository. The specs, frontend and backend projects keep separate Git repositories and histories in the directories listed above. Make project changes in the corresponding project repository; use this repository for workspace-level guidance and coordination.

## Technology baseline
- Angular 22 for the frontend (verify Node.js/Angular CLI compatibility locally).
- .NET 10 LTS for the backend (install the latest servicing patch).
- PostgreSQL is a proposed relational database choice; confirm assessment fit before implementation.

## Scope of this initial setup
Only project folders, Markdown specification files, Mermaid architecture diagrams, OpenAPI draft, Codex instructions, project-specific skills and skill setup scripts are created. **No Angular or .NET application source code is generated.** Implementation begins only after the specifications are reviewed and approved.

## Start here
1. Read workspace `AGENTS.md`.
2. Read `specs/docs/09-governance/WORKSPACE-GOVERNANCE.md`.
3. Review `specs/docs/00-product/PRD.md`, `specs/docs/00-product/PRODUCT-SCOPE.md` and `specs/docs/00-product/ASSUMPTIONS-AND-DECISIONS.md`.
4. Review the domain model, architecture, diagrams, security and OpenAPI.
5. Approve gates G0–G4 before asking Codex to implement features.

## Codex
From PowerShell, open the repository root and run:

```powershell
codex
```

Run Codex from the workspace root when coordinating a feature across repositories. Each child repository also contains its own `AGENTS.md`. Tell Codex which repository it may modify for each task.

## AI hand-off files
- `CHATGPT-PROJECT-INSTRUCTIONS.md`: paste into a ChatGPT Project's instructions if using ChatGPT alongside Codex.
- `specs/docs/09-governance/CODEX-BOOTSTRAP-PROMPT.md`: first Codex session audit prompt; it explicitly prevents source-code generation before approval.

## Project skills
Workspace-specific Codex skills are in [`.agents/skills/`](.agents/skills/). Read the relevant skill before using it. Treat external skills and scripts as untrusted; inspect their source and dependencies before installing or running them.

## Diagrams
Editable Mermaid `.mmd` sources live in `specs/docs/05-architecture/diagrams/`. Update documentation and diagrams together whenever an architectural decision changes.

## Assumptions
The uploaded CECI assessment is the source for assessment facts and rubric. All additional business behaviours, data fields, lifecycle states, role models and NFR targets in this workspace are proposals until approved.
