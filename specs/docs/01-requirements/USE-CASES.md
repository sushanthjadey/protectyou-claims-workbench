# Use Cases

**Status:** Draft. The assessment defines the business scenario, not detailed acceptance rules.

## Actors

- **Claims Adjuster:** Primary user managing assigned claims.
- **Partner Repairer:** External business contact represented in communications; direct portal access is not assumed.
- **System:** Claims Workbench API and persistence layer.
- **Local Developer:** Runs and demonstrates the application.

## UC-001 — Review caseload

**Goal:** Understand the adjuster's workload and identify claims needing attention.

**Preconditions:** Workbench is available; a local demonstration identity/session is established if authentication is enabled.

**Main flow:**
1. Adjuster opens the workbench.
2. Frontend requests a paged caseload and summary counts.
3. Backend applies permitted scope and filters.
4. UI displays claim reference, claim type, market, status, age/last activity and exposure where data exists.
5. Adjuster searches, filters or opens a claim.

**Alternates / exceptions:** Empty caseload; slow API; API unavailable; invalid filter; stale response from an earlier search.

**Acceptance references:** FR-001, FR-007, FR-009, FR-010.

## UC-002 — Review claim details

**Goal:** Understand the claim, policy/claimant context, lifecycle and outstanding exposure.

**Main flow:**
1. Adjuster selects a claim.
2. Frontend requests claim details and related summary resources.
3. Backend returns claim facts, policy reference, claimant display details, events, documents and exposure summary.
4. UI distinguishes missing information from zero values.
5. Adjuster reviews the information.

**Exceptions:** Claim not found; access denied; related data unavailable; record changed since it was opened.

**Acceptance references:** FR-002, FR-006, FR-007, FR-008.

## UC-003 — Update claim status

**Goal:** Move a claim through an approved lifecycle transition.

**Main flow:**
1. Adjuster opens the status action.
2. UI shows only transitions permitted by the current lifecycle policy.
3. Adjuster selects a new status and supplies a reason if required.
4. Frontend sends the expected version/ETag.
5. Backend validates authorization, transition and concurrency.
6. Backend persists the status update and associated event atomically.
7. UI refreshes the claim state and confirms the outcome.

**Exceptions:** Invalid transition; missing reason; claim updated by another user; validation error; persistence failure.

**Acceptance references:** FR-003, FR-008, FR-010, FR-011, FR-015.

## UC-004 — Attach a claim document

**Goal:** Add a supporting file to a claim.

**Main flow:**
1. Adjuster selects a claim and starts an upload.
2. UI displays permitted file types and size limit once approved.
3. Backend validates file metadata and content policy.
4. Backend writes the file to the configured storage adapter.
5. Backend saves document metadata and audit event.
6. UI displays the new document.

**Exceptions:** Disallowed file; oversize file; interrupted transfer; storage failure; metadata persistence failure; duplicate upload.

**Acceptance references:** FR-004, FR-012, NFR-007.

## UC-005 — Communicate with partner repairer

**Goal:** Record or initiate a communication relating to a claim.

**Draft scope boundary:** The first assessment increment should record a communication entry (channel, recipient/contact, subject/message summary, timestamp, direction/status) rather than send a real email. This is a proposed scope decision requiring confirmation.

**Main flow:**
1. Adjuster opens the claim's communication area.
2. Adjuster creates a communication record.
3. Backend validates and stores the record.
4. UI shows the communication in the claim timeline.

**Exceptions:** Required recipient missing; invalid content; duplicate submission; API failure.

**Acceptance references:** FR-005, FR-013.

## UC-006 — Review liability exposure

**Goal:** Understand outstanding financial exposure without conflating currencies or financial measures.

**Proposed model:** Show reserve, paid, recovery and outstanding estimate as separately named values, each with currency and `asOf` timestamp. Formula and accounting semantics must be confirmed before use.

**Exceptions:** Unknown currency; incomplete financial data; stale valuation; mixed-currency totals.

**Acceptance references:** FR-007, NFR-005.
