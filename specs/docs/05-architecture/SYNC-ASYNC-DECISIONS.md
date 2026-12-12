# Synchronous vs Asynchronous Operations

**Status:** Proposed assessment-scale decision; revise when an actual external integration or long-running workload is confirmed.

| Operation | Initial mode | Reason | Future async trigger |
|---|---|---|---|
| Caseload query | Synchronous HTTP read | User needs immediate feedback and request is bounded/paged | Query latency/scale requires specialized read model |
| Claim detail query | Synchronous HTTP read | Single-claim review | Expensive cross-system aggregation |
| Status update | Synchronous HTTP command | Adjuster needs confirmed outcome; claim and history event share one transaction | Future downstream notifications can be emitted after commit |
| Document upload | Synchronous HTTP upload for assessment | Keep demo simple and return metadata after durable persistence | Large/resumable upload, malware scanning or external content processing |
| Communication record | Synchronous persistence | Record-only MVP; no external delivery assumed | Real outbound delivery, retries and delivery status |
| Audit/event persistence | Synchronous in same DB transaction for status mutation | Avoid state change without its event | Downstream analytics/notifications may consume outbox events later |

## Decision rules
- Do not add Kafka, RabbitMQ, SQS or a background worker unless a concrete asynchronous use case requires it.
- If a downstream async event is introduced, persist an outbox record in the same transaction as the business update; deliver asynchronously and make consumers idempotent.
- Never respond "sent" for a communication record unless an external delivery system confirms delivery.
- Large uploads may later require a resumable/direct-to-object-store protocol; it is not necessary for the initial assessment without a stated file-size requirement.
- Define timeout, cancellation and retry semantics for all remote calls. The initial system has no assumed external calls.
