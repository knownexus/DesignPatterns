The Mediator pattern reduces dependencies between communicating objects by routing all interactions through a mediator object. Objects communicate with each other via the mediator rather than directly.

MediatR is the canonical .NET implementation. It dispatches Commands to exactly one handler and Notifications to all handlers — acting as mediator for your entire application's request pipeline.