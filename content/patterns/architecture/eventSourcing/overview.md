Instead of storing the current state of an entity, Event Sourcing stores the full, immutable history of events that produced that state. Current state is derived by replaying all events in sequence.

Key benefits: complete audit trail, time-travel queries (state at any point in time), and natural fit with event-driven architecture. Events are the primary data — state is just a cache.

Almost always combined with CQRS: the write side is event-sourced, the read side uses projections built from the event stream.