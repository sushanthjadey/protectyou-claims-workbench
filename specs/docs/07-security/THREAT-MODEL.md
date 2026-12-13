# Threat Model — Initial STRIDE Pass

**Status:** Preliminary. Repeat after authentication and deployment decisions are finalized.

## Assets
- Claim and policy information.
- Claimant personal/contact information.
- Uploaded claim documents.
- Claim status and decision history.
- User identity and authorization context.
- API secrets/configuration and database credentials.

## Threat scenarios

| Threat | Example | Baseline mitigation | Validation |
|---|---|---|---|
| Spoofing | Caller impersonates adjuster | Approved authentication and trusted identity context | Auth tests |
| Tampering | User changes claim ID/market in request | Server-side resource authorization and validation | Cross-scope access tests |
| Repudiation | Status update cannot be attributed | Append-only event metadata and correlation ID | Audit tests |
| Information disclosure | Claimant data leaks in logs or document URLs | Data minimization, private storage, authorized download with attachment/nosniff headers | Log review/security tests |
| Denial of service | Very large or repeated uploads | Size limits, request limits, rate controls as needed | Upload abuse tests |
| Elevation of privilege | UI-only role restrictions bypassed | Server-side policy enforcement on every endpoint | Role matrix tests |

## Abuse cases
- Access another adjuster's claim by changing the route ID.
- Download a document by guessing an object key.
- Upload executable/active content disguised with a safe extension.
- Submit a stale status update to overwrite newer work.
- Inject HTML/script through claimant, communication or filename fields.
- Trigger duplicate communication or upload through repeated requests.
- Exfiltrate sensitive data through error details or logs.

## Security verification checklist
- [x] Identity boundary is documented as Development-only demo identity; production provider remains open.
- [x] Every document endpoint checks the fixed Development adjuster claim scope.
- [x] Object-level document authorization tests exist.
- [x] Upload content validation is server-side for the approved BE-07 configured extension/media/signature allowlist and 10 MiB limit.
- [x] Assessment local storage is outside web root and private, with generated opaque keys.
- [x] Document downloads are authorized per claim and use attachment/nosniff headers.
- [x] BE-07 defines a 10 MiB maximum request/file size.
- [ ] Secrets scan passes.
- [ ] Dependency and source scanning passes.
- [ ] Logs contain correlation IDs but not claimant PII.
- [ ] Error responses do not disclose internals.

## Open decisions
Identity, data classification, market boundary, retention and malware scanning remain unresolved. For BE-07, the user approved a Development-only demo adjuster boundary, configurable extension/media/signature allowlist with no permissive default, 10 MiB maximum, private local storage and authorized attachment downloads. Production identity, scanning/quarantine and retention remain open; see `../../backend/docs/BACKEND-IMPLEMENTATION-SPEC.md` for the implementation scope.
