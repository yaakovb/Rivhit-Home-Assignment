# Time Clock

A multi-tenant time-clock SaaS: employees clock in and out of shifts, and each company manages its own employees. Every clock time comes from an external time API for the company's time zone, never from the server or browser clock. Built with ASP.NET Core (.NET 10), SQL Server and React.

**Status:** milestone 2 (Time source). The solution, the local database, `/health`, the test harness, CI and the external time source (`ITimeSource` over time.now) are in place. The clock-in/out features arrive in milestones 3–6 ([plans](plans/), [project plan](documentation/PROJECT.md)).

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
dotnet user-secrets set "ConnectionStrings:TimeClock" "Server=localhost,1433;Database=TimeClock;User Id=sa;Password=<your password>;TrustServerCertificate=True" --project src/TimeClock.Api
```

If you changed `SQL_PORT` in `.env`, use that port instead of `1433`. A wrong port also gives the 503 described below, so check it first. Outside development, set the `ConnectionStrings__TimeClock` environment variable instead.

**3. Run the API.**

```bash
dotnet run --project src/TimeClock.Api --launch-profile http
```

Then open <http://localhost:5168/health>. It returns `Unhealthy` (HTTP 503) until milestone 3. The API checks its own `TimeClock` database, which the first migration creates in milestone 3. A 503 here means the check works. Once the database exists, it returns `Healthy` (200). If the time provider's last call failed, it returns `Degraded`, still with 200: clocking is rejected until the provider is back, but the rest of the API works (D-039).

Stop the database with `docker compose down`. Add `-v` to delete its data as well.

## Test

```bash
dotnet test
```

Docker must be running. The integration tests start their own SQL Server container with [Testcontainers](https://dotnet.testcontainers.org/), so they don't need the database from step 1. The first run pulls the SQL Server image (about 1.5 GB).

To run one category: `dotnet test --filter-trait "Category=Health"`. The categories so far are `Health`, `TimeSourceFailure` and `Dst`. No test calls the real time provider: they replay recorded answers through a stub HTTP handler (D-040).

## CI

[`.github/workflows/ci.yml`](.github/workflows/ci.yml) runs on every push and pull request. It builds with warnings as errors and runs all tests, including the integration tests against a real SQL Server.

## The time rule

Clock-in and clock-out times come only from the external time API, through `ITimeSource`, for the company's time zone. The provider is [Time.Now](https://time.now) (no key needed), asked once with one retry within a 4-second budget; if it can't give a valid answer, the clock action is rejected, never stamped with the server clock (D-012, D-013, D-037). The code is ready for a second provider, which is deferred to production; the options are compared in [`documentation/TIME_PROVIDERS.md`](documentation/TIME_PROVIDERS.md). Settings are in the `TimeSource` configuration section (provider list, base URL, timeouts), with working defaults.

The rule is about the record's time only. Everything else (logs, health, token expiry, audit timestamps) uses the server clock as usual. Only the provider clients can create a `TimeReading` (the provider's answer). Milestones 3 and 4 will build clock records only from one, with no SQL default on the record time columns, and test it. See [`CLAUDE.md`](CLAUDE.md) and decision D-031 in [`DECISIONS.md`](DECISIONS.md).

## Repository layout

| Path | What |
|------|------|
| `src/TimeClock.Api` | ASP.NET Core host: endpoints, DI, `/health` |
| `src/TimeClock.Application` | Use cases and interfaces |
| `src/TimeClock.Domain` | Entities and invariants |
| `src/TimeClock.Infrastructure` | EF Core `DbContext`, the time.now client and the failover time source |
| `tests/TimeClock.UnitTests` | Unit tests (xUnit v3, Shouldly) |
| `tests/TimeClock.IntegrationTests` | Integration tests against a real SQL Server (Testcontainers) |
| `documentation/` | [Architecture](documentation/ARCHITECTURE.md), [data model](documentation/DATA.md), [time providers](documentation/TIME_PROVIDERS.md), [project plan](documentation/PROJECT.md), [AI development guide](documentation/AI_DEVELOPMENT_GUIDE.md) |
| `DECISIONS.md` | Every decision, with alternatives and limitations |
| `plans/` | One plan per milestone, each with its Claude corrections |
| `CLAUDE.md`, `.claude/` | How Claude Code works on this repo: rules, skills, agents |

## Credits

Current time by [Time.Now](https://time.now), whose free API this project uses. Its terms ask for this link.
