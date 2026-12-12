# Business Workflows

## Adjuster daily workflow

1. Open caseload.
2. Prioritize claims using status, age/last activity and exposure context.
3. Open a claim.
4. Review claimant/policy context, claim description, events and documents.
5. Determine the next permissible action.
6. Update status with reason when required.
7. Add supporting document or record a repairer communication.
8. Confirm the activity appears in claim history.
9. Return to caseload and continue.

## Status update workflow

1. Load claim and its concurrency token.
2. Derive allowed transitions from domain policy.
3. User chooses transition and supplies required reason.
4. API authenticates and authorizes caller.
5. API validates current status, transition and expected version.
6. Persist claim update and event in one database transaction.
7. Return updated representation and ETag.
8. On conflict, return `409 Conflict` or `412 Precondition Failed` consistently with the API contract; client reloads.

## Document upload workflow

1. User selects a file.
2. Client performs usability-level checks only; server remains authoritative.
3. API validates authorization, size, extension, MIME signature and filename.
4. Storage adapter writes to a private location using generated object key.
5. Metadata is committed.
6. If metadata commit fails after blob write, cleanup/compensation is attempted and failure is logged.
7. UI shows success only after metadata is durable.

## Failure handling principles

- No UI success toast until the server confirms persistence.
- Never retry a non-idempotent write blindly.
- Use idempotency keys for create operations where duplicate submissions are a realistic risk.
- Use optimistic concurrency for claim mutations.
- Distinguish stale data, validation errors, authorization failures, not found and transient server errors.
- Keep personally identifiable information out of logs.
