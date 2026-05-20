Vertical Slice Architecture (Jimmy Bogard) challenges the layered assumption by organising code around features (vertical slices through all layers) rather than technical concerns (horizontal layers).

Each feature is a self-contained slice that owns its own handler, validator, DTO, query logic, and any domain logic it needs. Coupling is high within a feature and minimal between features.

This approach is highly pragmatic and pairs beautifully with CQRS and MediatR. Each use case is a single folder with everything it needs.