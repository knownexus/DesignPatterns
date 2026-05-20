Command Query Responsibility Segregation splits your application into two explicit paths:

  COMMANDS — change state, return nothing (or just an ID/result)
  QUERIES  — read state, have zero side effects

This separation allows each side to be independently optimised. Commands use a rich domain model with enforced invariants. Queries can bypass the domain entirely and query the database directly with raw SQL or Dapper — giving maximum read performance.

Combined with MediatR, every operation becomes a named, discoverable class with a single handler.