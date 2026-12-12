# High-Level Design

## Executive summary

A local-first, three-repository solution:
1. Canonical specifications repository owns requirements, ADRs, diagrams and the OpenAPI contract.
2. Angular frontend is a separately versioned single-page application.
3. ASP.NET Core backend is a modular monolith exposing a versioned REST API.

A modular monolith is the deliberate assessment-scale choice: it preserves module boundaries and testability without introducing network hops, distributed transactions or deployment overhead that the brief does not require.

## Logical components

### Frontend
- Workbench shell and navigation.
- Caseload feature.
- Claim detail feature.
- Claim activity feature.
- Document upload feature.
- Partner repairer communication-record feature.
- Shared API client, identity adapter, error handling and design-system components.

### Backend
- API host / composition root.
- Claims module.
- Reference data / markets module.
- Claim activity module (may be part of Claims module initially).
- Documents module with storage abstraction.
- Communications module.
- Exposure read model / service.
- Cross-cutting authorization, validation, observability and persistence.

### Data and integrations
- PostgreSQL is the proposed relational store.
- Local private file storage adapter is proposed for the assessment; production storage provider remains a deployment decision.
- No external insurer, policy, payment or repairer integration is assumed.

## Request flow

Angular → HTTPS/HTTP REST API → endpoint/application service → domain policy → repository/unit-of-work → PostgreSQL. Document bytes go through a dedicated storage abstraction; metadata is stored relationally.

## Consistency and failure strategy

- Claim mutations use optimistic concurrency.
- Status and event persistence are atomic in one database transaction.
- Document storage and metadata cannot share a relational transaction; use staging plus compensation/cleanup and a reconciliation story.
- Read models may be composed for the detail page; avoid distributed/eventual consistency in the initial implementation.
- Expose correlation IDs and consistent Problem Details responses.

## Quality attributes and trade-offs

| Attribute | Design response | Trade-off |
|---|---|---|
| Simplicity | Modular monolith | Less independent scaling |
| Maintainability | Explicit modules and dependency direction | Some upfront structure |
| Data integrity | One relational transaction for claim state + event | Document blob remains a separate resource |
| Responsiveness | Paging, small response DTOs, client loading states | Additional API calls may be needed |
| Security | Server-side authorization and private document storage | Local demo identity is not production identity |
| Evolvability | OpenAPI and adapter boundaries | Contract review/version discipline required |

## Deployment view

Local development only:
- Angular development server.
- ASP.NET Core API.
- PostgreSQL via Docker Compose or local service.
- Private local file-storage directory outside the web root.

No deployment pipeline is required by the assessment. Deployment architecture is documented for clarity, not implemented in this phase.
