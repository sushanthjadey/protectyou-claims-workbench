# ProtectYou Claims Workbench frontend

Angular 22 standalone application for the ProtectYou claims workbench.

## Requirements

- Node.js 24.15 or a version supported by Angular 22
- npm 11
- Backend API running at `http://localhost:5000` for API requests

## Start locally

```powershell
npm ci
npm start
```

The development server proxies `/api` through `proxy.conf.json`. The initial `/workbench` route is a UI foundation preview and does not yet load claim records.

## Verify changes

```powershell
npm run build
npm test
npm run lint
npm run format:check
```

See [frontend architecture](docs/FRONTEND-ARCHITECTURE.md) and [design system](docs/DESIGN-SYSTEM.md) for conventions and boundaries.
