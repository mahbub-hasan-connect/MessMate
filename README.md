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
| Sign-up | The first screen is a simple login (email, password, Log in) with a **Create new account** button that opens sign-up. Sign-up has **Join as Manager** (names a new mess) and **Join as Member**, and needs **I agree to the Terms and Conditions** (the mess rules, opened from the link). One form creates the account, the personal profile and the mess membership, then opens the dashboard directly |
| Joining a mess | Three ways. **Invite link** (`/join/CODE`): whoever opens it and signs up is in at once; the manager sends it on WhatsApp or copies it. **Mess code**: the same 8-character code typed by hand; a new code also ends the old link. **Request**: a person finds the mess by the manager's exact phone number or email (never by mess name) and waits outside until the manager approves or declines on the Members page. The manager can switch requests off |
| Mess rules | New messes start with a default "Resident Rules and Agreement". Joining shows the rules and needs an "I agree" tick. The manager can edit them; each edit is a new version that every member must accept again |
| Roles | Manager, **co-hosts** (any number; they may enter meals and bazar for everyone and nothing else) and members. The manager can remove a member who left and make a new join code |
| Meals | Whole or half meals (e.g. 1.5). Daily entry sheet for everyone, date ranges (e.g. 0 meals while away), optional auto count per day, members change their own meals until a cut-off time the night before. No meals before the day a member moved in |
| Bazar | Memo with item lines (quantity, unit, price) and item-name suggestions while typing. "RICE", "rice" and "RicE" are stored as one item ("Rice"), so the charts never split them. Manager approval; only approved bazar counts |
| Two accounts | The **meal account** (meal deposits vs meal cost) and the **rent & bills account** (rent & bills deposits vs bill shares) are two separate pages, switched with two buttons in the top bar; each page's sidebar shows only its own sections. Meal deposits have per-member totals and a filter; rent & bills deposits show deposited / due / status per member. Profile (and members, for the manager) opens from the avatar menu |
| Bills | Flat rent, gas, electricity, water, internet, cook, Eid bonus, and any bill the manager names (Cleaning, Security...). A totals board, then a member board: each bill splits equally by default, or with **custom amounts** for some members (e.g. the master bedroom) while the rest split the remainder. Payments per member with Paid / Partly paid / Due, "mark paid", and copying last month's bills |
| Settlement | Meal rate, each member's cost and balance (running estimate while the month is open), closing a finished month locks its records |
| Dashboards | One scrolling page per account with a sidebar that highlights the section on screen. Meal dashboard for everyone (meal rate, total meals, expense, total meal deposit, net balance, members' meal balances, then spending by date and by item with % per item); each member has a "My meal account" and a "My rent & bills" board |
| Documents | On their profile a member can upload an NID card, birth certificate, job ID card and student ID card (all optional; JPG, PNG or PDF, up to 5 MB each). Only the member and the manager can open them. The files are kept in the database, because free hosts wipe their disk on every restart |
| Privacy | Members see the shared meal account only. Personal details, documents, rent and bill shares are returned only to the member themselves and the manager; the API answers 403 otherwise. Profile changes by a member wait for the manager's approval |
| Audit log | Every change to meals, bazar, deposits, bills and month closing is recorded (who, when, before, after) |

## Screenshots

Demo data, manager view.

**Meals**: daily entry, a range of days for one member, and the month board.

![Meals](docs/screenshots/meals.png)

**Bazar**: shopping memos with items, waiting for approval or approved.

![Bazar](docs/screenshots/bazar.png)

## Architecture

Clean Architecture: dependencies point inward only.

```
src/
├── MessMate.Domain          Entities and business rules (no dependencies). SettlementCalculator lives here.
├── MessMate.Application     Use-case services (who may do what), repository interfaces, request/response records.
├── MessMate.Infrastructure  EF Core (PostgreSQL), ASP.NET Core Identity, JWT, repository implementations, migrations.
└── MessMate.Api             ASP.NET Core Web API controllers, ProblemDetails error handling, OpenAPI + Swagger UI.
tests/
└── MessMate.Tests           xUnit tests for domain rules and services (in-memory fake repositories + fixed clock).
tools/
└── MessMate.DemoData        Local-only program that fills a developer's database with demo messes.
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

.NET 10 · ASP.NET Core Web API · EF Core 10 · PostgreSQL · ASP.NET Core Identity · JWT · xUnit ·
React 19 · TypeScript · MUI · MUI X Charts · Vite

## Run it locally

Requirements: .NET 10 SDK, PostgreSQL 15 or newer, Node.js 20+. On Windows, `winget install PostgreSQL.PostgreSQL.17`
installs PostgreSQL; remember the password you choose for the `postgres` user.

**1. API secrets** (kept out of the repository with User Secrets):

```powershell
cd src/MessMate.Api
dotnet user-secrets set "ConnectionStrings:Default" "Host=localhost;Database=messmate;Username=postgres;Password=<your password>"
dotnet user-secrets set "Jwt:Key" "<any random string of at least 32 characters>"
```

**2. Database** (the update command creates the `messmate` database and its tables)

```powershell
dotnet tool install --global dotnet-ef
cd src
dotnet ef database update -p MessMate.Infrastructure -s MessMate.Api
```

**Shortcut for steps 2–4 on Windows:** `powershell -ExecutionPolicy Bypass -File .\start.ps1` updates the
database, then opens the API and the frontend in two windows of their own and opens the browser.
`.\stop.ps1` stops both.

**Demo data (optional):** `powershell -ExecutionPolicy Bypass -File .\demo-data.ps1` adds three made-up messes and
17 logins that cover every state the app has (paid / partly paid / due rent, low balance, pending and rejected bazar,
join requests, co-hosts, closed months...), and prints the logins. Your own data is not touched; `-Remove` deletes only
the demo data. It runs only against a database on your own computer and is not part of the published app.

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

## Put it online for free

One Docker image holds the API and the built React app, so the whole app has one address. `render.yaml` describes it
for [Render](https://render.com); the database is a free [Neon](https://neon.com) project.

1. **Neon:** create a project in the Singapore region. Press **Connect**, switch **Connection pooling** off, and copy the
   `postgresql://...` link. It holds the password, so never commit it.
2. **Render:** choose **New > Blueprint**, pick this repository, and paste the link as `ConnectionStrings__Default`.
   Render makes the JWT key itself, and the app creates its tables on the first start.

On the free plan the app sleeps after 15 idle minutes, and the next visit takes about a minute to open.

To try the same image on your own computer:

```powershell
docker build -t messmate .
docker run -p 8080:8080 -e Database__MigrateOnStartup=true -e "Jwt__Key=<32+ random characters>" -e "ConnectionStrings__Default=Host=host.docker.internal;Database=messmate;Username=postgres;Password=<your password>" messmate
```

## Not done yet

Planned, in this order: integration tests against a real database, GitHub Actions CI, Docker Compose,
deployment, transferring the Manager role from the UI, setting a member's move-in date by hand, and a
mobile layout for the sidebar.
