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

## FE-02 screen inventory

| Screen                  | Route                             | Primary component                                    | Supported behavior                                                                                                                                                                                                  |
| ----------------------- | --------------------------------- | ---------------------------------------------------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| Claims dashboard        | `/workbench`                      | `WorkbenchHomeComponent`, `ClaimsDashboardComponent` | Displays supported summary counts, status counts and recent claims. Market counts use the complete synthetic dataset in mock mode only; API mode reports them unavailable until the contract provides an aggregate. |
| Claims work queue       | `/claims`                         | `ClaimsQueueComponent`                               | Search, claim-type/market/status filters, sortable columns, paging and filter-preserving detail links.                                                                                                              |
| Claim overview          | `/claims/:claimId/overview`       | `ClaimDetailPageComponent`, `ClaimOverviewComponent` | Shows supported claim, policy, incident and currency-qualified exposure fields; status changes use server-provided transitions and ETag handling.                                                                   |
| Activity timeline       | `/claims/:claimId/activity`       | `ClaimActivityPageComponent`                         | Combines claim events and communication records, newest first.                                                                                                                                                      |
| Claim documents         | `/claims/:claimId/documents`      | `ClaimDocumentsPage`                                 | Lists claim-scoped metadata, requests authorized downloads, and validates upload type/size before submitting.                                                                                                       |
| Repairer communications | `/claims/:claimId/communications` | `ClaimCommunicationsPage`                            | Displays claim-scoped records oldest first in a conversation view; recording interaction notes does not send messages.                                                                                              |

Claim documents, activity and communications remain inside the claim-detail route. When a claim is open, the shell exposes contextual links to its overview and child sections; without an open claim those links are disabled. Reports and Settings are disabled placeholders because their views are outside the approved screen scope. Child sections show `Claims > claim reference > current section` breadcrumbs; the overview shows `Claims > claim reference`. Navigation is maintained in [screen-navigation.mmd](./diagrams/screen-navigation.mmd); the component relationships are in [component-hierarchy.mmd](./diagrams/component-hierarchy.mmd).

## Data and interaction boundaries

`ClaimsDataProvider` is the feature boundary for summary, queue, claim, event, document and communication requests. `app.config.ts` selects the API provider or the clearly synthetic mock provider through `environment.useMockData`. In mock mode, a compact shell badge identifies the data as synthetic and read-only; sample writes and file downloads return errors rather than success-shaped fixtures. A communication record is never labelled as delivered.

The document form mirrors the current API configuration for PDF, PNG and JPEG files and the 10 MiB limit. These are client-side usability checks only: the API remains responsible for authorization, content/signature validation, size enforcement and private storage. The UI does not claim malware scanning or successful delivery.

The dashboard uses supported count aggregates and does not derive cross-currency totals. The `Claims by Market` panel is populated only when mock mode returns the complete synthetic claim dataset; API mode shows an unavailable state because the current summary contract has no market-count aggregate. Claim exposure values retain their currency context, and missing values remain explicitly unavailable. Status options and update actions are based on the claim response rather than locally inferred transitions.

## Component inventory

| Layer          | Components                                                                                                                                                                          |
| -------------- | ----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| Shell          | `AppComponent`, `AppShellComponent`                                                                                                                                                 |
| Workbench      | `WorkbenchHomeComponent`, `ClaimsDashboardComponent`, `ClaimsQueueComponent`                                                                                                        |
| Claim detail   | `ClaimDetailPageComponent`, `ClaimOverviewComponent`, `StatusChangeDialogComponent`                                                                                                 |
| Claim sections | `ClaimActivityPageComponent`, `ClaimDocumentsPage`, `ClaimCommunicationsPage`                                                                                                       |
| Shared UI      | `AlertComponent`, `BreadcrumbsComponent`, `EmptyStateComponent`, `ErrorStateComponent`, `IconComponent`, `LoadingIndicatorComponent`, `PageHeaderComponent`, `StatusBadgeComponent` |
| Data access    | `ClaimsDataProvider`, `ApiClaimsDataProvider`, `MockClaimsDataProvider`, `ClaimDetailStore`                                                                                         |

Each screen component keeps its TypeScript, template, SCSS and spec in separate files. Page components own view state and translate provider results into display models; API contracts and persistence behavior stay in the data provider/backend.

## Component conventions

- Generate components with Angular CLI and keep `.ts`, `.html`, `.scss`, and `.spec.ts` together.
- Lazy load feature routes with `loadComponent` or `loadChildren`.
- Keep templates semantic; interactive controls need keyboard support, visible focus, and accessible names.
- Prefer small components and injectable services over large page components.
