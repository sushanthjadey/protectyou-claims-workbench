# ProtectYou Claims Workbench frontend

Angular 22 standalone application for the ProtectYou claims workbench.

## Requirements

- Node.js 24.15 or a version supported by Angular 22
- npm 11
- Backend API running at `http://localhost:5272` in the Development environment

## Start locally

Start the backend from the repository root:

```powershell
dotnet run --project backend/src/ProtectYou.Claims.Api --launch-profile http
```

The backend must have its Development database connection configured. Its Development-only query and document routes use the demo adjuster; the frontend's displayed user identity is not authentication.

Then start the frontend from `frontend/`:

```powershell
npm ci
npm start
```

The development server proxies `/api` to `http://localhost:5272` through `proxy.conf.json`. Development uses the API provider and does not silently fall back to sample data when a request fails. To work offline, `src/environments/environment.ts` can explicitly select the synthetic, read-only provider with `useMockData: true`; its writes and document downloads return errors instead of simulated success.

See [API integration](docs/API-INTEGRATION.md) for endpoint mappings, error handling, and known contract limitations.

## Verify changes

```powershell
npm run build
npm test
npm run lint
npm run format:check
```

See [frontend architecture](docs/FRONTEND-ARCHITECTURE.md) and [design system](docs/DESIGN-SYSTEM.md) for conventions and boundaries.


## Browser end-to-end tests

Browser journeys are maintained in `e2e/` and use Playwright for Python. They exercise the running Angular application and Development backend; they are intentionally separate from the unit-test command so that no mock server is mistaken for backend integration evidence.

```powershell
python -m pip install -r requirements-e2e.txt
python -m playwright install chromium
# Terminal 1: start the backend on http://localhost:5272
# Terminal 2: npm start
# Terminal 3:
python -m pytest e2e -q
```

Set `WORKBENCH_BASE_URL` to override the default Angular URL (`http://127.0.0.1:4200`). Tests that need real claims are skipped when the accessible queue is empty. The suite never creates or updates claims.

Run the component file-separation audit with:

```powershell
npm run audit:components
```

## Frontend API and quality notes

See [API integration](./docs/API-INTEGRATION.md), [design system](./docs/DESIGN-SYSTEM.md), and [frontend quality report](./docs/FRONTEND-QUALITY-REPORT.md). The Development backend routes currently use a fixed demo-adjuster scope; the identity label in the UI is not an authorization boundary. Repairer communication is record-only, not message delivery.
