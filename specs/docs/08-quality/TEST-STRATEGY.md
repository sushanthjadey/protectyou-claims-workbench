# Test Strategy

## Test pyramid

1. **Domain/unit tests:** status transition policy, validation, exposure calculations after formula approval.
2. **Application/integration tests:** use cases against a real or ephemeral PostgreSQL database; transaction and concurrency behaviour.
3. **API contract tests:** OpenAPI conformance, Problem Details, status codes and serialization.
4. **Frontend unit/component tests:** state, formatting, forms, accessibility and error states.
5. **End-to-end tests:** caseload → claim detail → status update; attach document; record communication.
6. **Non-functional checks:** accessibility, dependency/security scanning and targeted performance checks.

## Minimum assessment test scenarios

- Caseload list returns data and empty state.
- Claim detail returns 200/404 as appropriate.
- Valid status transition succeeds and event is persisted.
- Invalid transition does not mutate claim.
- Stale ETag/version returns conflict/precondition failure.
- Document upload accepts a known safe fixture and rejects invalid/oversize files.
- Storage/metadata failure does not report false success.
- Communication record appears in claim activity.
- Exposure values show currency and freshness context.
- API unavailable and validation errors produce understandable UI states.
- Unauthorized user cannot access another permitted scope (once role model is defined).

## Test data
- Use synthetic names and identifiers only.
- Seed a small, documented dataset across Motor and Property and multiple sample markets only after market names/currencies are agreed.
- Ensure deterministic dates and values.
- Never use real customer/policyholder information.

## Evidence
Each completed feature records commands and test results in its PR and AI Working Journal. Tests that were not run must be labelled not run. No agent may state "all tests pass" without execution evidence.
