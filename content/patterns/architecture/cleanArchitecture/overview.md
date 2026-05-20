Clean Architecture (Uncle Bob / Robert C. Martin) organises code into concentric rings. The Dependency Rule is absolute: source code dependencies must always point inward. Inner layers define interfaces; outer layers implement them.

The result: your business logic has zero knowledge of ASP.NET, Entity Framework, or any other framework. It's pure C# and 100% unit-testable with no database.

  DOMAIN      — Entities, Value Objects, Domain Events. Zero dependencies.
  APPLICATION — Use Cases (Commands/Queries), interfaces. Depends only on Domain.
  INFRA       — EF Core, HTTP clients, email services. Implements Application interfaces.
  WEB         — Controllers, Minimal API endpoints. Calls Application use cases.