Hexagonal Architecture (Alistair Cockburn, 2005) — also called Ports & Adapters — expresses the same dependency rule as Clean Architecture but frames it differently:

  PORTS    — Interfaces defined by the application core. The 'what' it needs.
  ADAPTERS — Implementations of ports for specific technologies. The 'how'.

There are two types of ports:
  DRIVING PORTS   — how external actors (HTTP, CLI, tests) drive your application
  DRIVEN PORTS    — how your application drives external systems (DB, email, broker)

The application core has ZERO knowledge of any technology. You can swap any adapter without touching the core. You can test the entire core by replacing every adapter with a test double.