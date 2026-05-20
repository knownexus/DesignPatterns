The Unit of Work pattern tracks all changes made to objects during a business transaction and coordinates writing them out as a single atomic operation. It prevents partial writes and ensures database consistency.

In .NET with Entity Framework Core, DbContext IS the Unit of Work — it tracks all changes, manages identity maps, and commits everything in a single SaveChanges() call.

The pattern becomes explicit when you need to coordinate multiple repositories in a single transaction, or when you need to dispatch domain events after a successful commit.