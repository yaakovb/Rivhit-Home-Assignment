# Architecture

Status: **proposed** — initial design, to be refined as we build.

## Overview

```
┌──────────────┐  HTTPS/JSON  ┌────────────────────────────┐   EF Core   ┌──────────────┐
│  React SPA   │ ───────────▶ │  ASP.NET Core Web API      │ ──────────▶ │  SQL Server  │
│  (simple UI) │              │                            │             └──────────────┘
└──────────────┘              │  Auth (JWT) → TenantContext│
                              │  Clock service             │   HTTPS     ┌──────────────────────┐
                              │  ITimeProvider ────────────┼───────────▶ │ External Time API    │
                              └────────────────────────────┘             │ (Europe/Zurich)      │
                                                                         └──────────────────────┘
```

The browser never sends a timestamp. The client sends a request to clock in or clock out, and the server gets the time from the external API.

## Solution layout (proposed)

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

## Key components

### External time provider
- Interface `IZurichClock` (or similar) that returns an absolute instant **plus** the Zurich offset.
- Implementation via typed `HttpClient` + resilience pipeline (timeout, limited retry, circuit breaker).
- **No fallback to the server clock.** If the API fails, the clock event fails with a clear error (`503`), or we fail over to a second external provider.
- Sanity check: the response must parse and the zone must be `Europe/Zurich`. If anything is off, the response is rejected.

### Multi-tenancy
- Shared database, shared schema, and a `CompanyId` column on every tenant-owned table.
- Tenant is resolved **from the authenticated user's token**, never from the request body or query.
- EF Core **global query filters** enforce isolation. Integration tests prove cross-tenant access fails.

### Clock in / out flow
1. Authenticated employee calls `POST /api/shifts/clock-in` (with an `Idempotency-Key` header).
2. Server fetches time from the external API.
3. Inside a transaction: check there is no open shift, then insert the shift.
4. A **filtered unique index** (`EmployeeId WHERE ClockOutUtc IS NULL`) guarantees at most one open shift even under races.
5. Clock out closes the open shift. It rejects the request if the instant is not after the clock-in.

### Auth & roles
- ASP.NET Core Identity + JWT bearer.
- Roles: `CompanyAdmin` (manages employees, views all shifts in their company) and `Employee` (clocks in/out, views own shifts).

### Cross-cutting
- `ProblemDetails` for errors, structured logging (Serilog), health checks (`/health` incl. DB and time API).
- Configuration via `appsettings` + environment variables; no secrets in the repo.

## Time handling rules

- Store instants as `datetimeoffset` with the Zurich offset received from the API. Also keep the UTC value for querying.
- Compute durations from absolute instants. Never subtract local wall-clock times, because DST would break it.
- Present times in Zurich local time in the UI.
- Record which provider produced the timestamp, for audit and payroll disputes.
