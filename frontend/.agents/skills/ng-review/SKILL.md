---
name: ng-review
description: Review Angular implementation for maintainability, accessible UX, performance, RxJS correctness and approved design-system compliance.
---


# Angular / ng:review

Review against frontend AGENTS.md, UX specification, design system and AC IDs.

Check:
- Feature boundaries and lazy route composition where appropriate.
- Standalone component conventions and typed forms.
- RxJS cancellation/subscription safety and no nested subscriptions.
- Correct loading, empty, error, conflict and stale-data states.
- Accessible semantic HTML, labels, keyboard interactions and focus behaviour.
- Responsive layout and no colour-only status communication.
- Avoid business logic in templates and duplicated API mapping.
- No secrets or authorization logic trusted only in the browser.
- Unit/component tests and visual/accessibility checks.

Report findings with severity, file/line, requirement ID, evidence and recommendation. Do not modify code during an audit unless explicitly asked.
