# Architecture

Status: **proposed** — initial design, to be refined as we build.

## Overview

```
┌──────────────┐  HTTPS/JSON  ┌────────────────────────────┐   EF Core   ┌──────────────┐
│  React SPA   │ ───────────▶ │  ASP.NET Core Web API      │ ──────────▶ │  SQL Server  │
│  (simple UI) │              │                            │             └──────────────┘
└──────────────┘              │  Auth (JWT) → TenantContext│
                              │  Clock service             │   HTTPS     ┌──────────────────────┐
                              │  ITimeSource ──────────────┼───────────▶ │ External Time API    │
                              └────────────────────────────┘             │ time.now             │
                                                                         │ (company time zone)  │
                                                                         └──────────────────────┘
```

The browser never sends a timestamp. The client sends a request to clock in or clock out, and the server gets the time from the external API, for the company's time zone.

## Solution layout

```
src/
  TimeClock.Api/            ASP.NET Core host: endpoints, auth, middleware, DI
  TimeClock.Application/    Use cases (ClockIn, ClockOut, queries), interfaces
  TimeClock.Domain/         Entities, invariants (Shift, Employee, Company)
  TimeClock.Infrastructure/ EF Core DbContext, migrations, external time client
web/                        React app (Vite)
tests/
  TimeClock.UnitTests/
  TimeClock.IntegrationTests/  (real SQL Server via Docker/Testcontainers)
```

This is a light clean architecture. It is kept small enough to explain and modify live in the interview.

Built in milestone 1, except `web/` (milestone 6). References point inward only: Api → Application and Infrastructure; Infrastructure → Application; Application → Domain. `TimeZones` (IANA validation) lives in Domain, so a company validates its own zone. Shared build settings are in `Directory.Build.props`. Warnings as errors are enforced in `Directory.Build.targets`, which a project file can't override (D-035). Package versions are in `Directory.Packages.props`. Tests use xUnit v3 with Shouldly (D-034) on the Microsoft.Testing.Platform runner (`global.json`).

## Key components

### External time source
- Interface `ITimeSource`, which takes a time zone (e.g. `Europe/Zurich`) and returns an absolute instant in UTC. The provider is queried for the company's zone, as the brief requires, and its answer is converted to UTC. Nothing in the code is tied to Zurich. The zone comes from the company (`Company.TimeZone`), so a customer in London is a data change, not a code change.
- **One external provider, time.now, failover-ready (D-012):** the providers are an ordered list in configuration, and `ITimeSource` tries them in order, so a second provider is one client plus a config entry. A second provider is deferred to production; the research is in `TIME_PROVIDERS.md`.
- Implementation: a typed `HttpClient` per provider, with one retry on a transient failure, 2 s per attempt, a 4 s budget and a circuit breaker (D-037).
- **No fallback to the server clock.** If the provider fails, the clock action is **rejected** with a clear error (`503`). The UI tells the user to try again.
- Sanity check (D-038): the response must parse, its zone must match the requested zone, and it must carry an explicit offset that matches the zone's rules at that instant. Otherwise the response is rejected and treated as a failure.
- Each shift stores which provider produced each timestamp; the provider's raw answer, without the caller's IP, goes in the shift's audit entry (D-048).
- **Built in milestone 2:** `ITimeSource`, `TimeReading` (a UTC instant, the provider, the raw answer) and `TimeSourceUnavailableException` in Application. In Infrastructure: `TimeNowClient`, `FailoverTimeSource` (walks the `TimeSource:Providers` list) and `TimeProviderStatus`, which records each provider's last result. An unknown or non-IANA zone is a caller error, rejected before any call. Tests never call the provider (D-040).

### Multi-tenancy
- Shared database, shared schema, and a `CompanyId` column on every tenant-owned table.
- Tenant is resolved **from the authenticated user's token**, never from the request body or query. The current company lives in a per-request `ITenantContext` (D-042): milestone 3's tests set it, and milestone 5 fills it from the token.
- EF Core **global query filters** on every table (`Companies` included) enforce isolation, and the app refuses to start if a tenant-owned entity has no filter. With no tenant set, queries return nothing. `TenantIsolation` tests prove company A can't read, update or delete company B's rows.
- **Known limitation (D-043):** the filters don't cover inserts, so a row written with another company's `CompanyId` is blocked only by the code that sets it from `ITenantContext`. The foreign keys are on single ids, so the schema also accepts a shift pointing at another company's employee. A write check, SQL Server row-level security and composite foreign keys are deferred to a version after the MVP.

### Data and migrations
- The model is in `DATA.md`. Built in milestone 3: the entities in Domain, one EF configuration per table in Infrastructure, and the `InitialSchema` migration.
- The app applies its migrations at startup in every environment (D-044), so the database is created on first run and the test fixtures get the schema by starting the app. An unreachable database stops the app at startup. Instances starting together don't race (EF Core locks the database while migrating), but the app's login needs DDL rights; production should run an idempotent script under a separate login instead (production chapter).

### Clock in / out flow
1. Authenticated employee calls `POST /api/shifts/clock-in`. A repeat gets `409` with the current state; there's no idempotency key (D-016).
2. Server fetches time from the external API.
3. Inside a transaction: check there is no open shift, then insert the shift.
4. A **filtered unique index** (`EmployeeId WHERE ClockOutUtc IS NULL`) guarantees at most one open shift even under races.
5. Clock out closes the open shift. If the provider's instant is not after the clock-in, it rejects the request with `503` and writes nothing (D-051).

### Current shift and the single button
- `GET /api/shifts/current` returns `200` with the clock state: `isClockedIn` and the open shift, or `isClockedIn: false` and no shift (D-054). `GET /api/shifts` returns the caller's own shifts, newest first, paged (D-053).
- The UI shows **one button**. It reads "Clock in" or "Clock out" depending on that state.
- The backend keeps **two explicit endpoints** (`clock-in`, `clock-out`) rather than a single toggle endpoint. The button calls the endpoint that matches what it displayed. If the state changed in the meantime, for example after a double click or on a second device, the server returns `409` and the UI refreshes. A toggle endpoint would turn a double click into a clock-in followed by an immediate clock-out.

### Forgotten clock-outs
- A shift left open longer than 12 hours (the `Shifts:OverdueAfter` setting) is **flagged for the company admin** (`CompanyAdmin`): the shift responses carry `isOverdue: true` (D-014).
- **Out of scope for now:** an API for the company admin to fix the shift, and admin corrections in general. We revisit it when closing the MVP (milestone 8) and build it if time allows; until then it's a known limitation (D-015).

### Auth & roles
- ASP.NET Core Identity + JWT bearer.
- Roles: `CompanyAdmin` (manages employees, views all shifts in their company) and `Employee` (clocks in/out, views own shifts).

### Cross-cutting
- `ProblemDetails` for errors, structured logging (Serilog), health checks (`/health`: the database, `Unhealthy` when it's down; the time provider since milestone 2, `Degraded` after a failed call, read from the last result without calling it, D-039).
- Configuration via `appsettings` + environment variables; no secrets in the repo.

## Time handling rules

- Each company has a time zone (`Company.TimeZone`, an IANA name such as `Europe/Zurich`). The first customer uses `Europe/Zurich`, as the brief requires.
- **Why the company has a zone:** The UTC instant is enough for durations. Payroll and display also need local time: which calendar day a shift belongs to, and night or Sunday rules, which follow the local clock.
- **Everything is UTC.** The database stores every instant as UTC (`datetime2`, in columns named `...Utc`), and the API sends and receives UTC (ISO 8601 with `Z`). No offset is stored or sent, because local time can always be derived from the instant and the company's zone.
- Compute durations from absolute instants. Never subtract local wall-clock times, because DST would break it.
- **Display:** The API also returns the company's `timeZone`. The UI converts each time to that zone, and formats it with the browser's locale (date format and language). The browser's own time zone is never used, so the employee and the company admin always see the same times.
- Record which provider produced the timestamp, for audit and payroll disputes.
