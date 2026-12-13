# Domain Model

**Status:** Approved by the user on 2026-12-13 as the BE-02 domain baseline. Items explicitly marked for confirmation remain open and are not encoded as rules.

## Aggregate candidates

- **Claim** — aggregate root for claim identity, lifecycle status, market, loss details and version.
- **Claimant** — person/organization identity and contact information; avoid over-modeling until requirements are known.
- **Policy** — policy reference and selected coverage summary relevant to the claim.
- **ClaimEvent** — append-only history entry for significant actions.
- **ClaimDocument** — metadata and private storage reference; never treat client filename as storage identity.
- **Repairer** — partner repair organization/contact.
- **ClaimCommunication** — record of a communication associated with a claim.
- **ExposureSnapshot** — financial measures with currency, valuation timestamp and source.

## Relationships

- One Claim may reference one or more Claimants (cardinality to confirm).
- One Claim may reference a Policy.
- One Claim has many ClaimEvents.
- One Claim has many ClaimDocuments.
- One Claim may have many ClaimCommunications.
- One Claim may have multiple ExposureSnapshots over time.
- One Repairer may be referenced by many ClaimCommunications.

## Invariants (proposed)

1. Claim reference is unique within the agreed scope.
2. Claim status changes only through an explicit transition policy.
3. Each successful status change produces a history event in the same transaction.
4. Each persisted document metadata record references a claim and a private storage object.
5. Exposure values include currency and an as-of time.
6. A claim mutation checks an expected version to prevent lost updates.
7. Cross-market and cross-tenant access boundaries must be explicit; six markets do not automatically imply six tenants.

## Design cautions

- Separate claim status from document upload status and communication delivery status.
- Do not model a single generic `Status` field on every entity.
- Avoid storing large binary content in the relational database for this assessment; use a storage adapter.
- Avoid claiming regulatory compliance without market-specific requirements.
