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
| Home page | Visitors first see what MessMate is for and what it solves, with a **Get started free** button that opens the log in page (`/signin`). Invite links (`/join/CODE`) still open sign-up directly |
| Sign-up | The log in page is simple (email, password, Log in) with a **Create new account** button that opens sign-up. Sign-up has **Join as Manager** (names a new mess) and **Join as Member**, and needs **I agree to the Terms and Conditions** (the mess rules, opened from the link). One form creates the account, the personal profile and the mess membership, then opens the dashboard directly |
| Joining a mess | Three ways. **Invite link** (`/join/CODE`): whoever opens it and signs up is in at once; the manager sends it on WhatsApp or copies it. **Mess code**: the same 8-character code typed by hand; a new code also ends the old link. **Request**: a person finds the mess by the manager's exact phone number or email (never by mess name) and waits outside until the manager approves or declines on the Members page. The manager can switch requests off |
| Mess rules | New messes start with a default "Resident Rules and Agreement". Joining shows the rules and needs an "I agree" tick. The manager can edit them; each edit is a new version that every member must accept again |
| Roles | Manager, **co-hosts** (any number; they may enter meals and bazar for everyone and nothing else) and members. The manager can remove a member who left and make a new join code |
| Meals | Whole or half meals (e.g. 1.5). Daily entry sheet for everyone, date ranges (e.g. 0 meals while away), optional auto count per day, members change their own meals until a cut-off time the night before. No meals before the day a member moved in |
| Bazar | Memo with item lines (quantity, unit, price) and item-name suggestions while typing. "RICE", "rice" and "RicE" are stored as one item ("Rice"), so the charts never split them. Manager approval; only approved bazar counts |
| Two accounts | The **meal account** (meal deposits vs meal cost) and the **rent & bills account** (rent & bills deposits vs bill shares) are two separate pages, switched with two buttons in the top bar; each page's sidebar shows only its own sections. Meal deposits have per-member totals and a filter; rent & bills deposits show deposited / due / status per member. Profile (and members, for the manager) opens from the avatar menu |
| Bills | Flat rent, gas, electricity, water, internet, cook, Eid bonus, and any bill the manager names (Cleaning, Security...). A totals board, then a member board: each bill splits equally by default, or with **custom amounts** for some members (e.g. the master bedroom) while the rest split the remainder. Payments per member with Paid / Partly paid / Due, "mark paid", and copying last month's bills |
| Settlement | Meal rate, each member's cost and balance (running estimate while the month is open), closing a finished month locks its records |
| Dashboards | One scrolling page per account with a sidebar that highlights the section on screen. Meal dashboard for everyone (meal rate, total meals, expense, total meal deposit, net balance, members' meal balances, then spending by date and by item with % per item); each member has a "My meal account" and a "My rent & bills" board |
| Documents | On their profile a member can upload an NID card, birth certificate, job ID card and student ID card (all optional; JPG, PNG or PDF, up to 5 MB each). Only the member and the manager can open them. Files are kept outside the web folder, in `App_Data/uploads` (setting `FileStorage:Root`) |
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

**Shortcut for steps 2–4 on Windows:** `powershell -ExecutionPolicy Bypass -File .\start.ps1` updates the
database, then opens the API and the frontend in two windows of their own and opens the browser.
`.\stop.ps1` stops both.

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
deployment, transferring the Manager role from the UI, setting a member's move-in date by hand, and a
mobile layout for the sidebar.
