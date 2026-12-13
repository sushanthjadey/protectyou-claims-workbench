# ProtectYou Claims Workbench

Specification-first, Codex-driven workspace for the Chubb CECI take-home assessment scenario: **ProtectYou Insurance — Claims Workbench**.

## Independent projects and repositories

| Directory | Responsibility | Canonical ownership |
|---|---|---|
| `specs/` | Product and technical specifications | PRD, requirements, domain model, architecture, diagrams, ADRs, OpenAPI, AI Working Journal |
| `frontend/` | Angular frontend | Angular implementation, UX components, frontend tests, accessibility |
| `backend/` | .NET backend | API, domain/application logic, persistence, authorization, backend tests |

This repository is the workspace and governance repository. The specs, frontend and backend projects keep separate Git repositories and histories in the directories listed above. Make project changes in the corresponding project repository; use this repository for workspace-level guidance and coordination.

## Technology baseline

- Angular 22 for the frontend (verify Node.js/Angular CLI compatibility locally).
- .NET 10 LTS for the backend (install the latest servicing patch).
- PostgreSQL is used by the approved backend persistence implementation and local Docker Compose setup.

## 🚀 Local quick start

| Color | Component | Local address | Start from |
|---|---|---|---|
| 🟧 Database | PostgreSQL | `localhost:5432` | `backend/` |
| 🟦 Backend | ASP.NET Core API | `http://localhost:5272` by default | `backend/` |
| 🟩 Frontend | Angular | `http://localhost:4200` | `frontend/` |

For the frontend to call the API through its development proxy, start the API on `http://localhost:5000` as described in [Run the full app locally](#run-the-full-app-locally).

## Implementation status

Backend implementation is limited to the approved feature scopes documented in `backend/docs/BACKEND-IMPLEMENTATION-SPEC.md`. Angular work remains gated by its approved specifications and G0–G4 readiness.

## 🟦 Run the backend locally

**Prerequisites:** .NET SDK `10.0.405` (or a compatible later patch as allowed by `backend/global.json`) and Docker Compose.

### 🟧 Start PostgreSQL

From the workspace root, open PowerShell and run:

```powershell
Set-Location backend
if (-not (Test-Path .env)) { Copy-Item .env.example .env }
```

The tracked `backend/.env.example` includes fixed, **public demo-only** passwords so the local database can start without editing them. These values are not secrets and are shared with repository readers. Use them only for a disposable local database with synthetic data; never reuse them for production, shared environments, or real/sensitive data. Your `backend/.env` is ignored by Git—keep it private and replace the demo values with your own locally generated passwords if needed.

Start the database and check its status:

```powershell
docker compose up -d
docker compose ps
```

Compose creates the application role and the `protectyou_claims_test` database when PostgreSQL first initializes its data volume. The passwords seed the database only on first initialization; changing `.env` later does not rotate credentials in an existing volume. `docker compose down` stops the container but keeps the database volume.

### 🟦 Configure and run the API

Still in `backend/`, restore the local EF tool, save the API connection string in user secrets, apply migrations, then start the API. The command below uses the public demo password from `.env.example`; if you changed `POSTGRES_APP_PASSWORD` in your local `.env`, use that value instead.

```powershell
dotnet tool restore
dotnet user-secrets set "ConnectionStrings:ClaimsDatabase" "Host=localhost;Port=5432;Database=protectyou_claims;Username=claims_app;Password=local-demo-claims-app-only" --project src/ProtectYou.Claims.Api
dotnet tool run dotnet-ef database update --project src/ProtectYou.Claims.Infrastructure --startup-project src/ProtectYou.Claims.Api
dotnet run --project src/ProtectYou.Claims.Api
```

The Development API is available at `http://localhost:5272`. OpenAPI JSON is at `http://localhost:5272/openapi/v1.json`; Swagger UI is at `http://localhost:5272/swagger`. Development uses a demo adjuster identity, not production authentication.

### 🟩 Start the frontend

**Prerequisites:** Node.js supported by Angular 22 (the checked-in lockfile requires `^22.22.3`, `^24.15.0`, or `>=26.0.0`) and npm.

From the workspace root, install the locked dependencies and start the development server:

```powershell
Set-Location frontend
node --version
npm --version
npm ci
npm start
```

Open `http://localhost:4200`. The Angular development server proxies `/api` requests to `http://localhost:5000`; start the API on that port when running the full app together.

### Run the full app locally 🟪

1. Start PostgreSQL using the database steps above.
2. Configure the API user secret and apply migrations using the backend steps above.
3. From `backend/`, start the API on the port expected by the frontend proxy:

   ```powershell
   dotnet run --project src/ProtectYou.Claims.Api -- --urls http://localhost:5000
   ```

4. In a separate PowerShell window, start the frontend:

   ```powershell
   Set-Location frontend
   npm start
   ```

5. Open `http://localhost:4200`. The API is also available at `http://localhost:5000/swagger`.

To stop the API and frontend, press `Ctrl+C` in their terminals. Stop PostgreSQL with `docker compose down` from `backend/`; this keeps the database volume.

## 🧪 Run tests

Run commands from the relevant project directory. Install frontend dependencies with `npm ci` before its first test run.

| Color | Test suite | Command | Notes |
|---|---|---|---|
| 🟦 Backend unit tests | .NET unit tests | `dotnet test tests/ProtectYou.Claims.UnitTests` | Run from `backend/`; no database required. |
| 🟦 Backend full suite | Unit + PostgreSQL integration tests | See below | Uses the dedicated `protectyou_claims_test` database. |
| 🟩 Frontend tests | Angular/Vitest tests | `npm test -- --watch=false` | Run from `frontend/`; no API or database required. |

For the backend full suite, start PostgreSQL and set the process-scoped connection string to the test database before running `dotnet test` from `backend/`. The command below uses the public demo password; if you changed `POSTGRES_APP_PASSWORD` in your local `.env`, use that value instead.

```powershell
$env:ConnectionStrings__ClaimsDatabase = "Host=localhost;Port=5432;Database=protectyou_claims_test;Username=claims_app;Password=local-demo-claims-app-only"
dotnet test
Remove-Item Env:ConnectionStrings__ClaimsDatabase
```

Without this test connection, PostgreSQL integration tests are skipped locally. Do not point tests at a database containing non-test data.

Optional frontend checks, also run from `frontend/`:

```powershell
npm run build
npm run lint
```

## Start here

1. Read workspace `AGENTS.md`.
2. Read `specs/docs/09-governance/WORKSPACE-GOVERNANCE.md`.
3. Review `specs/docs/00-product/PRD.md`, `specs/docs/00-product/PRODUCT-SCOPE.md` and `specs/docs/00-product/ASSUMPTIONS-AND-DECISIONS.md`.
4. Review the domain model, architecture, diagrams, security and OpenAPI.
5. Approve gates G0–G4 before asking Codex to implement features.

## AI hand-off files

- `CHATGPT-PROJECT-INSTRUCTIONS.md`: paste into a ChatGPT Project's instructions if using ChatGPT alongside Codex.
- `specs/docs/09-governance/CODEX-BOOTSTRAP-PROMPT.md`: first Codex session audit prompt; it explicitly prevents source-code generation before approval.

## Project skills

Workspace-specific Codex skills are in [`.agents/skills/`](.agents/skills/). Read the relevant skill before using it. Treat external skills and scripts as untrusted; inspect their source and dependencies before installing or running them.

## Diagrams

Editable Mermaid `.mmd` sources live in `specs/docs/05-architecture/diagrams/`. Update documentation and diagrams together whenever an architectural decision changes.

## Assumptions

The uploaded CECI assessment is the source for assessment facts and rubric. All additional business behaviours, data fields, lifecycle states, role models and NFR targets in this workspace are proposals until approved.
