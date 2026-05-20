Chain of Responsibility passes a request along a chain of handlers. Each handler decides whether to handle the request or pass it along. This decouples the sender from knowing which handler will process the request.

ASP.NET Core Middleware IS the Chain of Responsibility pattern. MediatR Pipeline Behaviours are another example built into most .NET applications.