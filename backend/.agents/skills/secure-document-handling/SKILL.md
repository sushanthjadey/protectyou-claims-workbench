---
name: secure-document-handling
description: Design secure upload and download flows for claim documents, including validation, private storage, compensation and authorization.
---


# Secure Document Handling

- Treat all client metadata and bytes as untrusted.
- Validate authorization against the claim before accepting upload or serving download.
- Enforce request/file size limits server-side.
- Allowlist approved extensions and detect content type/signature; extension alone is insufficient.
- Generate opaque storage keys; never construct filesystem paths from user filenames.
- Store outside public web roots and use an authorized download endpoint.
- Use safe response headers and avoid inline active content unless explicitly approved.
- Persist metadata only after a successful private storage write; define compensation if metadata persistence fails.
- Do not claim malware scanning exists unless integrated and tested.
- Do not log file contents, claimant PII or sensitive filenames unnecessarily.
