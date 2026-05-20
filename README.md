# C# Design Patterns Reference

A self-hosted reference app for C# design patterns, built with **Clean Architecture** principles throughout.

**Stack:** ASP.NET Core 9 · EF Core + SQLite · FTS5 full-text search · React 18 · TypeScript · Vite · Docker

---

## Architecture Overview

```
patterns-app/
│
├── content/                         ← ALL pattern data lives here (no hardcoding)
│   ├── categories.json              ← Category metadata (label, color, icon)
│   └── patterns/
│       └── {category}/
│           └── {pattern}/
│               ├── meta.json        ← title, subtitle, tags, order
│               ├── overview.md      ← plain-text overview
│               ├── diagram.txt      ← ASCII diagram (optional)
│               ├── example.cs       ← C# code example
│               ├── config.cs        ← DI/config example (optional)
│               ├── concepts.json    ← [{ name, desc }]
│               ├── analysis.json    ← { pros[], cons[], when }
│               ├── packages.json    ← [{ name, desc, cmd }] (optional)
│               └── notes.json       ← string[] (optional)
│
├── src/
│   ├── DesignPatterns.sln
│   │
│   ├── DesignPatterns.Domain/       ← Zero external dependencies
│   │   ├── Entities/                  Category, Pattern, Concept, Tag, etc.
│   │   └── Repositories/              IPatternRepository, ICategoryRepository
│   │
│   ├── DesignPatterns.Application/  ← Depends only on Domain
│   │   ├── DTOs/                      Response DTOs (mirror TypeScript types)
│   │   └── Queries/                   GetCategoriesQuery, GetPatternDetailQuery,
│   │                                  SearchPatternsQuery
│   │
│   ├── DesignPatterns.Infrastructure/ ← EF Core + SQLite + seeding
│   │   ├── Persistence/
│   │   │   ├── AppDbContext.cs        EF Core context + FTS5 setup
│   │   │   ├── Migrations/            EF migrations
│   │   │   └── Repositories/          Concrete repository implementations
│   │   ├── Seeding/
│   │   │   ├── ContentLoader.cs       Reads content/ directory
│   │   │   └── DatabaseSeeder.cs      Migrates + seeds on first boot
│   │   └── InfrastructureServiceExtensions.cs
│   │
│   └── DesignPatterns.Web/          ← ASP.NET Core host
│       ├── Program.cs               Startup + seeding + middleware
│       ├── Endpoints/
│       │   └── PatternEndpoints.cs  GET /api/categories, /api/patterns/{cat}/{key},
│       │                            GET /api/search, GET /api/health
│       ├── wwwroot/                 Built React SPA (generated, not committed)
│       └── appsettings.json
│
├── frontend/                        ← React + TypeScript + Vite
│   └── src/
│       ├── types/index.ts           TypeScript types mirroring C# DTOs
│       ├── api/client.ts            Typed fetch wrapper
│       ├── hooks/useData.ts         useCategories, usePattern, useSearch
│       └── components/
│           ├── Sidebar.tsx
│           ├── PatternDetail.tsx
│           ├── SearchOverlay.tsx    Debounced, server-side FTS5 search
│           └── CodeBlock.tsx        C# syntax highlighter
│
├── Dockerfile                       Multi-stage build (Node → .NET SDK → Runtime)
├── docker-compose.yml
└── README.md
```

### Dependency Rules

```
Domain ← Application ← Infrastructure ← Web
                                ↑
                            Frontend (separate process / built into wwwroot)
```

Domain has zero NuGet dependencies. Application knows nothing about EF Core or HTTP.

---

## Running Locally

### Prerequisites

| Tool        | Version |
|-------------|---------|
| .NET SDK    | 9.0+    |
| Node.js     | 20+     |

### Backend

```bash
cd src/DesignPatterns.Web
dotnet run
# API: http://localhost:5000
# On first run: migrates SQLite, seeds from content/, builds FTS5 index
```

### Frontend (separate terminal)

```bash
cd frontend
npm install
npm run dev
# UI: http://localhost:3000
# /api requests are proxied to :5000 automatically
```

---

## Production — Docker (one command)

```bash
docker compose up --build
# → http://localhost:8080
```

The SQLite database is persisted in a named Docker volume (`db_data`).  
The `content/` directory is mounted as a read-only volume — edit patterns without rebuilding.

---

## Hosting

### Railway

1. Push to GitHub
2. Create a new project → "Deploy from GitHub repo"
3. Railway detects the `Dockerfile` automatically
4. Add a persistent volume mounted at `/data`
5. Set environment variables:
   - `Database__Path` = `/data/patterns.db`
   - `Content__Path` = `/app/content`

### Fly.io

```bash
fly launch         # detects Dockerfile
fly volumes create db_data --size 1
# Edit fly.toml to mount volume at /data
fly deploy
```

### Any VPS (manual Docker)

```bash
git clone <your-repo>
cd patterns-app
docker compose up -d
```

---

## Adding a New Pattern

No code changes required. Just add a folder:

```
content/patterns/{categoryKey}/{patternKey}/
    meta.json
    overview.md
    example.cs
    analysis.json
```

Then either:
- **Development**: Delete `patterns.dev.db` and restart `dotnet run` — re-seeds automatically
- **Production (Docker)**: Delete the volume and restart, or add a re-seed endpoint

### meta.json format

```json
{
  "title":    "Circuit Breaker",
  "subtitle": "Prevent cascading failures in distributed systems",
  "tags":     ["Resilience", "Behavioral", "Polly"],
  "order":    11
}
```

### analysis.json format

```json
{
  "pros": ["Prevents cascading failures", "Self-healing"],
  "cons": ["Adds latency", "State management overhead"],
  "when": "Use when calling external services that may fail intermittently."
}
```

### concepts.json format

```json
[
  { "name": "Closed State",    "desc": "Normal operation — requests pass through." },
  { "name": "Open State",      "desc": "Failure threshold exceeded — requests fail fast." },
  { "name": "Half-Open State", "desc": "Trial requests to check if the service recovered." }
]
```

### packages.json format

```json
[
  {
    "name": "Polly",
    "desc": "The standard resilience library for .NET.",
    "cmd":  "dotnet add package Polly"
  }
]
```

---

## Adding a New Category

Edit `content/categories.json`:

```json
{
  "resilience": {
    "label": "Resilience",
    "icon":  "[R]",
    "color": "#14b8a6",
    "order": 5
  }
}
```

Then add your patterns under `content/patterns/resilience/`.

---

## API Reference

| Method | Route                          | Description                              |
|--------|-------------------------------|------------------------------------------|
| `GET`  | `/api/categories`             | All categories + lightweight pattern list |
| `GET`  | `/api/patterns/{cat}/{key}`   | Full pattern detail                       |
| `GET`  | `/api/search?q=...`           | Full-text search (FTS5)                  |
| `GET`  | `/api/health`                 | Health check for hosting platforms       |

---

## Re-seeding

To pick up new patterns from the `content/` directory in production:

```bash
# Delete the database file and restart — seeder runs automatically on empty DB
docker compose down
docker volume rm patterns-app_db_data
docker compose up -d
```

In development, just delete `patterns.dev.db` in the Web project directory.
