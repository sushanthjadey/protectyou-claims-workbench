---
name: architecture-diagrams
description: Create, review and maintain source-controlled architecture diagrams using Mermaid and diagram-design conventions.
---


# Architecture Diagrams

## Canonical format
Use editable Mermaid source `.mmd` files. Keep a diagram index and link every diagram to the architecture section it supports.

## Diagram selection
- System context: actors and system boundary.
- Container/component: deployables, modules and dependencies.
- Sequence: request ordering, sync/async behaviour, error branches.
- ERD: entities, keys and cardinality.
- Data flow: data classifications and trust boundaries.
- Deployment: runtime nodes and connections.

## Quality rules
- Label proposed assumptions.
- Do not draw unapproved external systems as existing integrations.
- Show failure and compensation paths for multi-resource writes.
- Use consistent names with the domain/API docs.
- Keep diagrams readable at normal document scale.
- Update HLD/LLD and index with each meaningful change.
