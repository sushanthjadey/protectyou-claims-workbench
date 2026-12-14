# Frontend API integration

## Contract and runtime configuration

The canonical contract is [OpenAPI 0.1.0](../../specs/docs/06-api/openapi.yaml), owned by the specifications repository. The frontend consumes the existing route and response shapes; this integration does not change the canonical contract or its snapshots.

Development and production select `ApiClaimsDataProvider` with the `/api/v1` base path. The Angular Development server proxies `/api` to `http://localhost:5272`, matching the backend `http` launch profile. Production hosting must route `/api` to the backend. No credentials or API keys are stored in frontend environment files.

The API business routes are mapped only in the backend Development environment until authenticated adjuster context is configured. Development query and document access uses the fixed demo adjuster. The adjuster name displayed by the frontend is presentation only, not an authenticated identity.

## Endpoint mappings

| UI data or action                      | Request                                        | Frontend behavior                                                                                                                                                                                                                                                                       |
| -------------------------------------- | ---------------------------------------------- | --------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| Dashboard summary                      | `GET /workbench/summary`                       | Reads supported claim and status counts. Optional exposure is displayed only when the API returns it; the frontend does not calculate cross-currency totals.                                                                                                                            |
| Work queue and recent claims | `GET /claims` | Sends search, status, claim type, market, page, page size, sort, and direction. The dashboard requests one five-item page for recent claims. It does not derive portfolio market totals from a partial or paged claim list. |
| Claim detail                           | `GET /claims/{claimId}`                        | Reads the claim and preserves its `ETag` for subsequent status updates.                                                                                                                                                                                                                 |
| Market filter values                   | `GET /markets`                                 | Uses the backend's Development response: distinct market codes found on claims assigned to the demo adjuster. `displayName` mirrors `code`; currency and locale are omitted because no authoritative catalogue metadata is available. This is not a general configured-market registry. |
| Status update                          | `PATCH /claims/{claimId}/status`               | Sends the approved request body with `If-Match`; retains the response `ETag`. A `412` stale-version response offers an explicit claim refresh before another update.                                                                                                                      |
| Activity timeline                      | `GET /claims/{claimId}/events`                 | Reads the claim's event history.                                                                                                                                                                                                                                                        |
| Document list                          | `GET /claims/{claimId}/documents`              | Reads claim-scoped document metadata.                                                                                                                                                                                                                                                   |
| Document upload                        | `POST /claims/{claimId}/documents`             | Sends `multipart/form-data` with `file` and optional `description`; the browser supplies the multipart boundary. The backend validates and stores the file and returns metadata.                                                                                                        |
| Document download                      | `GET /claims/{claimId}/documents/{documentId}` | Requests the authorized attachment as a `Blob`; sample mode does not provide synthetic file content.                                                                                                                                                                                    |
| Repairer communication history         | `GET /claims/{claimId}/communications`         | Reads recorded communication entries.                                                                                                                                                                                                                                                   |
| Record a communication                 | `POST /claims/{claimId}/communications`        | Sends the approved record request. An optional local interaction time is converted to an ISO UTC timestamp. This records an interaction; it does not send a message or claim delivery/idempotency guarantees.                                                                                                                                                 |

Liability/exposure is read only from the optional exposure values returned with summary or claim data. There is no separate liability endpoint and no frontend exposure formula.

### Upload route discrepancy

The canonical OpenAPI currently places the upload `POST` under `/claims/{claimId}/documents/{documentId}`. The implemented backend route is `POST /api/v1/claims/{claimId}/documents`, which is also the route used by the frontend provider. Do not silently change the contract or either consumer; resolve this mismatch through the approved contract-change process.

## Errors, loading, and sample mode

The application-wide HTTP interceptor converts RFC Problem Details responses to `ApiProblemError`, preserving status, title, detail, trace ID, and field errors. When the response is not usable Problem Details, the interceptor provides a safe generic message. Screens show their loading/error states and do not silently substitute sample data after an API failure. Dashboard reads are cancelled when the page is destroyed.

Synthetic records remain available only when `useMockData` is explicitly enabled in the Development environment. The mock provider identifies its data as synthetic and read-only; write operations and document downloads return errors rather than success-shaped mock results. This mode is an offline UI preview, not backend integration evidence.

## Data flow

```mermaid
flowchart LR
  Screens[Workbench and claim screens] --> Boundary[ClaimsDataProvider]
  Config[Environment configuration] --> Selection{Provider selection}
  Selection -->|API mode| Api[ApiClaimsDataProvider]
  Selection -->|Explicit offline preview| Mock[MockClaimsDataProvider]
  Boundary --> Api
  Boundary --> Mock
  Api --> Http[Angular HttpClient]
  Http --> Interceptor[Problem Details interceptor]
  Http --> Proxy[Development proxy /api]
  Proxy --> Backend[Claims API /api/v1]
  Backend --> DemoScope[Development demo-adjuster scope]
```

## Verification scope and known limitations

`ApiClaimsDataProvider` has `HttpTestingController` tests for paths, query parameters, multipart uploads, blob downloads, ETag/If-Match, Blob-based Problem Details, empty response bodies, and Problem Details. Backend markets tests cover the Development route, adjuster scoping, distinct values, and OpenAPI metadata.

Production business routes remain unavailable until backend authentication is configured. Market values are derived from the assigned claims currently in storage and do not have canonical names, currencies, or locales. The upload route discrepancy above remains open; no canonical specification was edited to resolve it.


## Frontend integration safeguards

- The dashboard does not derive claims-by-market totals by paging the claims endpoint. The approved dashboard inventory supports total claims, status counts and recently active claims; market counts are not an approved dashboard aggregate. `GET /markets` is used only to populate the work-queue market filter.
- Omitted status counts display as **Not supplied**, not zero. A zero is displayed only when the summary response explicitly supplies zero.
- Financial values are displayed as decimal values with up to eight fractional digits and an explicit currency code. The UI does not calculate outstanding exposure or convert currencies.
- The status dialog handles `412 Precondition Failed` as an optimistic-concurrency conflict and provides a refresh action.
- Failed document Blob requests are parsed only when their media type is `application/problem+json` or `application/json`. Other Blob bodies are discarded and shown using safe fallback text.
- Communication creation is a record-only operation. The UI may send the optional interaction time as UTC, but it does not send messages. The client does not add an idempotency header because the backend currently does not enforce an idempotency contract.
- The upload path used by the frontend follows the implemented backend `POST /claims/{claimId}/documents` operation. The documented canonical OpenAPI upload path discrepancy remains an external contract governance item; this frontend change does not rewrite the contract.
