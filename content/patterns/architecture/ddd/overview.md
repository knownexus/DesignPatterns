Domain-Driven Design places the business domain at the centre of all design decisions. Code should reflect the language and structure of the business — not the database schema or framework conventions.

DDD has two levels:
  STRATEGIC — How you carve up a large system (Bounded Contexts, Context Mapping, Ubiquitous Language)
  TACTICAL  — How you structure code inside a context (Aggregates, Entities, Value Objects, Domain Events)

The most important concept is the Ubiquitous Language: a shared vocabulary between developers and domain experts that is used consistently in conversation AND in code.