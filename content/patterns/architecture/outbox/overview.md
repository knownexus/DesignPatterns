The Outbox Pattern solves the dual-write problem in distributed systems: you cannot atomically write to a database and publish to a message broker in a single operation. If either step fails, you have inconsistency.

The solution: write domain events to an 'Outbox' table inside the same database transaction as your data change. A background job then reads unpublished events from the Outbox and publishes them to the broker — guaranteeing at-least-once delivery.

Because events might be published more than once (if the processor crashes after publishing but before marking as processed), consumers must be idempotent.