# Claim Lifecycle

**Status:** Approved by the user on 2026-12-13 as the BE-02 lifecycle baseline. The candidate statuses and transition table are approved; separately unspecified reopening and exceptional paths remain out of scope.

## Approved status baseline

`Reported` → `UnderReview` → `AwaitingInformation` → `Approved` / `Declined` → `Settled` → `Closed`

These status names and listed transitions are approved for BE-02. Reopening, withdrawal, cancellation, partial settlement, litigation and other states are not included.

## Approved transition table

| From | To | Preconditions |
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

## Open questions not resolved by this approval

- The exact fields that constitute minimum data for review remain unspecified. BE-02 requires the approved core claim identity, type, market, loss details and reported timestamp at construction, but does not model any additional completeness checklist.
- Settlement conditions and closure checks remain outside the domain model until their predicates are defined.
- Reopening, withdrawal, cancellation, partial settlement and litigation remain out of scope.
