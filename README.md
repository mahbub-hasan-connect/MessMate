# MessMate

A mess (shared hostel/flat) management system that replaces the paper khata and the monthly spreadsheet: membership, meals, itemised bazar, deposits, rent, month-end settlement, notifications and analytics.

> Status: **Day 1 — solution foundation** (domain model for membership + database setup).

## Problem

Mess accounts are kept by hand. Month-end calculation takes hours, memos get lost, members dispute meal counts, and personal rent is mixed with shared meal costs.

## Architecture

Clean Architecture — dependencies point inward only.

```
src/
├── MessMate.Domain          Entities, enums, business rules. No dependencies.
├── MessMate.Application     Use cases and services. Depends on Domain.
├── MessMate.Infrastructure  EF Core (SQL Server), later Identity, files, email, AI.
└── MessMate.Api             ASP.NET Core Web API, OpenAPI + Swagger UI.
tests/
└── MessMate.Tests           xUnit tests for business rules.
```

Key design choices:

- **Rich domain model** — entities change state only through methods (`Approve()`, `MarkAsLeft()`), which check the rules.
- **One Manager per mess** — enforced in code *and* by a filtered unique index in the database.
- **Versioned rules** — members accept a specific rules version; changing the rules creates a new version.
- **Audit timestamps** — `CreatedAtUtc` / `UpdatedAtUtc` filled automatically in `AppDbContext`.
- **ProblemDetails errors** — broken business rules return 400 with a clear message.

## Tech stack

.NET 10 · ASP.NET Core Web API · EF Core 10 · SQL Server · xUnit · OpenAPI/Swagger UI

## Getting started (local)

Requirements: Visual Studio 2026, .NET 10 SDK, SQL Server Express.

1. Open `MessMate.sln` in Visual Studio.
2. Right-click **MessMate.Api** → **Manage User Secrets** and add:
   ```json
   {
     "ConnectionStrings": {
       "Default": "Server=.\\SQLEXPRESS;Database=MessMateDb;Trusted_Connection=True;TrustServerCertificate=True"
     }
   }
   ```
3. **Tools → NuGet Package Manager → Package Manager Console**
   - Default project: `MessMate.Infrastructure`
   - Startup project: `MessMate.Api`
   ```powershell
   Add-Migration InitialCreate -OutputDir Persistence/Migrations
   Update-Database
   ```
4. Press **F5** — Swagger opens at `/swagger`.
5. Run tests: **Test → Run All Tests**.

## Code standards

- Shared build rules in `Directory.Build.props` (nullable on, warnings as errors, XML docs).
- Formatting and naming in `.editorconfig`.
- Secrets never committed — connection strings live in User Secrets.
- Commit messages follow Conventional Commits (`feat:`, `fix:`, `test:`, `chore:`).

## Roadmap

| Phase | Scope |
| --- | --- |
| 1 — Core web | Registration, meals, bazar, money, settlement, privacy, permissions, dashboards, key notifications |
| 2 — Chat, AI, automation | SignalR chat, AI memo scanner, Banglish meal-off, web push and email |
| 3 — Mobile | PWA, .NET MAUI app |
