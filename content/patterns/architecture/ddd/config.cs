// Program.cs — Domain layer has no DI registrations needed
// The domain is pure C# — no framework dependencies

// Recommended project structure:
//
//   src/
//     YourApp.Domain/          <-- No dependencies
//       Aggregates/
//       ValueObjects/
//       Events/
//       Repositories/         <-- interfaces only
//       Services/             <-- domain services
//     YourApp.Application/    <-- depends on Domain
//     YourApp.Infrastructure/ <-- depends on Application
//     YourApp.Web/            <-- depends on Application