# Frontend architecture

## Runtime and boundaries

The application uses Angular 22 with standalone components, strict TypeScript, and a feature-oriented folder structure. The root component hosts the router; the shell owns global navigation and the workbench feature owns its page content. Shared UI components stay presentation focused. API access belongs in feature services, with HTTP policy centralized in `core/http`.

The development server proxies `/api` to `http://localhost:5000`. Production API base configuration is `/api/v1`; environment files contain no credentials. Authentication remains subject to the approved identity architecture and is not simulated by the local demo profile.

## UI and state

Use Signals for local synchronous view state and RxJS for asynchronous streams and HTTP. Use typed Reactive Forms for user input. Components use `OnPush`, external HTML and SCSS, and a corresponding spec file. Shared tokens and generic patterns live in `src/styles.scss`; component-specific layout remains in component SCSS.

## HTTP errors

The functional interceptor maps Problem Details responses into `ApiProblemError` with status, title, detail, trace identifier, and field errors. It provides a safe generic message when a response has no usable Problem Details body. UI code must not display raw transport exceptions or log sensitive request content.

## Local setup

Prerequisites: Node.js 24.15 or compatible Angular 22 runtime, npm 11, and the backend API for proxied requests.

```powershell
npm ci
npm start
```

The dev server uses `proxy.conf.json`. Run `npm run build`, `npm test`, `npm run lint`, and `npm run format:check` before review. `node_modules`, local tool archives, npm cache, Angular cache, and build outputs are ignored by Git.

The caseload route in FE-01 is a shell preview. Claim data behavior belongs to its approved feature implementation.

## Component conventions

- Generate components with Angular CLI and keep `.ts`, `.html`, `.scss`, and `.spec.ts` together.
- Lazy load feature routes with `loadComponent` or `loadChildren`.
- Keep templates semantic; interactive controls need keyboard support, visible focus, and accessible names.
- Prefer small components and injectable services over large page components.
