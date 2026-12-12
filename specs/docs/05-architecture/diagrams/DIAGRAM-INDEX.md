# Architecture Diagram Index

All diagrams are source-controlled Mermaid (`.mmd`) text. Render them with Mermaid-compatible Markdown preview or Mermaid CLI. Keep diagrams editable and review them alongside architecture changes.

| Diagram | File | Purpose |
|---|---|---|
| System context | `system-context.mmd` | Actors and system boundary |
| Container architecture | `container-architecture.mmd` | Frontend, API, database and file storage |
| Backend components | `backend-components.mmd` | Modular monolith boundaries |
| Claim status sequence | `claim-status-sequence.mmd` | Optimistic concurrency and event transaction |
| Document upload sequence | `document-upload-sequence.mmd` | Blob/metadata orchestration and compensation |
| Claim domain ERD | `claim-domain-erd.mmd` | Core domain entities and relationships |
| Data flow | `data-flow.mmd` | Sensitive data movement and trust boundaries |
| Local deployment | `local-deployment.mmd` | Local run topology |

## Diagram conventions

- Use C4 terminology where appropriate.
- Label proposed elements as proposed in nearby documentation.
- Show synchronous/asynchronous semantics explicitly.
- Do not imply a real external integration where none is specified.
- Update the diagram index and corresponding HLD/LLD when a diagram changes.
