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
| Information disclosure | Claimant data leaks in logs or document URLs | Data minimization, private storage, authorized download | Log review/security tests |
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
- [ ] Identity provider / local demo identity boundary documented.
- [ ] Every endpoint has an authorization requirement.
- [ ] Object-level authorization tests exist.
- [ ] Upload content validation is server-side.
- [ ] Storage is outside web root and private.
- [ ] Output encoding and safe download headers are configured.
- [ ] Request body and upload size limits are defined.
- [ ] Secrets scan passes.
- [ ] Dependency and source scanning passes.
- [ ] Logs contain correlation IDs but not claimant PII.
- [ ] Error responses do not disclose internals.

## Open decisions
Identity, data classification, market boundary, retention, malware scanning and file policy remain unresolved decisions; record confirmed outcomes in `../00-product/ASSUMPTIONS-AND-DECISIONS.md`.
