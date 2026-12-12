# First Codex Session — Bootstrap Audit Prompt

From the workspace root, run:

```powershell
codex
```

Paste this prompt:

```text
You are the technical lead coordinating the ProtectYou Claims Workbench assessment.

Before doing any implementation:
1. Read the workspace `AGENTS.md` and the `AGENTS.md` files in `specs`, `frontend`, and `backend`.
2. Read the available `specs` project documents: PRD, scope, assumptions, requirements, use cases, acceptance criteria, domain model, lifecycle, UX, HLD/LLD, security, OpenAPI, ADRs, Mermaid diagrams, quality gates, AI Working Journal, and workspace governance.
3. Identify which local and external skills are discoverable. Do not install anything not already approved by the workspace skill policy.
4. Validate that the `frontend` and `backend` OpenAPI snapshots exactly match the canonical contract.
5. Review all proposed assumptions and list the decisions needed for G0–G4.
6. Review the available diagrams for consistency with the written architecture.
7. Prepare a traceable, prioritized decision backlog for the user.

Do not create Angular or .NET source code, project files, migrations, Dockerfiles or CI/CD pipelines.
Do not mark any requirement or ADR approved.
Do not resolve business open questions silently.
Do not claim tests or diagram renders ran unless you actually ran them.

Return:
- repository/skill audit,
- inconsistencies and defects,
- decisions required from the product owner,
- proposed G0–G4 approval sequence,
- recommended first implementation vertical slice once approvals are granted.
```

## After the audit
Discuss unresolved decisions with the user. Update specifications and ADRs. Only after approval should a feature implementation prompt be created.
