---
name: angular-generate
description: Use Angular CLI generators to scaffold components, services, routes and tests with project conventions; inspect output before retaining generated files.
---


# Angular CLI Generate

## Purpose
Use the official Angular CLI `ng generate` command (not an unverified third-party `ng:generate` skill).

## Procedure
1. Read frontend `AGENTS.md`, Angular implementation spec and route map.
2. Check installed Angular CLI version and project schematic defaults.
3. Prefer standalone components and existing project conventions.
4. Generate the smallest useful artifact with `ng generate`.
5. Review generated selectors, imports, tests, accessibility and styles.
6. Remove unnecessary boilerplate and verify tests/build.

Do not scaffold a feature before its approved spec and acceptance criteria exist. Do not assume generator options are identical across CLI versions; inspect `ng generate --help`.
