# Claim Lifecycle

**Status:** Proposed lifecycle for review. The assessment does not prescribe status values or transition rules.

## Candidate statuses

`Reported` → `UnderReview` → `AwaitingInformation` → `Approved` / `Declined` → `Settled` → `Closed`

The above is illustrative only. Reopening, withdrawal, cancellation, partial settlement, litigation and other real claims states are not defined by the assessment and are not silently included.

## Candidate transition table

| From | To | Preconditions (proposed) |
|---|---|---|
| Reported | UnderReview | Claim has minimum data and an assigned adjuster |
| UnderReview | AwaitingInformation | Missing information is documented |
| AwaitingInformation | UnderReview | Required information received |
| UnderReview | Approved | Assessment decision recorded |
| UnderReview | Declined | Decision and reason recorded |
| Approved | Settled | Settlement conditions satisfied |
| Settled | Closed | Closure checks complete |

## Transition policy

- Centralize transitions in a domain service/policy, not UI conditionals.
- Validate the current persisted state, requested target state and caller permission.
- Require a reason for sensitive/decision transitions if business policy confirms it.
- Record previous/new status, actor, timestamp, reason and correlation ID.
- Make state update and event creation atomic.
- Return a conflict when the client version is stale.

## Approval required

Product owner must approve status names, allowed transitions, required fields, reopen rules, and whether approval/decline is in scope for the timed assessment.
