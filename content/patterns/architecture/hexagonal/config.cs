// Project structure for Hexagonal Architecture:
//
// src/
//   Core/                  <-- Application Core (zero deps)
//     Ports/
//       Driving/           <-- IOrderApplicationService
//       Driven/            <-- IOrderRepository, IEmailSender
//     Domain/              <-- Aggregates, VOs, Events
//     UseCases/            <-- Implementations of driving ports
//   Adapters/
//     Driving/
//       Http/              <-- ASP.NET Core controllers
//       Grpc/              <-- gRPC handlers
//     Driven/
//       Persistence/       <-- EF Core repositories
//       Messaging/         <-- RabbitMQ, Azure SB publishers
//       Email/             <-- SendGrid, SMTP adapters
//   Tests/
//     Unit/                <-- Core tested with in-memory adapters