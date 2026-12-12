# User Stories and Acceptance Criteria

Use the format **Given / When / Then**. These scenarios are initial acceptance candidates, not a substitute for product-owner sign-off.

## US-001 — Caseload overview

As a claims adjuster, I want to see my claims in one place so that I can prioritize my workload.

- **AC-001:** Given claims exist, when I open the workbench, then I see a paged list of claims available to my user context.
- **AC-002:** Given no claims exist, when the list loads, then I see a useful empty state rather than a blank screen.
- **AC-003:** Given a filter is selected, when results return, then the active filter is visible and paging is reset.
- **AC-004:** Given a request fails, when the error state appears, then I can retry without losing the current search/filter inputs.

## US-002 — Claim detail

As an adjuster, I want to inspect a claim's relevant information so that I can make an informed next-step decision.

- **AC-005:** Given a valid claim ID, when I open it, then the UI shows its key claim, policy, claimant, status, exposure and activity information that is available.
- **AC-006:** Given a claim ID does not exist, when I request it, then the API returns a consistent not-found response and the UI offers a safe return path.
- **AC-007:** Missing values are represented as unknown/not supplied, not silently converted to zero or an empty business fact.

## US-003 — Status update

As an adjuster, I want to update claim status so that the workbench reflects the latest lifecycle state.

- **AC-008:** Given a permitted transition, when I submit it with the current version, then status and history event are persisted together.
- **AC-009:** Given an invalid transition, when I submit it, then the API rejects it without changing claim state.
- **AC-010:** Given another user has changed the claim, when I submit an older version, then the API reports a conflict and the UI prompts me to refresh.
- **AC-011:** A successful update records actor, timestamp, previous state, new state and reason where captured.

## US-004 — Document attachment

As an adjuster, I want to attach supporting documents so that claim evidence is available in context.

- **AC-012:** Given a permitted file, when upload succeeds, then metadata appears against the correct claim.
- **AC-013:** Given an invalid or oversized file, when upload is attempted, then it is rejected with a safe explanatory error.
- **AC-014:** Given storage or metadata persistence fails, then the system does not expose a broken document record as successfully uploaded.
- **AC-015:** File content is not served from a public web-root path.

## US-005 — Repairer communication record

As an adjuster, I want to record a communication with a partner repairer so that the claim has an interaction history.

- **AC-016:** Given valid communication details, when I save, then the record is associated with the claim and shown in the timeline.
- **AC-017:** The UI clearly distinguishes a saved record from an actually sent email/message.

## US-006 — Liability exposure

As an adjuster, I want to see outstanding liability indicators so that I can understand the financial context of a claim.

- **AC-018:** Values display currency and as-of information.
- **AC-019:** The UI does not sum values from different currencies without a documented conversion basis.
- **AC-020:** Unknown or stale amounts are visibly identified.

## Cross-cutting

- **AC-021:** All protected operations are authorized server-side; hiding a UI control is not an authorization control.
- **AC-022:** Validation failures use a consistent problem-details response.
- **AC-023:** Core workflow tests cover success, validation, authorization and concurrency/error cases.
- **AC-024:** All major screens provide loading, empty, error and retry states where retry is safe.
