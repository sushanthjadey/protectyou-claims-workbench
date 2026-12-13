# Frontend Repository Instructions

## Scope and boundaries
- This project owns only the Angular frontend and its frontend tests.
- Canonical product/domain/API specifications live in `../specs/`; `contracts/openapi.yaml` is a read-only snapshot until an approved contract change is made in specs.
- Do not implement backend behavior or edit canonical OpenAPI from this project.

## Skills and quality workflow
- Use the narrowest project-local skill for each task. For non-implementation work, use the applicable `ng-review`, `test-evidence-and-review`, `security-threat-review`, `cross-repo-contract-governance`, `architecture-diagrams`, `requirements-to-acceptance`, and `ai-working-journal` skills.
- Use `code-format` for changed files and only the formatter declared by the frontend project. Run relevant frontend tests/build and report exact results after code changes.

## Graphify
- When installed locally, use `.agents/skills/graphify/SKILL.md` and `PROJECT-WORKFLOW.md` for cross-file architecture and dependency questions. These Graphify files are gitignored; if absent, do not bootstrap automatically.
- Keep the graph scoped to frontend source. When `src/` exists, run `graphify src --no-viz`, then `graphify cluster-only src --no-viz`; query with `graphify query "<question>" --graph src/graphify-out/graph.json`.
- Do not include specification documents or call Graphify hooks, MCP, hosted services, or external graph databases unless separately authorized.

## Plugin-provided skills
- Use `.agents/skills/visualize` when an explanatory visual materially improves the answer; use `.agents/skills/plugin-management` only for plugin inventory or configuration tasks.
- For approved frontend interface work, use `.agents/skills/impeccable` and `.agents/skills/design-taste-frontend` where relevant. Treat approved UX/product specifications, accessibility needs, and the explicit task brief as authoritative over either skill's default design preferences. See each skill's `PROJECT-WORKFLOW.md` for project-specific limits.

## Current phase
- Follow workspace approval gates and the specification-first rule before creating application source code.
