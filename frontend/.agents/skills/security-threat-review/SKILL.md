---
name: security-threat-review
description: Perform a lightweight threat model and security review for the claims workbench and its changes.
---


# Security Threat Review

Use the trust boundaries and initial STRIDE model in specs. For every feature:
1. Identify assets and data classification.
2. Identify entry points and trust boundaries.
3. Review spoofing, tampering, repudiation, disclosure, denial of service and elevation of privilege.
4. Check authentication, object-level authorization and least privilege.
5. Check input validation, output encoding, CSRF/CORS as relevant, secrets and dependencies.
6. Check data leakage in logs/errors.
7. Add abuse-case tests.
8. Record residual risks and open decisions.

Do not claim regulatory compliance or security certification based on this review.
