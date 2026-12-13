# Codex Skill Catalog and Installation Plan

This workspace includes original project-specific skills in `.agents/skills/`. External skills below are additional specialist playbooks. External skill repositories are not authored or audited by this project; review their source, license, dependencies and requested permissions before installation.

## A. Project-local skills already included

| Skill | Purpose |
|---|---|
| `find-skills` | Discover and vet third-party Agent Skills before installing them |
| `claims-domain-specification` | Claims domain, requirements and open-question discipline |
| `cross-repo-contract-governance` | Canonical OpenAPI and frontend/backend coordination |
| `architecture-diagrams` | Mermaid diagram lifecycle and quality |
| `ai-working-journal` | Mandatory AI-human journal |
| `requirements-to-acceptance` | Testable use cases and acceptance criteria |
| `angular-generate` | Safe use of official `ng generate` |
| `angular-rxjs` | RxJS, cancellation and state handling |
| `ng-review` | Angular quality, accessibility and UX review |
| `dotnet-modular-monolith` | .NET module and dependency rules |
| `claims-api-contract` | API contract implementation |
| `secure-document-handling` | Safe file handling |
| `security-threat-review` | Lightweight threat modelling |
| `test-evidence-and-review` | Evidence-based QA and review |

## B. Requested external skill packs

| User's name | Canonical source / skill | Purpose | Installation |
|---|---|---|---|
| Graphify | [Graphify-Labs/graphify](https://github.com/Graphify-Labs/graphify) | Build/query a local knowledge graph over source, docs, schemas and config | `uv tool install graphifyy`; `graphify install --project --platform codex` |
| Frontend Design | [anthropics/skills](https://github.com/anthropics/skills), `frontend-design` | Distinctive, brief-led UI design rather than generic dashboards | Install into frontend repo |
| Web Design Guidelines | [vercel-labs/agent-skills](https://github.com/vercel-labs/agent-skills), `web-design-guidelines` | Accessibility, forms, UI quality and usability audit | Install into frontend repo |
| Impeccable (`imppecable`) | [pbakaus/impeccable](https://github.com/pbakaus/impeccable) | UI design vocabulary, design critique and visual polish | `npx impeccable install` |
| Find Skills | [vercel-labs/skills](https://github.com/vercel-labs/skills) | Discover/install/update compatible skills | `npx skills --help`; `npx skills add ...` |
| Matt Pocock Skills | [mattpocock/skills](https://github.com/mattpocock/skills) | Spec decomposition, TDD, domain modelling, codebase design and code review | Codex marketplace or `npx skills` project install; run setup once per repo |
| Superpowers | [obra/superpowers](https://github.com/obra/superpowers) | Brainstorming, planning, TDD, debugging, verification and review workflows | Codex CLI `/plugins` → search `superpowers` → Install Plugin |
| Unsplash (`unspal`) | [MengTo/Skills](https://github.com/MengTo/Skills), `unsplash-asset-images` | Select decorative image assets and provide real image URLs | Optional; install only when imagery is required |
| Prompt engineering patterns | [agent-skills-hub/agent-skills-hub](https://github.com/agent-skills-hub/agent-skills-hub), `prompt-engineering-patterns` | Versioned and testable prompts, reusable templates | `npx skills add` |
| Diagram Design | [cathrynlavery/diagram-design](https://github.com/cathrynlavery/diagram-design), `diagram-design` | Presentation-quality diagrams and SVG/HTML output; can import Mermaid | Prefer Codex plugin marketplace; see installer script |
| Angular Skills | [angular/skills](https://github.com/angular/skills), `angular-developer`, `angular-new-app` | Official Angular guidance and scaffold practices | `npx skills add https://github.com/angular/skills` |
| System Design Skills | [proyecto26/system-design-skills](https://github.com/proyecto26/system-design-skills) | Requirements scoping, API design, service decomposition, storage, resilience, observability, diagramming | `npx skills add` for the selected skills |

## C. Exact skills to install from System Design Skills

- `requirements-scoping` (the user phrase "requiremnes-spocing")
- `back-of-the-envelope`
- `system-design`
- `api-design`
- `service-decomposition`
- `data-storage`
- `caching`
- `blob-store`
- `messaging-streaming`
- `consistency-coordination`
- `resilience-failure`
- `observability`
- `distributed-logging`
- `scaling-evolution`
- `architecture-diagram`

For this assessment, use requirements scoping, API design, data storage, blob storage, consistency/concurrency, resilience, observability and architecture diagram skills first. Messaging, caching and large-scale partitioning are reference skills, not a reason to add infrastructure that the brief does not require.

## D. Angular names clarified

- The user's shorthand `ng:generate` maps to the official Angular CLI command `ng generate`; it is not a separate skill. Use `ng generate --help` and the local `angular-generate` skill.
- No official upstream skill called `ng:review` is assumed. This workspace includes `ng-review` as a project-specific review skill.
- The Angular upstream skill pack contains `angular-developer` and `angular-new-app`.
- Use `frontend-design` for visual direction and `web-design-guidelines` for implementation review; they are complementary, not substitutes for the project's approved UX specification.

## E. Matt Pocock skills: recommended selection

Install the following where available:
- `setup-matt-pocock-skills`
- `grill-with-docs`
- `to-spec`
- `to-tickets`
- `implement-spec`
- `tdd`
- `domain-modeling`
- `codebase-design`
- `code-review`
- `diagnosing-bugs`
- `research`
- `pr`

These are complementary to the local governance: use Matt Pocock's `tdd`/`code-review` for engineering discipline, and this project's local `claims-domain-specification`/`cross-repo-contract-governance` for claims-specific rules.

## F. Installation boundaries

- Run `scripts/install-codex-skills.ps1` from the workspace root after extracting the workspace.
- The script only installs the explicitly listed project-scoped skill packages and tools; review the commands before execution.
- Graphify is best installed at the workspace root after the initial docs are in place; run graph generation again when application source code exists.
- Angular-specific skills should be available in the frontend repository.
- Matt Pocock setup is per repository; run it in each repo only if you intend to use its issue-tracker workflow.
- Diagram Design can create presentation-ready HTML/SVG; Mermaid `.mmd` files remain the editable architecture source of truth.
- Superpowers is installed interactively from the Codex CLI plugin interface.
- Do not assume an Agent Skill is also a ChatGPT connector or grants access to external services.
