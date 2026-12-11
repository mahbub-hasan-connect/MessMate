# MessMate

A web app for a bachelor **mess** (shared flat or hostel) in Bangladesh. It replaces the paper khata
and the month-end spreadsheet: members turn meals on/off, record bazar (shopping) memos, the Manager
records deposits, and the app calculates the **meal rate** and each member's balance.

![Dashboard](docs/screenshots/dashboard.png)

## The problem

In a typical mess, one member (the Manager) keeps meal counts and bazar memos on paper. At month end,
they calculate by hand:

```
meal rate   = total bazar cost ÷ total meals
meal cost   = my meals × meal rate
my balance  = my deposit − my meal cost     (negative → I must pay, positive → I get money back)
```

It takes hours, memos get lost, and members argue about meal counts. Room rent is often mixed in
with the meal money.

## What it does

| Area | Implemented |
| --- | --- |
| Accounts | Register / login with ASP.NET Core Identity + JWT, lockout after 5 failed attempts |
| Membership | Create a mess (creator becomes Manager), join by 8-character code, Manager approves → activates, versioned mess rules |
| Meals | 3 meals/day by default; members change their own meals until a cut-off time the night before; Manager can change anyone's; guest meals; monthly meal board |
| Bazar | Memo with item lines (quantity, unit, price), unit conversion (500 g → 0.5 kg), Manager approval; only approved bazar counts |
| Deposits | Manager records money received; visible to all members |
| Settlement | Meal rate, each member's cost and balance (running estimate while the month is open), closing a finished month locks its records |
| Rent | Monthly room rent per member, kept separate from meal cost |
| Dashboard | Meal rate, my balance, meals to cook today, cash in hand, bazar per day and per category charts, member balances |
| Audit log | Every change to meals, bazar, deposits and month closing is recorded (who, when, before, after) |

## Architecture

Clean Architecture: dependencies point inward only.

```
src/
├── MessMate.Domain          Entities and business rules (no dependencies). SettlementCalculator lives here.
├── MessMate.Application     Use-case services (who may do what), repository interfaces, request/response records.
├── MessMate.Infrastructure  EF Core (SQL Server), ASP.NET Core Identity, JWT, repository implementations, migrations.
└── MessMate.Api             ASP.NET Core Web API controllers, ProblemDetails error handling, OpenAPI + Swagger UI.
tests/
└── MessMate.Tests           xUnit tests for domain rules and services (in-memory fake repositories + fixed clock).
client/                      React + TypeScript + MUI frontend (Vite).
```

Design choices worth knowing:

- **Rich domain model**: entities change only through methods (`Approve()`, `Close()`), which check the rules.
- **Settlement is a pure function** (`SettlementCalculator`): no database, no clock, so every edge case is unit tested
  (zero meals, repeating rates like 333.33…, rounding). The rate is kept at full precision; only each member's cost is rounded.
- **Closing a month** sets its status to Closed; meals, bazar and deposits of a closed month can no longer change.
- **Time is injected** (`TimeProvider`), so tests can say "it is 21:59 on 23 Nov" and check the meal cut-off exactly.
- **Errors** come back as RFC 9457 ProblemDetails: broken business rule → 400, not allowed → 403, not found → 404.

## Tech stack

.NET 10 · ASP.NET Core Web API · EF Core 10 · SQL Server · ASP.NET Core Identity · JWT · xUnit ·
React 19 · TypeScript · MUI · MUI X Charts · Vite

## Run it locally

Requirements: .NET 10 SDK, SQL Server (Express is fine), Node.js 20+.

**1. API secrets** (kept out of the repository with User Secrets):

```powershell
cd src/MessMate.Api
dotnet user-secrets set "ConnectionStrings:Default" "Server=.\SQLEXPRESS;Database=MessMateDb;Trusted_Connection=True;TrustServerCertificate=True"
dotnet user-secrets set "Jwt:Key" "<any random string of at least 32 characters>"
```

**2. Database**

```powershell
dotnet tool install --global dotnet-ef
cd src
dotnet ef database update -p MessMate.Infrastructure -s MessMate.Api
```

**3. API** (Swagger UI at http://localhost:5161/swagger)

```powershell
cd src/MessMate.Api
dotnet run --launch-profile http
```

**4. Frontend** (http://localhost:5173; `/api` calls are proxied to the API)

```powershell
cd client
npm install
npm run dev
```

**5. Tests**

```powershell
dotnet test
```

## Not done yet

Planned, in this order: integration tests against a real database, GitHub Actions CI, Docker Compose,
deployment, rent payment tracking, leaving the mess / transferring the Manager role from the UI.
