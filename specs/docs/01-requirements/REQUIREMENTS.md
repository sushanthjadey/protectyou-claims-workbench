# Requirements Catalogue

**Status:** Draft for product-owner review  
**Authority:** Assessment v1.0 is authoritative for explicit requirements. Items labelled `PROPOSED` require review.

## 1. Functional requirements

| ID | Requirement | Source / status | Priority |
|---|---|---|---|
| FR-001 | The workbench shall provide an adjuster caseload view. | Assessment scenario; explicit | Must |
| FR-002 | An adjuster shall be able to review claim details. | Assessment scenario; explicit | Must |
| FR-003 | An adjuster shall be able to update a claim's status. | Assessment scenario; explicit | Must |
| FR-004 | An adjuster shall be able to attach documents to a claim. | Assessment scenario; explicit | Must |
| FR-005 | An adjuster shall be able to communicate with partner repairers. | Assessment scenario; explicit | Must |
| FR-006 | The domain model shall represent claims, claimants, policies, events and documents. | Assessment guiding questions; explicit modelling prompt | Must |
| FR-007 | The workbench should surface outstanding liability exposure. | Assessment guiding question; capability to design | Should |
| FR-008 | The workbench should make relevant claim status/history visible. | Proposed to support review and auditability | Should |
| FR-009 | The workbench should support search, filtering and paging of claims. | Proposed for practical caseload management | Should |
| FR-010 | The workbench should display loading, empty, stale-data and error states. | Inferred from assessment concern about slow responses and stale data | Must |
| FR-011 | The system shall record important claim changes as timestamped events. | Proposed; confirm required audit scope | Should |
| FR-012 | The system shall record document metadata and associate it with a claim. | Proposed implementation detail for FR-004 | Must |
| FR-013 | The system shall record partner-repairer communications against a claim. | Proposed implementation detail for FR-005 | Should |
| FR-014 | The system shall show the market associated with each claim. | Proposed due to six-market context | Should |
| FR-015 | The workbench shall communicate validation and concurrency conflicts clearly. | Proposed failure-handling behaviour | Must |

## 2. Non-functional requirements

| ID | Requirement | Status / validation approach |
|---|---|---|
| NFR-001 | The application shall run locally using documented instructions. | Explicit assessment constraint; verify from a clean clone |
| NFR-002 | The frontend/backend API contract shall be documented and consistent. | Explicit rubric expectation; OpenAPI validation and contract tests |
| NFR-003 | The application shall handle API failures without losing unsaved user input where feasible. | Proposed; manual and automated failure tests |
| NFR-004 | Concurrent updates shall not silently overwrite a newer claim state. | Proposed; optimistic concurrency test |
| NFR-005 | The application shall expose liability amounts with currency and an as-of context. | Proposed to avoid ambiguous cross-market financial values |
| NFR-006 | Sensitive claim and claimant information shall be protected by server-side authorization. | Proposed security baseline; validate against chosen identity approach |
| NFR-007 | Document uploads shall be validated and stored outside the web root. | Proposed security baseline |
| NFR-008 | The UI shall support keyboard navigation and accessible labels. | Proposed; automated accessibility checks plus manual review |
| NFR-009 | The solution shall provide structured logs and actionable error responses. | Proposed; local observability sufficient for assessment |
| NFR-010 | Core business workflows shall have automated unit and integration tests. | Rubric expects meaningful coverage |
| NFR-011 | The solution should avoid unnecessary distributed-system complexity within the assessment timebox. | Architectural constraint proposed for 2–3 hour target |
| NFR-012 | The UI shall remain usable at common desktop widths and degrade gracefully at smaller widths. | Proposed UX requirement |

## 3. Explicit out-of-scope items unless approved

- Production deployment pipeline (assessment says none is required).
- Live integrations with insurers, payment providers, repairer systems, or external policy systems.
- Real email/SMS sending.
- Real personal or policyholder data.
- Multi-market regulatory rules not supplied in the brief.
- Enterprise SSO integration beyond a safe local development identity stub.
- Claims adjudication automation or AI decisioning.
- Microservices, message brokers or Kubernetes solely for demonstration.

## 4. Requirement governance

- Every new requirement receives a stable ID.
- Changes are made here first and reviewed in a pull request.
- User-visible behaviour must map to a requirement and acceptance criterion.
- A requirement must not be marked complete solely because code exists.
- Any scope change is recorded in `ASSUMPTIONS-AND-DECISIONS.md` and the AI Working Journal.
