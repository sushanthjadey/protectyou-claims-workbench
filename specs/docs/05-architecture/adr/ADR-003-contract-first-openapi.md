# ADR-003: Treat OpenAPI as the Canonical Frontend/Backend Contract

- **Status:** Proposed — approval required
- **Context:** Frontend and backend have separate Git repositories, but need an unambiguous contract.
- **Decision:** The specifications repository owns the reviewed OpenAPI source. Frontend and backend receive versioned snapshots generated/copied from that canonical file; changes are made first in specs and propagated by a contract-update PR.
- **Alternatives:** Backend-only contract ownership; shared contract package; manually maintained markdown.
- **Rationale:** Makes API ownership, review and frontend/backend drift visible.
- **Consequences:** Contract changes need coordinated PRs and compatibility checks. Generated clients should not be hand-edited.
- **Revisit when:** A contract registry or automated publishing system is justified.
