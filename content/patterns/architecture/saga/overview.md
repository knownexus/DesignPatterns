A Saga is a sequence of local transactions, each publishing an event or message to trigger the next step. If a step fails, compensating transactions undo the previous steps — achieving eventual consistency without distributed locks.

There are two coordination styles:

  CHOREOGRAPHY — Each service reacts to events and emits its own events. Decentralised. Works well for simple flows but becomes hard to follow as complexity grows.

  ORCHESTRATION — A central Saga Orchestrator explicitly tells each service what to do next. Easier to understand and debug. Recommended for complex workflows.