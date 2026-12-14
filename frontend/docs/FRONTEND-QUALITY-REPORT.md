# FE-03 / FE-04 implementation and quality report

## Scope

This delta updates frontend integration and quality only. Backend source and canonical specifications are unchanged. The existing deep navy navigation rail, neutral surfaces, blue actions/links, compact metric cards and claims table layout are retained.

## FE-03 check-in comment traceability

| Check-in item | Implementation / evidence |
|---|---|
| Integrate claims listing and search APIs | `ApiClaimsDataProvider.searchClaims` maps search, status, type, market, page, page size, sort and direction to `GET /claims`; queue filters, sort and pagination use this provider |
| Connect claim details and lifecycle operations | Claim detail uses `GET /claims/{claimId}`; status update uses `PATCH /claims/{claimId}/status`, preserves ETag/If-Match and now offers refresh after a 412 stale-version response |
| Integrate liability exposure data | Claim summary/list/detail exposure values are displayed separately with explicit currency and up to eight fractional digits; no outstanding-liability formula or currency conversion is introduced |
| Connect document management APIs | Claim-scoped listing, multipart upload and authorized Blob download use implemented backend routes; Blob Problem Details errors are parsed safely |
| Integrate activity and repairer communication services | Activity reads claim events; communications reads and records interactions. Optional local interaction time is normalized to ISO UTC. The UI clearly states that records are not sent messages |
| Implement typed API services and centralized error handling | Existing typed `ClaimsDataProvider` and `ApiClaimsDataProvider` are retained; the shared interceptor handles JSON errors and recognized JSON Problem Details returned as a Blob |
| Replace completed mock workflows with real API integration | API provider remains default. Mock mode is opt-in, synthetic/read-only and does not silently replace failed API responses |
| Add API integration and contract tests | Existing `HttpTestingController` tests are retained and updated for no idempotency guarantee; additional Blob Problem Details coverage was added |

## FE-04 screen coverage

| Screen/workflow | Implemented behavior | Quality updates in this delta |
|---|---|---|
| Dashboard | Summary counts and recent claims | Removed unsupported claims-by-market aggregation and its repeated all-pages API calls; omitted status counts show `Not supplied`, not zero |
| Claims work queue | Search, filters, sort, pagination and detail navigation | URL status is validated against supported status values; table scroll container is keyboard-focusable and labelled; dates are consistently shown in UTC; reserve display preserves up to eight decimals |
| Claim details | Claim overview, exposure, status dialog | Exposure uses decimal formatting without forced two-decimal rounding; currency code remains explicit |
| Status management | Server-provided allowed transitions and ETag update | A 412 concurrency conflict offers an explicit claim refresh action |
| Documents | Claim-scoped list, upload and retrieval | File input is reset after successful upload; duplicate downloads are prevented while a download is active; filenames are sanitized for the browser download attribute and object URLs are revoked after the browser can consume them |
| Activity timeline | Claim events in a chronological timeline | Existing API-backed loading, empty and error/retry behavior retained |
| Repairer communications | View and record interaction history | Optional occurred-at value is captured and normalized to UTC; the interface continues to make clear that the record is not a sent message |

## Component architecture audit

The repository contains 19 Angular `*.component.ts` files. Each has an external `.component.html`, external `.component.scss`, and adjacent `.component.spec.ts`. `npm run audit:components` checks for those files and fails on inline `template` or `styles` metadata.

No backend or specifications files are part of this implementation delta.

## Accessibility and responsive review

Changes include:
- A visible-on-focus skip link moves keyboard users directly to the main content landmark.
- Mobile navigation becomes hidden to both keyboard focus and assistive technology when closed; Escape closes it and restores focus to the toggle.
- Focus indication uses a light inner outline and blue outer ring against both light surfaces and the navy rail.
- The claims table horizontal-scroll region has a name and `tabindex=0`.
- Existing landmarks, form labels, table captions, heading hierarchy, status text, loading/empty/error states and reduced-motion styles are retained.
- Status conflict provides an explicit recovery action.
- The document upload panel exposes its busy state and the active download button exposes its busy state.

**WCAG 2.2 AA is a target, not a certified result.** A full browser-based contrast/assistive-technology audit must be run against the deployed UI; it was not possible in this execution environment.

## Performance and correctness findings

- The previous dashboard made one summary request, one recent-claims request and an additional sequential request for every page of claims to calculate market counts. The unsupported market aggregate was removed. Dashboard loading now requires only the summary request and one five-item recent-claims request.
- Queue requests remain switch-mapped so a new query cancels the previous request; component teardown unsubscribes in-flight requests.
- Claim detail/status and document/communication flows continue to use server data; no backend authorization is inferred from client-side visibility.
- Financial amounts are displayed using decimal formatting with up to eight fractional digits and their currency code. The browser still represents JSON numeric values as JavaScript numbers; the frontend does not claim arbitrary-precision decimal arithmetic.

## API incompatibilities and limitations

See [API endpoint traceability](./API-ENDPOINT-TRACEABILITY.md). The material route discrepancy is document upload: the canonical OpenAPI places `POST` under `/claims/{claimId}/documents/{documentId}`, while the backend implementation exposes `POST /claims/{claimId}/documents`. This frontend uses the actual implemented route and leaves the canonical OpenAPI untouched.

Other known constraints:
- Business routes are Development-only until backend authentication is configured.
- The dashboard does not derive unsupported market totals.
- There is no standalone liability calculation or FX conversion API.
- Repairer communication endpoints record interactions but do not deliver messages.
- Mock data remains available only when explicitly configured and is never used as an API-error fallback.

## Validation results

| Check | Result |
|---|---|
| Component separation audit | **Passed:** 19/19 Angular components have separate TypeScript, HTML, SCSS and spec files |
| TypeScript syntax transpilation | **Passed:** 55 source/spec TypeScript files parsed with zero syntax diagnostics |
| E2E test file syntax and collection | **Passed:** Python compilation succeeded and 4 Playwright E2E tests were collected (not executed against a live app) |
| Angular build | Attempted; blocked because the Angular CLI executable/dependencies are unavailable (`ng: Permission denied`) |
| Angular unit tests | Attempted; blocked because the Angular CLI executable/dependencies are unavailable (`ng: Permission denied`) |
| ESLint | Not run successfully: local dependency executable is unavailable |
| Prettier | Attempted; blocked because the local Prettier executable is unavailable (`prettier: Permission denied`) |
| Playwright E2E | Not run against a live backend/browser. Test suite is included; requires frontend/backend processes and Playwright Chromium installation |
| Live API contract test | Not run: no running backend is available in this environment |

Environment limitation: the supplied workspace has Node `v22.16.0` / npm `10.9.2`, while the frontend README requires Node `24.15` or compatible Angular 22 runtime and npm `11`. Offline package installation also lacked the Linux esbuild optional package. No successful Angular build or browser run is claimed.

## Added/updated test coverage

- Problem Details parsing for Blob downloads, including safe fallback for non-JSON Blob bodies.
- Stale ETag status update conflict and refresh action.
- Dashboard uses only the five-item recent-claims query and no longer calculates market totals.
- Omitted status count is not rendered as zero.
- Keyboard navigation close/focus restoration.
- Claims table scroll-region semantics.
- Document file input reset after successful upload.
- Optional communication occurred-at UTC conversion.
- Playwright browser journeys for dashboard/work queue, claim sections, responsive keyboard navigation and Problem Details error state.

No Git commit was created.
