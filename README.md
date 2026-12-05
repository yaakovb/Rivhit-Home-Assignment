# Time Clock

A multi-tenant time-clock SaaS: employees clock in and out of shifts, and each company manages its own employees. Every clock time comes from an external time API for the company's time zone, never from the server or browser clock. Built with ASP.NET Core (.NET 10), SQL Server and React.

**Status:** milestone 4 (Clock in/out API). The solution, the local database, `/health`, the test harness, CI, the external time source (`ITimeSource` over time.now), the data model (companies, employees, shifts, the shift audit trail, with tenant isolation) and the clock API (clock in, clock out, the current state, the history) are in place. Login and the UI arrive in milestones 5–6 ([plans](plans/), [project plan](documentation/PROJECT.md)).

## Prerequisites

- [.NET SDK 10.0.404](https://dotnet.microsoft.com/download/dotnet/10.0) or a later 10.0.4xx patch (pinned in `global.json`)
- [Docker](https://www.docker.com/products/docker-desktop/), running. It hosts the local SQL Server, and the integration tests start their own SQL Server container.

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

**The clock API.** `POST /api/shifts/clock-in`, `POST /api/shifts/clock-out`, `GET /api/shifts/current` and `GET /api/shifts?page=1&pageSize=50`, for the calling employee, who logs in with `POST /api/auth/login` and sends the token as `Authorization: Bearer <token>`; each endpoint, with its responses and examples, is in [`API.md`](documentation/API.md), and the flow behind them in [`ARCHITECTURE.md`](documentation/ARCHITECTURE.md#clock-in--out-flow). The local database starts with no company or employee; a Development seed for trying it by hand arrives later in milestone 5 (D-061). Meanwhile the integration tests exercise every endpoint over HTTP against a real SQL Server; see [`TESTING.md`](documentation/TESTING.md).

Stop the database with `docker compose down`. Add `-v` to delete its data as well.

To add a migration after a model change: `dotnet tool restore`, then `dotnet ef migrations add <Name> --project src/TimeClock.Infrastructure --output-dir Persistence/Migrations`. The API applies it on its next start.

## Test

```bash
dotnet test
```

Docker must be running. The integration tests start their own SQL Server container with [Testcontainers](https://dotnet.testcontainers.org/), so they don't need the database from step 1. The first run pulls the SQL Server image (about 1.5 GB).

To run one category: `dotnet test --filter-trait "Category=Concurrency"`. The strategy and the categories, including the five the brief's risks require (`TenantIsolation`, `TimeSourceFailure`, `Dst`, `DoubleClock`, `Concurrency`), are in [`documentation/TESTING.md`](documentation/TESTING.md). No test calls the real time provider: unit tests replay recorded answers through a stub HTTP handler, and integration tests use a fake time source (D-040).

## CI

[`.github/workflows/ci.yml`](.github/workflows/ci.yml) runs on every push and pull request. It builds with warnings as errors and runs all tests, including the integration tests against a real SQL Server.

## The time rule

Clock-in and clock-out times come only from the external time API, through `ITimeSource`, for the company's time zone. The provider is [Time.Now](https://time.now) (no key needed), asked once with one retry within a 4-second budget; if it can't give a valid answer, the clock action is rejected, never stamped with the server clock (D-012, D-013, D-037). The code is ready for a second provider, which is deferred to production; the options are compared in [`documentation/TIME_PROVIDERS.md`](documentation/TIME_PROVIDERS.md). Settings are in the `TimeSource` configuration section (provider list, base URL, timeouts), with working defaults.

The rule is about the record's time only. Everything else (logs, health, token expiry, audit timestamps) uses the server clock as usual. The rule is checked by code review (D-031), not by tooling. See [`CLAUDE.md`](CLAUDE.md) and decision D-031 in [`DECISIONS.md`](DECISIONS.md).

## Repository layout

| Path | What |
|------|------|
| `src/TimeClock.Api` | ASP.NET Core host: login, the `/api/shifts` endpoints, JWT bearer authentication, DI, `/health` |
| `src/TimeClock.Application` | Use cases (`ClockService`) and interfaces (`ITimeSource`, `ITenantContext`, `ITimeClockDbContext`) |
| `src/TimeClock.Domain` | Entities and invariants: `Company`, `Employee`, `Shift`, `ShiftAuditEntry` |
| `src/TimeClock.Infrastructure` | EF Core `DbContext` with the tenant query filters, the migrations, the time.now client and the failover time source |
| `tests/TimeClock.UnitTests` | Unit tests (xUnit v3, Shouldly) |
| `tests/TimeClock.IntegrationTests` | Integration tests against a real SQL Server (Testcontainers) |
| `documentation/` | [Architecture](documentation/ARCHITECTURE.md), [API](documentation/API.md), [data model](documentation/DATA.md), [testing](documentation/TESTING.md), [time providers](documentation/TIME_PROVIDERS.md), [project plan](documentation/PROJECT.md), [AI development guide](documentation/AI_DEVELOPMENT_GUIDE.md) |
| `DECISIONS.md` | Every decision, with alternatives and limitations |
| `plans/` | One plan per milestone, each with its Claude corrections |
| `CLAUDE.md`, `.claude/` | How Claude Code works on this repo: rules, skills, agents |

## Credits

Current time by [Time.Now](https://time.now), whose free API this project uses. Its terms ask for this link.
