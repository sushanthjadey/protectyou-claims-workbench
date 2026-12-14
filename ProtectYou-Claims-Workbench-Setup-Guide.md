# ProtectYou Claims Workbench – Developer Setup Guide

This guide explains how another developer can clone, configure, run, and verify the ProtectYou Claims Workbench on a new Windows machine.

It covers the local development setup:

- Angular frontend
- .NET 10 backend
- PostgreSQL 17 running in Docker
- Local document storage
- Development-only demo claims

> **Important:** This is a local development setup, not a production deployment guide. Do not use the demo identity, demo data, local document storage, or Development environment settings in production.

---

## 1. Prerequisites

Install the following software before setting up the repository.

| Software | Requirement | Verification |
|---|---|---|
| Git | Installed and available in PATH | `git --version` |
| .NET SDK | .NET 10 SDK | `dotnet --list-sdks` |
| Docker Desktop | Docker Desktop for Windows, using Linux containers | `docker --version` |
| Node.js | Version compatible with the Angular version in the repository | `node --version` |
| npm | Installed with Node.js | `npm --version` |

### Check the repository's Node.js requirement

Before installing Node.js, check whether the repository contains an `.nvmrc` file or an `engines` entry in `frontend\package.json`. Use the version specified by the project, if present. Otherwise, use a Node.js LTS version supported by the Angular version declared in the frontend dependencies.

After installation, open a **new PowerShell window** and run the verification commands above.

---

## 2. Clone the repository

Choose a local development folder and clone the shared repository.

```powershell
New-Item -ItemType Directory -Force "D:\Projects\GitHub"
Set-Location "D:\Projects\GitHub"

git clone <REPOSITORY-URL> protectyou-claims-workbench
Set-Location ".\protectyou-claims-workbench"
```

Replace `<REPOSITORY-URL>` with the actual Git repository URL.

The expected local paths used in the examples below are:

```text
D:\Projects\GitHub\protectyou-claims-workbench
├── backend
│   ├── ProtectYou.Claims.sln
│   └── src
│       ├── ProtectYou.Claims.Api
│       ├── ProtectYou.Claims.Domain
│       ├── ProtectYou.Claims.Application
│       └── ProtectYou.Claims.Infrastructure
└── frontend
```

If the repository uses different folder names, adjust the commands accordingly.

---

## 3. Configure PostgreSQL using Docker

The application uses PostgreSQL 17. Use the repository's checked-in Docker Compose configuration so every developer runs the same database image and configuration.

### 3.1 Locate the Compose file

From the repository root:

```powershell
Get-ChildItem -Path . -Recurse -File -Include "compose.yaml","compose.yml","docker-compose.yaml","docker-compose.yml"
```

Open the Compose file and confirm:

- The PostgreSQL image uses the intended PostgreSQL major version (17).
- The database name is `protectyou_claims`, if that is the configured application database.
- The database port is published on the local machine as expected.
- PostgreSQL data is stored in a named Docker volume or persistent bind mount.
- Database credentials are not committed as real shared passwords.

If the Compose file is not present in the shared repository, ask the project maintainer for the approved database Compose configuration. Do not create a different database configuration by guessing its settings.

### 3.2 Start PostgreSQL

Open PowerShell in the directory containing the Compose file and run:

```powershell
docker compose up -d
docker compose ps
```

Wait until the PostgreSQL service reports that it is running/healthy.

If the Compose file defines multiple services and you only want the database, use the PostgreSQL service name from that file:

```powershell
docker compose up -d <POSTGRES-SERVICE-NAME>
```

### 3.3 Confirm Docker is running

```powershell
docker ps
```

The PostgreSQL container should be listed.

> Do not use `docker compose down -v` for routine shutdown. The `-v` option removes volumes and can delete the local database data.

---

## 4. Configure the backend

Open PowerShell:

```powershell
Set-Location "D:\Projects\GitHub\protectyou-claims-workbench\backend"
```

### 4.1 Restore and build

```powershell
dotnet restore .\ProtectYou.Claims.sln
dotnet build .\ProtectYou.Claims.sln
```

The solution should build successfully before proceeding.

### 4.2 Configure the database connection with User Secrets

The database connection string must be configured on each developer's machine. Do not commit passwords or connection strings to source control.

Initialize User Secrets if the API project does not already have a `UserSecretsId`:

```powershell
dotnet user-secrets init --project .\src\ProtectYou.Claims.Api\ProtectYou.Claims.Api.csproj
```

If the project already has a `UserSecretsId`, this command may report that one is already configured; that is fine.

Set the connection string using the credentials configured in the PostgreSQL Compose file:

```powershell
dotnet user-secrets set "ConnectionStrings:ClaimsDatabase" "Host=localhost;Port=5432;Database=protectyou_claims;Username=<DB-USERNAME>;Password=<DB-PASSWORD>" --project .\src\ProtectYou.Claims.Api\ProtectYou.Claims.Api.csproj
```

Replace `<DB-USERNAME>` and `<DB-PASSWORD>` with the local database credentials. Do not use another developer's personal password.

### 4.3 Configure local document storage

Create a directory outside the frontend's web root:

```powershell
New-Item -ItemType Directory -Force "D:\ProtectYouData\ClaimDocuments"
```

Configure the path using User Secrets:

```powershell
dotnet user-secrets set "Documents:Storage:RootPath" "D:\ProtectYouData\ClaimDocuments" --project .\src\ProtectYou.Claims.Api\ProtectYou.Claims.Api.csproj
```

The directory must be writable by the developer running the API. It is local to that machine and is not automatically shared through Git.

### 4.4 Apply database migrations

A new developer's database starts empty. Apply the existing EF Core migrations before starting the API.

First, check whether the EF command-line tool is available:

```powershell
dotnet ef --version
```

If it is not installed, install the EF Core 10 tool:

```powershell
dotnet tool install --global dotnet-ef --version "10.*"
```

If it is already installed at an incompatible version, update it:

```powershell
dotnet tool update --global dotnet-ef --version "10.*"
```

Then apply migrations:

```powershell
dotnet ef database update --project .\src\ProtectYou.Claims.Infrastructure\ProtectYou.Claims.Infrastructure.csproj --startup-project .\src\ProtectYou.Claims.Api\ProtectYou.Claims.Api.csproj
```

This command assumes the EF migrations and `ClaimsDbContext` are in the Infrastructure project and the API is the startup project. If the repository's migration location changes, use the actual migrations project.

Do not create a new migration just to initialize a developer's database. Apply the migrations already committed to the repository.

---

## 5. Configure and run the Angular frontend

Open a **separate PowerShell window**:

```powershell
Set-Location "D:\Projects\GitHub\protectyou-claims-workbench\frontend"
```

Install dependencies:

```powershell
npm ci
```

Use `npm ci` for a clean, lockfile-based installation. It requires the committed `package-lock.json`.

Start Angular:

```powershell
npm start
```

If the repository does not define an `npm start` script, use the script documented in the frontend `package.json`, for example:

```powershell
npx ng serve
```

The expected local frontend URL is:

- http://localhost:4200

The Angular development proxy should route `/api` requests to the local backend at `http://localhost:5272`. Confirm that the proxy configuration is present in the frontend project and points to the backend URL.

---

## 6. Start the backend

In another PowerShell window:

```powershell
Set-Location "D:\Projects\GitHub\protectyou-claims-workbench\backend"

$env:ASPNETCORE_ENVIRONMENT = "Development"

dotnet run --project .\src\ProtectYou.Claims.Api\ProtectYou.Claims.Api.csproj
```

Expected local backend URL:

- http://localhost:5272

Health endpoint:

- http://localhost:5272/health

OpenAPI/Swagger is available in Development if enabled by the API startup configuration.

Keep the backend terminal open while using the frontend.

---

## 7. Development demo data

The API includes a development-only demo data seeder.

When all of the following are true, the API startup invokes the seeder:

- The application environment is `Development`.
- The `ClaimsDatabase` connection string is configured.
- The database is reachable.
- The seeder code is present and wired into `Program.cs`.

The current demo dataset is intended to contain 30 fictional claims distributed across these statuses:

| Status | Expected count |
|---|---:|
| Reported | 5 |
| UnderReview | 7 |
| AwaitingInformation | 4 |
| Approved | 5 |
| Declined | 3 |
| Settled | 4 |
| Closed | 2 |
| **Total** | **30** |

The demo claims are assigned to the development adjuster identity `demo-adjuster`. Demo values such as market codes, claim types, and currency are illustrative only; they are not an approved production taxonomy or business rule.

The seeder is designed to avoid inserting duplicate demo claims when the API is restarted. If demo data is missing, inspect API startup logs and verify the connection string and seeder invocation before changing the database.

### Verify the demo records

Connect to the database using the credentials from the local Compose configuration. For the current local container setup, the command may look like:

```powershell
docker exec -it backend-postgres-1 psql -U <DB-USERNAME> -d protectyou_claims
```

Run:

```sql
SELECT status, COUNT(*)
FROM claims.claims
WHERE claim_reference LIKE 'PY-DEMO-%'
GROUP BY status
ORDER BY status;

SELECT COUNT(*) AS demo_claims
FROM claims.claims
WHERE assigned_adjuster_id = 'demo-adjuster'
  AND claim_reference LIKE 'PY-DEMO-%';
```

Expected total: `30`.

Exit `psql` with:

```sql
\q
```

---

## 8. Verify the complete application

With PostgreSQL, backend, and frontend running:

1. Open http://localhost:4200.
2. Confirm the claims workbench loads.
3. Confirm the claims list contains the demo claims.
4. Open a claim and verify that its details and event history load.
5. Check the workbench summary and market filter.
6. Confirm the browser's developer console has no API or proxy errors.
7. Confirm the backend terminal has no unhandled exceptions.

If the UI is empty, first verify the database query in Section 7 and confirm that the claims are assigned to `demo-adjuster`.

---

## 9. Restarting the application

For normal development sessions, start services in this order:

1. Start Docker Desktop.
2. Start PostgreSQL from the directory containing the Compose file:

   ```powershell
   docker compose up -d
   ```

3. Start the backend:

   ```powershell
   Set-Location "D:\Projects\GitHub\protectyou-claims-workbench\backend"
   $env:ASPNETCORE_ENVIRONMENT = "Development"
   dotnet run --project .\src\ProtectYou.Claims.Api\ProtectYou.Claims.Api.csproj
   ```

4. Start the frontend in another terminal:

   ```powershell
   Set-Location "D:\Projects\GitHub\protectyou-claims-workbench\frontend"
   npm start
   ```

The PostgreSQL volume preserves database data across container and machine restarts. The document directory preserves locally uploaded files. Neither is shared with other developers through Git.

For routine shutdown, stop the frontend and backend with `Ctrl+C`. Stop the database with:

```powershell
docker compose stop
```

Do not remove the database volume unless you intentionally want to delete the local database.

---

## 10. Common setup problems

| Problem | What to check |
|---|---|
| `dotnet` command not found | Install the .NET 10 SDK and reopen PowerShell. |
| `npm` command not found | Install the Node.js version supported by the repository and reopen PowerShell. |
| Docker daemon unavailable | Start Docker Desktop and wait until it is ready. |
| PostgreSQL connection refused | Check `docker compose ps`, the published port, and the connection string. |
| Database does not exist | Confirm the Compose database initialization settings and apply the approved local database setup. |
| Login/password authentication failed | Compare the local User Secrets connection string with the credentials configured for the PostgreSQL container. |
| `dotnet ef` not found | Install or update the global `dotnet-ef` tool to version 10. |
| Missing database tables | Apply the committed EF Core migrations using Section 4.4. |
| Frontend API requests fail | Confirm the backend is running at `http://localhost:5272` and inspect the Angular proxy configuration. |
| Claims list is empty | Verify demo data exists and is assigned to `demo-adjuster`. |
| Document upload fails | Confirm `Documents:Storage:RootPath` exists and the API process can write to it. |
| Port already in use | Identify the process using the configured port and stop it, or coordinate a project-wide port change. |

---

## 11. Source-control and security checklist

Before sharing the repository, ensure that:

- [ ] No real database passwords are committed.
- [ ] User Secrets are used for local credentials.
- [ ] `.env` files containing secrets are excluded from Git.
- [ ] PostgreSQL uses a persistent Docker volume.
- [ ] The Compose file contains reproducible, non-secret local configuration.
- [ ] The EF Core migrations are committed.
- [ ] The frontend lockfile (`package-lock.json`) is committed.
- [ ] The development seeder is enabled only in the Development environment.
- [ ] Local uploaded documents are stored outside the frontend web root.
- [ ] No personal or production data is included in the demo dataset.

---

## 12. Local setup summary

Each developer needs to do the following once:

1. Install Git, .NET 10 SDK, Docker Desktop, and the compatible Node.js/npm version.
2. Clone the repository.
3. Start PostgreSQL using the repository's Docker Compose file.
4. Configure their own database connection with .NET User Secrets.
5. Configure their own local document storage directory with User Secrets.
6. Apply the committed EF Core migrations.
7. Run `npm ci` in the frontend directory.
8. Start the backend and frontend.
9. Verify the 30 development demo claims.

After the initial setup, normal daily startup requires only Docker/PostgreSQL, the backend, and the frontend.

**Do not share User Secrets, local database passwords, or uploaded document folders through Git.**
