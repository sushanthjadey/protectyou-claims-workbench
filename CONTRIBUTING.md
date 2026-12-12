# Contributing

## Repository boundaries

This repository contains workspace-level guidance and coordination for three separate projects: specs, frontend and backend. In the source workspace, their directories are `protectyou-claims-workbench-specs`, `protectyou-claims-workbench-frontend` and `protectyou-claims-workbench-backend`. Each project has its own Git repository and history.

- Make specification and canonical API changes in `specs`.
- Make Angular changes in `frontend`.
- Make .NET changes in `backend`.
- Keep this repository's changes limited to workspace documentation, governance and coordination.
- Do not combine project Git histories or stage a child repository's files as ordinary files in this repository.
- For a change spanning projects, make linked pull requests in the affected repositories. Merge an approved specification or contract change before implementing its consumers.

When contributing inside a project repository, read its `AGENTS.md` and `README.md` and follow its repository-specific instructions. This guide covers workspace-level contributions.

## Branches

Create a short-lived branch from the target repository's current `main` branch. Use this format:

```text
<type>/<short-description>
```

Examples: `docs/update-workspace-guide`, `feat/claim-search`, `fix/document-access`.

Do not commit directly to `main`.

## Commits

Use a concise Conventional Commit style message:

```text
<type>(<scope>): <short description>
```

Examples:

```text
docs(workspace): clarify repository ownership
feat(claims): add claim search
fix(documents): enforce download authorization
```

Use a scope that identifies the affected area when helpful, such as `workspace`, `specs`, `frontend`, `backend` or a feature name. Keep each commit focused and explain non-obvious decisions in the commit body.

## Pull requests

Open a pull request from the working branch into `main`. Use the repository's pull request template. Keep each pull request focused on one project or one workspace-level concern.

For cross-project work, link the related pull requests and identify the order they should be reviewed and merged. State the affected requirement IDs and, where relevant, the approved specification, ADR and canonical API contract version.

Wait for required human approvals before implementation when a specification approval gate applies. Do not mark a draft or proposed specification as approved.

## Review and verification

Before requesting review:

- Inspect the complete diff and remove unrelated changes, generated output, credentials and local-only configuration.
- Run the checks required by the affected project and list the exact commands and results in the pull request.
- If a check was not run, say so and give the reason; do not imply it passed.
- Update relevant documentation, diagrams and traceability alongside changes that affect them.
- Include security, privacy, authorization and failure-path considerations when relevant.

Reviewers should confirm scope, repository ownership, acceptance criteria, compatibility, security impact and verification evidence before approval.
