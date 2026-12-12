# Product Requirements Document — ProtectYou Claims Workbench

**Status:** Draft — G0 approval required.

## Problem
Claims adjusters need a consolidated view of their caseload and relevant claim information/actions. The assessment describes the current process as fragmented legacy screens, spreadsheets and email threads. The proposed workbench unifies claim review, status updates, documents and partner-repairer communication.

## Product goals
- PG-01: Give adjusters an effective caseload overview.
- PG-02: Make claim details and context easy to review.
- PG-03: Support controlled claim-status updates.
- PG-04: Support claim document attachment and access.
- PG-05: Support repairer communication.
- PG-06: Make outstanding liability exposure visible with defensible semantics.
- PG-07: Demonstrate coherent full-stack architecture, contract, data model, failure handling and quality practices.

PG-06 is prompted by a guiding question in the assessment; the precise measure is not defined.

## Proposed MVP
1. Adjuster work queue with useful claim identifiers and approved filters.
2. Claim overview with claimant/policy/incident context.
3. Claim status update with server validation and activity/audit event.
4. Document upload and listing.
5. Repairer communication record/history.
6. Currency-aware exposure summary.
7. Consistent loading, empty, error, denied and stale-data states.

## Proposed exclusions for assessment scope
Full policy administration, automated claim/fraud decisions, payment processing, real external email/SMS delivery, partner portal, multi-region deployment, CI/CD pipeline, production identity-provider provisioning and complex workflow engine. These exclusions need confirmation.

## Success criteria (proposed)
- Adjuster can complete queue → claim detail → valid status update and see the resulting event.
- Valid document can be attached and listed; failures do not report false success.
- Repairer interaction can be recorded and reviewed.
- Exposure fields identify currency, meaning and as-of time.
- Stale/unauthorized updates fail safely.
- Frontend/backend conform to one canonical OpenAPI contract.
- Application can run locally from a clean checkout.
- AI Working Journal records actual prompts, decisions, overrides and verification.

## Product principles
Workflow-first; data freshness is explicit; financial values are currency-aware; material changes are auditable; server is the security boundary; architecture remains proportionate to the assessment timebox.
