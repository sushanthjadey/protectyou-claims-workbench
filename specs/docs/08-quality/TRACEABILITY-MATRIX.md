# Requirements Traceability Matrix

Fill implementation and test links as repositories are developed. A blank cell is an outstanding traceability item, not implied completion.

| Requirement | Acceptance criteria | Spec/design | Frontend area | Backend area | Test evidence |
|---|---|---|---|---|---|
| FR-001 | AC-001–004 | UX-001, HLD | caseload | claims query | Pending |
| FR-002 | AC-005–007 | UX-002, domain model | claim overview | claim detail query | Pending |
| FR-003 | AC-008–011 | claim lifecycle, sequence diagram | status dialog | status command/policy | Pending |
| FR-004 | AC-012–015 | document upload sequence, threat model | document uploader | documents module/storage | Pending |
| FR-005 | AC-016–017 | UX-005 | communication feature | communications module | Pending |
| FR-007 | AC-018–020 | exposure domain model | exposure panel | exposure query | Pending |
| FR-009 | AC-003 | UX-001, API contract | caseload filters | paged claims query | Pending |
| FR-010 | AC-004, AC-024 | UX spec, error guidelines | shared states | Problem Details | Pending |
| NFR-004 | AC-010 | ADR/status sequence | stale data UX | concurrency handling | Pending |
| NFR-007 | AC-013–015 | security architecture | upload UI | private storage validator | Pending |
| NFR-010 | AC-023 | test strategy | frontend tests | backend tests | Pending |

## BE-02 domain-model evidence

| Requirement | Acceptance criteria | Backend area | Test evidence | Scope note |
|---|---|---|---|---|
| FR-003 | AC-008–011 | Claim lifecycle and expected-version checks | `ClaimAggregateTests` covers the approved transition graph, rejection paths, version conflicts and status history | Persistence atomicity remains pending |
| FR-004 | AC-012–015 | Claim-owned document metadata | `ClaimAggregateTests` covers ownership and the non-negative size boundary | Upload, storage and authorization remain pending |
| FR-005 | AC-016–017 | Claim communication record | Communication direction, channel and ownership are modeled | Endpoint behavior remains pending |
| FR-006 | Assessment guiding question | Claim, Claimant, Policy, ClaimEvent and ClaimDocument | `ClaimAggregateTests` plus `DomainBoundaryTests` | Persistence and API integration remain pending |
| FR-007 | AC-018–020 | Exposure snapshot and currency-consistent amounts | `ClaimAggregateTests` covers mixed-currency rejection | Formulas and read model remain pending |
