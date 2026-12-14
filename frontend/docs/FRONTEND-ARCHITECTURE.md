# Frontend architecture

## Runtime and boundaries

The application uses Angular 22 with standalone components, strict TypeScript, and a feature-oriented folder structure. The root component hosts the router; the shell owns global navigation and the workbench feature owns its page content. Shared UI components stay presentation focused. API access belongs in feature services, with HTTP policy centralized in `core/http`.

The development server proxies `/api` to `http://localhost:5272`, matching the backend's `http` launch profile. Development and production use `/api/v1`; production hosting must route `/api` to the backend. Environment files contain no credentials. The backend business routes remain Development-only until authenticated adjuster context is configured; the adjuster label in the shell is not authentication.

## UI and state

Use Signals for local synchronous view state and RxJS for asynchronous streams and HTTP. Use typed Reactive Forms for user input. Components use `OnPush`, external HTML and SCSS, and a corresponding spec file. Shared tokens and generic patterns live in `src/styles.scss`; component-specific layout remains in component SCSS.

## HTTP errors

The functional interceptor maps Problem Details responses into `ApiProblemError` with status, title, detail, trace identifier, and field errors. It provides a safe generic message when a response has no usable Problem Details body. UI code must not display raw transport exceptions or log sensitive request content.

## Local setup

Prerequisites: Node.js 24.15 or compatible Angular 22 runtime, npm 11, and the Development backend for proxied requests. See [local setup](../README.md#start-locally) for commands.

```powershell
npm ci
npm start
```

The dev server uses `proxy.conf.json`. Run `npm run build`, `npm test`, `npm run lint`, and `npm run format:check` before review. `node_modules`, local tool archives, npm cache, Angular cache, and build outputs are ignored by Git. See [API integration](./API-INTEGRATION.md) for endpoint mappings and limitations.

## FE-02 screen inventory

| Screen                  | Route                             | Primary component                                    | Supported behavior                                                                                                                                                                  |
| ----------------------- | --------------------------------- | ---------------------------------------------------- | ----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| Claims dashboard        | `/workbench`                      | `WorkbenchHomeComponent`, `ClaimsDashboardComponent` | Displays the summary API's total/status counts and a separate five-item recent-claims query. It does not derive unsupported market totals. |
| Claims work queue       | `/claims`                         | `ClaimsQueueComponent`                               | Search, claim-type/market/status filters, sortable columns, paging and filter-preserving detail links.                                                                              |
| Claim overview          | `/claims/:claimId/overview`       | `ClaimDetailPageComponent`, `ClaimOverviewComponent` | Shows supported claim, policy, incident and currency-qualified exposure fields; status changes use server-provided transitions and ETag handling.                                   |
| Activity timeline       | `/claims/:claimId/activity`       | `ClaimActivityPageComponent`                         | Combines claim events and communication records, newest first.                                                                                                                      |
| Claim documents         | `/claims/:claimId/documents`      | `ClaimDocumentsPage`                                 | Lists claim-scoped metadata, requests authorized downloads, and validates upload type/size before submitting.                                                                       |
| Repairer communications | `/claims/:claimId/communications` | `ClaimCommunicationsPage`                            | Displays claim-scoped records oldest first in a conversation view; recording interaction notes does not send messages.                                                              |

Claim documents, activity and communications remain inside the claim-detail route. When a claim is open, the shell exposes contextual links to its overview and child sections; without an open claim those links are disabled. Reports and Settings are disabled placeholders because their views are outside the approved screen scope. Child sections show `Claims > claim reference > current section` breadcrumbs; the overview shows `Claims > claim reference`. Navigation is maintained in [screen-navigation.mmd](./diagrams/screen-navigation.mmd); the component relationships are in [component-hierarchy.mmd](./diagrams/component-hierarchy.mmd).

## Data and interaction boundaries

`ClaimsDataProvider` is the feature boundary for summary, queue, claim, market, event, document and communication requests. `app.config.ts` selects the API provider by default or the clearly synthetic mock provider when `environment.useMockData` is explicitly enabled. In mock mode, a compact shell badge identifies the data as synthetic and read-only; sample writes and file downloads return errors rather than success-shaped fixtures. A communication record is never labelled as delivered.

The document form mirrors the current API configuration for PDF, PNG and JPEG files and the 10 MiB limit. These are client-side usability checks only: the API remains responsible for authorization, content/signature validation, size enforcement and private storage. The UI does not claim malware scanning or successful delivery.

The dashboard uses supported count aggregates and does not derive market totals or cross-currency exposure. It does not page through all claims to infer portfolio metrics. The Development markets endpoint is used only for the work-queue filter. It provides distinct assigned market codes, with the code repeated as the display name and no inferred currency or locale. Claim exposure values retain their currency context, and missing values remain explicitly unavailable. Status options and update actions are based on the claim response rather than locally inferred transitions.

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


## FE-03 API integration and FE-04 quality safeguards

- Typed API access remains behind `ClaimsDataProvider`; API mode is the default and mock mode must be explicitly enabled.
- Dashboard claims are sourced only from the summary endpoint and a five-item recent-claims query. Market codes are filter options, not a derived portfolio breakdown.
- Claim status updates preserve ETags and require a refresh after `412 Precondition Failed`.
- Blob download errors preserve safe RFC Problem Details when the response media type is JSON; opaque/non-JSON bodies are never exposed.
- Financial amounts use a non-currency decimal formatter with up to eight fractional digits and an adjacent ISO currency code. The frontend performs no liability formula or FX conversion.
- Communication entries are records only. Optional local interaction dates are normalized to ISO UTC. No message-delivery or idempotency semantics are implied.
- Every Angular component has an external template, external stylesheet and adjacent spec file; run `npm run audit:components` to check the structure.
- Browser journeys are in `e2e/` and use Playwright for Python; they require the local Angular server and Development backend. See `README.md` for setup.
