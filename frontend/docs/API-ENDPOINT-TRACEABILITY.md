# FE-03 API endpoint traceability

This document records the frontend-to-backend mappings verified against the repository's backend source and the canonical OpenAPI file. The frontend does not modify the backend or canonical specification.

| Workflow | Frontend request | Backend implementation | Contract assessment |
|---|---|---|---|
| Claims summary | `GET /api/v1/workbench/summary` | `GET /api/v1/workbench/summary` | Aligned |
| Claims list/search/filter/page/sort | `GET /api/v1/claims` | `GET /api/v1/claims` | Aligned; query parameters are serialized from the typed `ClaimQuery` |
| Claim details | `GET /api/v1/claims/{claimId}` | `GET /api/v1/claims/{claimId}` | Aligned; response ETag is retained |
| Status update | `PATCH /api/v1/claims/{claimId}/status` | `PATCH /api/v1/claims/{claimId}/status` | Aligned; `If-Match` ETag is required by the client |
| Liability/exposure | Claim `exposure` fields from summary/list/detail responses | Embedded exposure projection on the implemented claim responses | No separate liability endpoint; frontend shows supplied values and performs no formula or FX conversion |
| Document list | `GET /api/v1/claims/{claimId}/documents` | `GET /api/v1/claims/{claimId}/documents` | Aligned |
| Document upload | `POST /api/v1/claims/{claimId}/documents` | `POST /api/v1/claims/{claimId}/documents` | **Route mismatch:** canonical OpenAPI places the upload operation at `/claims/{claimId}/documents/{documentId}`. The frontend intentionally calls the implemented backend route and does not rewrite the contract |
| Document download | `GET /api/v1/claims/{claimId}/documents/{documentId}` | `GET /api/v1/claims/{claimId}/documents/{documentId}` | Aligned; returns a Blob and preserves safe JSON Problem Details errors |
| Activity history | `GET /api/v1/claims/{claimId}/events` | `GET /api/v1/claims/{claimId}/events` | Aligned |
| Market filter values | `GET /api/v1/markets` | `GET /api/v1/markets` | Aligned; used only for the queue filter, not to infer dashboard market totals |
| Repairer communication history | `GET /api/v1/claims/{claimId}/communications` | `GET /api/v1/claims/{claimId}/communications` | Aligned; records are claim scoped |
| Record repairer communication | `POST /api/v1/claims/{claimId}/communications` | `POST /api/v1/claims/{claimId}/communications` | Aligned for recording interactions; this is not a message-delivery endpoint |

## Confirmed backend limitations

- The protected business routes are available only in the backend Development environment until authenticated adjuster context is configured. The local demo identity displayed in the shell is not an authorization mechanism.
- The document-upload path differs between the canonical OpenAPI file and the implemented backend controller. This is reported, not silently corrected in the frontend or specification.
- There is no separate liability calculation endpoint. Financial values are read from the claim/summary exposure fields.
- The communications API creates and lists records; it does not send email or messages. The frontend never describes a saved record as delivered.
- There is no separate repairer directory/search endpoint. Repairer reference is captured as an optional communication field.
- The canonical communication contract declares an optional `Idempotency-Key`; the current backend accepts the header but does not enforce deduplication semantics. The frontend does not rely on or advertise an idempotency guarantee.

## Mock-data boundary

`ApiClaimsDataProvider` is selected by default in the provided environments. `MockClaimsDataProvider` is selected only when `environment.useMockData` is explicitly set to `true`. Mock data is synthetic and read-only; unsupported writes and downloads return errors, and API failures do not silently fall back to mock records.
