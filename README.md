# Time Clock

A multi-tenant time-clock SaaS: employees clock in and out of shifts, and each company manages its own employees. Every clock time comes from an external time API for the company's time zone, never from the server or browser clock. Built with ASP.NET Core (.NET 10), SQL Server and React.

**What's built:** the clock API (clock in, clock out, the current state, the history) with times from time.now and a failover-ready time source; tenant isolation; login with JWT and two roles; the company admin's endpoints (every shift, forgotten clock-outs and their audited correction, employees, an employee's month); a simple React UI; rate limits, structured logs, HTTPS and CORS. All nine milestones (0 to 8) are closed, and the final gates passed: `/complete-mvp`, then `grade-me` with no red flag ([plan 08](plans/08-docs-submission.md)).

## Deliverables

| The brief asks for | Where |
|--------------------|-------|
| The code: ASP.NET Core API, SQL Server schema and migrations, React UI | [src/](src/), [web/](web/), [migrations](src/TimeClock.Infrastructure/Persistence/Migrations/); architecture in [ARCHITECTURE.md](documentation/ARCHITECTURE.md), endpoints in [API.md](documentation/API.md), schema in [DATA.md](documentation/DATA.md) |
| Tests, including the time and DST edge cases | [tests/](tests/), [web/src](web/src/); strategy and required categories in [TESTING.md](documentation/TESTING.md) |
| How to run it locally, including the database | This README, from [Prerequisites](#prerequisites) |
| Decisions, alternatives, edge cases, what we chose not to do, known limitations | [DECISIONS.md](DECISIONS.md) |
| A production chapter: what's missing for paying customers, and what exists | [PRODUCTION.md](documentation/PRODUCTION.md) |
| `CLAUDE.md`, the `.claude/` folder and the work plans | [CLAUDE.md](CLAUDE.md), [.claude/](.claude/), [plans/](plans/), explained in the [AI development guide](documentation/AI_DEVELOPMENT_GUIDE.md) |
| Where Claude Code helped, and where it had to be corrected | [CLAUDE_CODE_NOTES.md](documentation/CLAUDE_CODE_NOTES.md), drawn from each plan's "Claude corrections" table |
| A meaningful commit history | `git log`: one logical change per commit, one branch per milestone (D-008) |

## Prerequisites

- [.NET SDK 10.0.404](https://dotnet.microsoft.com/download/dotnet/10.0) or a later 10.0.4xx patch (pinned in `global.json`)
- [Docker](https://www.docker.com/products/docker-desktop/), running. It hosts the local SQL Server, and the integration tests start their own SQL Server container.
- [Node.js 24](https://nodejs.org/) with npm, for the UI in `web/`.

## Run locally

All commands run from the repository root.

**1. Start SQL Server.** Copy `.env.example` to `.env` (git-ignored) and set `MSSQL_SA_PASSWORD` to a strong password: at least 8 characters, using three of upper case, lower case, digits and symbols.

```bash
cp .env.example .env          # PowerShell: Copy-Item .env.example .env
# edit .env and set MSSQL_SA_PASSWORD
docker compose up -d
docker compose ps             # wait until the container shows "healthy"
```

**2. Give the API its connection string.** It's kept in .NET user-secrets, never in `appsettings*.json`. Use the same password as in `.env`:

```bash
dotnet user-secrets set "ConnectionStrings:TimeClock" "Server=127.0.0.1,1433;Database=TimeClock;User Id=sa;Password=<your password>;TrustServerCertificate=True" --project src/TimeClock.Api
```

Use `127.0.0.1`, not `localhost`: `docker-compose.yml` publishes SQL Server on `127.0.0.1` only, and on machines where `localhost` resolves to IPv6 first the connection times out. If you changed `SQL_PORT` in `.env`, use that port instead of `1433`. Outside development, set the `ConnectionStrings__TimeClock` environment variable instead.

Then give it a key for signing login tokens, at least 32 bytes and random. The API refuses to start without one (D-059):

```bash
dotnet user-secrets set "Jwt:SigningKey" "$(openssl rand -base64 48)" --project src/TimeClock.Api
# PowerShell 7: dotnet user-secrets set "Jwt:SigningKey" ([Convert]::ToBase64String([Security.Cryptography.RandomNumberGenerator]::GetBytes(48))) --project src/TimeClock.Api
```

Outside development, set the `Jwt__SigningKey` environment variable instead.

**3. Run the API.**

```bash
dotnet run --project src/TimeClock.Api --launch-profile http
```

At startup the API applies its EF Core migrations, creating the `TimeClock` database on first run (D-044). If it can't reach the database, it stops with the SQL error instead of starting, so check the connection string and that the container is healthy; without a signing key it stops with a message naming `Jwt:SigningKey`. Then open <http://localhost:5168/health>: it returns `Healthy` (200), or `Unhealthy` (503) if the database is lost while the API runs. If the time provider's last call failed, it returns `Degraded`, still with 200: clocking is rejected until the provider is back, but the rest of the API works (D-039).

**4. Run the UI.** In a second terminal, with the API running:

```bash
cd web
npm ci
npm run dev
```

Then open <http://localhost:5173>. The Vite dev server sends `/api` to the API on port 5168, so the browser sees one origin and the API needs no CORS (D-067). If the API isn't running, the UI says the server can't be reached. The token is kept in memory only, so reloading the page means logging in again (D-060).

**The API.** An employee logs in with `POST /api/auth/login` and sends the token as `Authorization: Bearer <token>`. The clock endpoints are under `/api/shifts` (clock in, clock out, the current state, the history), and the company admin's under `/api/admin` (the company's shifts, the overdue ones, closing a forgotten shift, employees, one employee's month). Each endpoint, with its responses and examples, is in [`API.md`](documentation/API.md), and the flow behind them in [`ARCHITECTURE.md`](documentation/ARCHITECTURE.md#clock-in--out-flow).

## Try it

**1. Seed the demo users.** In Development the API creates a demo company (`Demo`, `Europe/Zurich`) with an admin, `admin@demo.example`, and an employee, `employee@demo.example`, both with the password you set here (at least 10 characters). It's never in the repo, and without it nothing is seeded (D-061). Set it, then start the API as in step 3 above (stop it first if it's running):

```bash
dotnet user-secrets set "DevSeed:Password" "<at least 10 characters>" --project src/TimeClock.Api
dotnet run --project src/TimeClock.Api --launch-profile http
```

The log says `Development seed created the Demo company with an admin and an employee`. It seeds only a database with no company, so later starts add nothing. Outside Development the seed never runs.

**2. In the browser.** With the UI running (step 4 of "Run locally"), open <http://localhost:5173>:

- Log in as `employee@demo.example`. One button reads "Clock in" or "Clock out"; the time comes from time.now, never from the browser. Below it are your shifts, in the company's time zone.
- Log out and log in as `admin@demo.example`. An admin clocks like anyone else, and also sees the forgotten clock-outs (open for more than 12 hours), the employees (add one with an initial password, deactivate or reactivate one), and, by clicking a name, that employee's shifts and total time for a month picked from a drop-down.

Closing a forgotten clock-out has no screen (D-079); it's done through the API, as in step 5 below.

**3. Clock in and out as the employee, with curl.** In another terminal (bash; the `sed` picks the token out of the JSON):

```bash
API=http://localhost:5168
PASSWORD='<the seed password>'
TOKEN=$(curl -s -X POST $API/api/auth/login -H "Content-Type: application/json" \
  -d "{\"email\":\"employee@demo.example\",\"password\":\"$PASSWORD\"}" | sed -E 's/.*"accessToken":"([^"]+)".*/\1/')

curl -s -X POST $API/api/shifts/clock-in  -H "Authorization: Bearer $TOKEN"   # 201, the time from time.now
curl -s         $API/api/shifts/current   -H "Authorization: Bearer $TOKEN"   # isClockedIn: true
curl -s -X POST $API/api/shifts/clock-in  -H "Authorization: Bearer $TOKEN"   # 409 Already clocked in
curl -s -X POST $API/api/shifts/clock-out -H "Authorization: Bearer $TOKEN"   # 200, with durationSeconds
curl -s        "$API/api/shifts?page=1&pageSize=10" -H "Authorization: Bearer $TOKEN"
```

**4. Look as the admin.**

```bash
ADMIN=$(curl -s -X POST $API/api/auth/login -H "Content-Type: application/json" \
  -d "{\"email\":\"admin@demo.example\",\"password\":\"$PASSWORD\"}" | sed -E 's/.*"accessToken":"([^"]+)".*/\1/')

curl -s $API/api/admin/shifts          -H "Authorization: Bearer $ADMIN"   # every employee's shifts
curl -s $API/api/admin/shifts/overdue  -H "Authorization: Bearer $ADMIN"   # open for more than 12 hours
curl -s $API/api/admin/employees       -H "Authorization: Bearer $ADMIN"
curl -s $API/api/admin/employees/2/shifts -H "Authorization: Bearer $ADMIN"   # Ben's month: shifts, total, months to choose from
curl -s $API/api/admin/employees       -H "Authorization: Bearer $TOKEN" -o /dev/null -w "%{http_code}\n"   # 403: the employee isn't an admin
```

**5. Correct a forgotten clock-out as the admin.** The one record time a person states instead of the time provider (D-065): only for an open shift, after its clock-in and at least a minute before now, with a reason. Here the employee clocks in and "forgets"; two minutes later the admin closes the shift at a time they state, in UTC:

```bash
SHIFT=$(curl -s -X POST $API/api/shifts/clock-in -H "Authorization: Bearer $TOKEN" | sed -E 's/.*"id":([0-9]+).*/\1/')
sleep 120
AT=$(date -u -d '75 seconds ago' +%Y-%m-%dT%H:%M:%SZ)   # macOS: date -u -v-75S +%Y-%m-%dT%H:%M:%SZ

curl -s -X POST $API/api/admin/shifts/$SHIFT/close -H "Authorization: Bearer $ADMIN" -H "Content-Type: application/json" \
  -d "{\"clockOutUtc\":\"$AT\",\"reason\":\"Forgot to clock out, confirmed by phone\"}"   # 200, clockOutSource: correction
curl -s -X POST $API/api/admin/shifts/$SHIFT/close -H "Authorization: Bearer $ADMIN" -H "Content-Type: application/json" \
  -d "{\"clockOutUtc\":\"$AT\",\"reason\":\"Again\"}" -o /dev/null -w "%{http_code}\n"   # 409: a closed shift is never edited
```

A token lasts 8 hours; log in again after that. The integration tests exercise every endpoint over HTTP against a real SQL Server; see [`TESTING.md`](documentation/TESTING.md).

## Logs

The API writes one JSON object per line to the console (Serilog's compact format, D-073). Each request's lines carry `CompanyId`, `EmployeeId` and `CorrelationId`; the correlation id is the `traceId` in every error response, so a reported error leads to its lines. Levels are set in the `Serilog` section of `appsettings.json`. No emails, passwords or tokens are logged.

## Rate limits

Login is limited per email (5 attempts per 60 seconds) with a ceiling per client IP address (100 per 60 seconds), so colleagues behind one office address don't block each other as long as fewer than 100 log in within a minute (the per-address ceiling is a flood guard; raise `RateLimiting:LoginPerAddress` for a larger site); clock-in and clock-out are limited per employee (10 per 60 seconds), D-072. Past the limit the API answers `429` with a `Retry-After` header. The limits are in the `RateLimiting` section of `appsettings.json`.

## HTTPS and CORS

Outside Development and Testing (the integration tests' environment) the API redirects `http` to `https` and sends HSTS (D-074). The redirect needs the https port, which it finds from Kestrel's https binding, or set `ASPNETCORE_HTTPS_PORT`. Browsers may call the API from another origin only if it's listed in `Cors:AllowedOrigins` (for example `Cors__AllowedOrigins__0=https://app.example.com`); the list is empty by default, since the UI goes through the Vite proxy.

## Housekeeping

Stop the database with `docker compose down`. Add `-v` to delete its data as well.

To add a migration after a model change: `dotnet tool restore`, then `dotnet ef migrations add <Name> --project src/TimeClock.Infrastructure --output-dir Persistence/Migrations`. The API applies it on its next start.

## Test

```bash
dotnet test
```

Docker must be running. The integration tests start their own SQL Server container with [Testcontainers](https://dotnet.testcontainers.org/), so they don't need the database from step 1. The first run pulls the SQL Server image (about 1.5 GB).

To run one category: `dotnet test --filter-trait "Category=Concurrency"`. The strategy and the categories, including the five the brief's risks require (`TenantIsolation`, `TimeSourceFailure`, `Dst`, `DoubleClock`, `Concurrency`), are in [`documentation/TESTING.md`](documentation/TESTING.md). No test calls the real time provider: unit tests replay recorded answers through a stub HTTP handler, and integration tests use a fake time source (D-040).

The UI's tests (Vitest and React Testing Library, with `fetch` stubbed) run with `cd web && npm test`. They run with the process in a time zone far from Zurich, so a time shown in the browser's zone instead of the company's fails them (D-070).

## CI

[`.github/workflows/ci.yml`](.github/workflows/ci.yml) runs on every push and pull request. It builds with warnings as errors and runs all tests, including the integration tests against a real SQL Server. A separate `web` job installs the UI, type-checks, lints, tests and builds it on Node 24. Each action is pinned to a commit SHA, with its version in a comment, so a moved tag can't change what runs.

## The time rule

Clock-in and clock-out times come only from the external time API, through `ITimeSource`, for the company's time zone. The provider is [Time.Now](https://time.now) (no key needed), asked once with one retry within a 4-second budget; if it can't give a valid answer, the clock action is rejected, never stamped with the server clock (D-012, D-013, D-037). The code is ready for a second provider, which is deferred to production; the options are compared in [`documentation/TIME_PROVIDERS.md`](documentation/TIME_PROVIDERS.md). Settings are in the `TimeSource` configuration section (provider list, base URL, timeouts, the drift that logs a warning), with working defaults.

**The one exception (D-065):** a company admin can close a forgotten open shift at a time they state, with a required reason, at least a minute before now (`POST /api/admin/shifts/{id}/close`). It's recorded with `ClockOutSource = "correction"` and a `Corrected` audit entry, so it's never mistaken for a provider time. Closed shifts and clock-in times are never edited.

The rule is about the record's time only. Everything else (logs, health, token expiry, audit timestamps) uses the server clock as usual. The rule is checked by code review (D-031), not by tooling. See [`CLAUDE.md`](CLAUDE.md) and decision D-031 in [`DECISIONS.md`](DECISIONS.md).

## Repository layout

| Path | What |
|------|------|
| `src/TimeClock.Api` | ASP.NET Core host: login, the `/api/shifts` and `/api/admin` endpoints, JWT bearer authentication and the role policies, DI, `/health` |
| `src/TimeClock.Application` | Use cases (`ClockService`, `AccountService`, `AdminService`) and interfaces (`ITimeSource`, `ITenantContext`, `ITimeClockDbContext`) |
| `src/TimeClock.Domain` | Entities and invariants: `Company`, `Employee`, `Shift`, `ShiftAuditEntry` |
| `src/TimeClock.Infrastructure` | EF Core `DbContext` with the tenant query filters, the migrations, the Development seed, the token service, the time.now client and the failover time source |
| `web` | The React UI (Vite, TypeScript): login, the clock button and history, the admin screens, and their tests |
| `tests/TimeClock.UnitTests` | Unit tests (xUnit v3, Shouldly) |
| `tests/TimeClock.IntegrationTests` | Integration tests against a real SQL Server (Testcontainers) |
| `documentation/` | [Architecture](documentation/ARCHITECTURE.md), [API](documentation/API.md), [data model](documentation/DATA.md), [testing](documentation/TESTING.md), [time providers](documentation/TIME_PROVIDERS.md), [project plan](documentation/PROJECT.md), [production chapter](documentation/PRODUCTION.md), [AI development guide](documentation/AI_DEVELOPMENT_GUIDE.md), [notes on working with Claude Code](documentation/CLAUDE_CODE_NOTES.md) |
| `DECISIONS.md` | Every decision, with alternatives and limitations |
| `plans/` | One plan per milestone, each with its Claude corrections |
| `CLAUDE.md`, `.claude/` | How Claude Code works on this repo: rules, skills, agents |

## Credits

Current time by [Time.Now](https://time.now), whose free API this project uses. Its terms ask for this link.
