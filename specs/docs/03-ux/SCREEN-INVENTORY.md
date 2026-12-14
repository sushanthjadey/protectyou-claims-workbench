# Screen Inventory

| ID | Screen | Purpose | Primary data/actions | States to design |
|---|---|---|---|---|
| UX-001 | My Caseload | Review workload | claims, filters, sorting, paging | loading, empty, no results, error |
| UX-002 | Claim Overview | Understand a claim | summary, claimant/policy references, exposure | loading, not found, access denied, stale |
| UX-003 | Claim Activity | Review history | events, status transitions | empty, loading, error |
| UX-004 | Claim Documents | View/add evidence | metadata, upload | upload progress, invalid file, failure |
| UX-005 | Claim Communications | Record repairer interactions | records and create form | empty, validation, save failure |
| UX-006 | Status Change Dialog | Change lifecycle state | current state, allowed targets, reason | invalid, conflict, saving |
| UX-007 | Global Error / Not Found | Recover from failures | actionable message and navigation | offline, forbidden, not found |
| UX-008 | Claims Dashboard | Review workload at a glance | total claims, supported status counts, recently active claims | loading, empty, error |

## Navigation rules
- Dashboard is a distinct screen from the work queue. **Proposed assumption:** Dashboard is the default landing screen, matching the approved reference ordering.
- My Caseload is presented as the Claims Work Queue and retains safe filters when navigating to and from claim detail.
- Claim detail uses a stable claim identifier in the route.
- Refreshing a deep link should return the same claim view.
- Preserve safe list filters when navigating back from detail.
- Dashboard summaries use only values supplied by the summary API; do not derive unsupported portfolio exposure or market totals from a partial claim page.
