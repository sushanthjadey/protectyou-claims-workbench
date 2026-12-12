# UX Specification

## Product context

A desktop-first operational workbench for claims adjusters. The primary job is to understand workload, inspect a claim and complete the next action with confidence.

## UX principles

1. **Workload first:** show the caseload and its actionable signals before secondary content.
2. **Claim context:** keep status, market, key references and exposure visible on detail views.
3. **No false certainty:** distinguish unknown, unavailable, zero and stale information.
4. **Safe mutations:** confirm consequential status changes; clearly show conflict and validation errors.
5. **Traceable activity:** make claim events, documents and communication records discoverable.
6. **Accessible by default:** keyboard operation, visible focus, semantic labels and sufficient contrast.

## Information architecture

- Workbench / My Caseload
- Claim Detail
  - Overview
  - Activity / Events
  - Documents
  - Communications
  - Exposure
- Optional reference views (markets/status glossary) only if justified.

## Primary screen concepts

### 1. Caseload
- Page title and short workload summary.
- Search by claim reference (other keys need product approval).
- Filters for status, claim type and market.
- Sort by last activity or reported date; avoid implying priority formula without approval.
- Table/list with claim reference, type, market, status, age/last activity and exposure summary.
- Loading skeleton, empty state, no-results state, error/retry state.
- Clear pagination.

### 2. Claim detail
- Claim reference and lifecycle status header.
- Key summary: type, market, reported/loss dates, assigned adjuster (if available).
- Tabs or sections for overview, activity, documents and communications.
- Exposure panel with separate amounts, currency and as-of time.
- Status-change action showing allowed transitions only.
- Explicit stale-record/conflict banner.

### 3. Document upload
- File picker and drag/drop enhancement only if accessible.
- Show server-approved allowed types and size limit once configuration is confirmed.
- Progress, cancellation semantics (only if supported), validation error and success metadata.
- Never expose a direct public storage URL.

### 4. Communication record
- Record channel, contact/repairer, direction, date and subject/summary.
- Do not label a record as "sent" unless a real delivery integration confirms it.

## Visual direction

Proposed visual tone: calm enterprise claims operations UI; strong information hierarchy, restrained colour, high legibility, neutral surfaces, clear status tokens. Do not copy Chubb brand assets or imply this is an official Chubb production system. Branding and exact palette require approval.

## Responsive and accessibility requirements

- Desktop-first for dense adjuster workflows; usable from 1024px width upward.
- At narrower widths, convert data tables to responsive layouts or horizontal scroll with clear affordances.
- All controls keyboard accessible with visible focus.
- Form errors associated with fields and announced accessibly.
- Status must not be communicated by colour alone.
- Target WCAG 2.2 AA as a proposed quality target, subject to validation.
