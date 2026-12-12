# Initial Data Dictionary

Field names and data types are indicative. Final relational schema follows an approved LLD/ADR.

| Entity | Field | Suggested type | Notes |
|---|---|---|---|
| Claim | ClaimId | UUID | Internal primary key |
| Claim | ClaimReference | string | Unique display reference |
| Claim | ClaimType | enum/string | Motor, Property initially; confirm taxonomy |
| Claim | MarketCode | string | Six-market codes not supplied |
| Claim | Status | enum/string | Values in lifecycle draft |
| Claim | LossDate | date/time | Time-zone/precision to confirm |
| Claim | ReportedAt | UTC timestamp | Audit timestamp |
| Claim | Description | text | Minimize sensitive content |
| Claim | Version | integer | Optimistic concurrency |
| Claimant | ClaimantId | UUID | Internal identifier |
| Claimant | DisplayName | string | PII; access and logging controls |
| Claimant | Contact details | structured | Minimize collected values |
| Policy | PolicyId | UUID | Internal identifier |
| Policy | PolicyNumber | string | Sensitive business identifier |
| ClaimEvent | EventId | UUID | Append-only event identity |
| ClaimEvent | EventType | string | Controlled vocabulary |
| ClaimEvent | OccurredAt | UTC timestamp | Server timestamp |
| ClaimEvent | ActorId | string | Identity subject, not display name |
| ClaimEvent | Details | JSON/text | Avoid unnecessary PII |
| ClaimDocument | DocumentId | UUID | Metadata identity |
| ClaimDocument | StorageKey | string | Random/private object key |
| ClaimDocument | OriginalFileName | string | Untrusted display metadata |
| ClaimDocument | MediaType | string | Server-detected type |
| ClaimDocument | SizeBytes | integer | Enforce configured limit |
| ClaimCommunication | CommunicationId | UUID | Record identity |
| ClaimCommunication | Direction | enum | Inbound/outbound |
| ClaimCommunication | Channel | enum/string | Email/phone/portal etc.; confirm |
| ClaimCommunication | Status | enum | Draft/recorded/sent only if applicable |
| ExposureSnapshot | CurrencyCode | string | ISO 4217 candidate |
| ExposureSnapshot | Amounts | decimal | Separate reserve/paid/recovery |
| ExposureSnapshot | AsOf | UTC timestamp | Freshness visibility |
