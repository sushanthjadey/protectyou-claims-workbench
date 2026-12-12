---
name: angular-rxjs
description: Implement Angular asynchronous data flows with RxJS, cancellation, loading/error state and safe subscription patterns.
---


# Angular RxJS Engineering

- Use RxJS for asynchronous streams, HTTP composition, cancellation and event streams.
- Use `switchMap` for replaceable reads such as changing caseload filters; avoid stale response races.
- Use `concatMap` when order matters; `exhaustMap` to prevent duplicate submit triggers where appropriate; `mergeMap` only when concurrency is intended.
- Use `takeUntilDestroyed` or template async consumption for lifecycle safety.
- Model loading, loaded, empty and error states explicitly.
- Avoid nested subscriptions and unmanaged subjects.
- Keep state close to the feature; use Angular Signals for local synchronous view state when appropriate.
- Handle retry only when safe; do not blindly retry non-idempotent writes.
- Test cancellation, error and race scenarios.
