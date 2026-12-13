# Security Architecture

**Status:** Baseline design proposal. Identity provider, market data classification, legal retention and production security controls require stakeholder input.

## Trust boundaries
1. Browser / user-controlled environment.
2. API boundary.
3. Application/domain layer.
4. Relational database.
5. Private document storage.
6. Future partner/external integrations (not implemented without approval).

## Identity and access
- For local demo, use a clearly labelled development identity adapter or seeded local user; never represent it as production-grade authentication.
- Keep authorization server-side for every claim read/write and document operation.
- Model authorization policies separately from UI visibility.
- Least privilege: no default cross-market or cross-adjuster access unless policy says so.
- Never trust a market, adjuster ID or role supplied in request body as proof of access.

### BE-04 local query decision

**Approved by the user on 2026-12-13:** BE-04 uses a fixed Development-only demo adjuster identity. Claim list and detail queries are filtered to that identity's assigned claims; identity is not supplied by request input. The routes are not mapped outside Development. This decision is limited to local synthetic-data use and does not approve production authentication or authorization policy.

## Data protection
- Classify claimant and policy data as sensitive pending formal classification.
- Minimize personal data in API payloads and logs.
- Do not use real claimant data in development fixtures.
- Keep secrets out of source control and sample configuration.
- Use HTTPS in deployed environments.
- Encrypt storage at rest in production environment; local demo protections are documented separately.

## Document controls
- Allowlist file types only after product/security approval.
- Enforce server-side size limits.
- Validate extension, declared content type and file signature.
- Generate storage keys; never use client filenames as paths.
- Store outside web root; require authorized download handler.
- Consider malware scanning as a production requirement/open question.
- Set safe download headers and prevent active content execution.

## Application controls
- Input validation, output encoding and parameterized database access.
- CSRF protection if cookie-based authentication is selected.
- CORS allowlist for local frontend origin; do not use wildcard with credentials.
- Rate limits for expensive or abuse-prone endpoints if warranted.
- Secure error messages and structured logs without PII.
- Dependency scanning and secret scanning before code is merged.

## Threat modelling
See `../07-security/THREAT-MODEL.md`. Security review must be repeated when auth, document handling, integrations or data model changes.
