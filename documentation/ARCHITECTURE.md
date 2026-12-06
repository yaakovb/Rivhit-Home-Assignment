# Architecture

Status: **built through milestone 7** (the solution, the time source, the data model, the clock API, login, roles, the admin endpoints, the React UI and the hardening: error handling, logging, rate limits, HTTPS and CORS).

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

Built in milestone 1, except `web/` (milestone 6). References point inward only: Api → Application and Infrastructure; Infrastructure → Application; Application → Domain. `TimeZones` (IANA validation, and where a month starts in a zone, D-069) lives in Domain, so a company validates its own zone. Shared build settings are in `Directory.Build.props`. Warnings as errors are enforced in `Directory.Build.targets`, which a project file can't override (D-035). Package versions are in `Directory.Packages.props`. Tests use xUnit v3 with Shouldly (D-034) on the Microsoft.Testing.Platform runner (`global.json`).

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
- Tenant is resolved **from the authenticated user's token**, never from the request body or query. The current company lives in a per-request `ITenantContext` (D-042), which a middleware fills from the token's `company_id` claim.
- EF Core **global query filters** on every table (`Companies` included) enforce isolation, and the app refuses to start if a tenant-owned entity has no filter. With no tenant set, queries return nothing. `TenantIsolation` tests prove company A can't read, update or delete company B's rows.
- **Known limitation (D-043):** the filters don't cover inserts, so a row written with another company's `CompanyId` is blocked only by the code that sets it from `ITenantContext`. The foreign keys are on single ids, so the schema also accepts a shift pointing at another company's employee. A write check, SQL Server row-level security and composite foreign keys are deferred to a version after the MVP.

### Data and migrations
- The model is in `DATA.md`. Built in milestone 3: the entities in Domain, one EF configuration per table in Infrastructure, and the `InitialSchema` migration.
- The app applies its migrations at startup in every environment (D-044), so the database is created on first run and the test fixtures get the schema by starting the app. An unreachable database stops the app at startup. Instances starting together don't race (EF Core locks the database while migrating), but the app's login needs DDL rights; production should run an idempotent script under a separate login instead (production chapter).

### Clock in / out flow
Built in milestone 4: `ClockService` in Application, which uses the database through `ITimeClockDbContext` (D-055), behind four endpoints in `Api/Shifts/ShiftEndpoints.cs`, each documented in [API.md](API.md). The employee always comes from the caller's claims, never from the request, and no endpoint accepts a time.

**Clock in** (`POST /api/shifts/clock-in`, `201` with the state):
1. Find the caller in the current company (tenant filter). Unknown → `401`; deactivated → `403` (D-052).
2. If a shift is already open → `409` with the current state, without asking the provider (D-016). There's no idempotency key.
3. Ask `ITimeSource` for the time in the company's zone, **before** any transaction, so a slow provider holds no locks. Outage → `503`, nothing written (D-013). A time not after the employee's last clock-out (provider skew) → `503`, nothing written, so shifts never overlap (D-051). An answer more than `TimeSource:DriftWarning` (2 minutes) from the server clock logs a warning, since a time far ahead blocks the next clock action; the provider's time is still the one recorded.
4. In one transaction: insert the shift (the provider's instant and name), then its `ClockIn` audit entry with the provider's raw answer (D-048) and `AtUtc` from the server clock (D-045). Both or neither.
5. A concurrent clock-in that got past step 2 loses at the **filtered unique index** (`EmployeeId WHERE ClockOutUtc IS NULL`). The service re-reads the open shift and returns `409`, so parallel requests give exactly one `201`.

**Clock out** (`POST /api/shifts/clock-out`, `200` with the closed shift and its duration):
1. The same caller checks; no open shift → `409`.
2. Ask the provider. Outage → `503`. An instant not after the clock-in → `503`, nothing written (D-051); the check constraint is the last guard.
3. One save: the shift update and its `ClockOut` audit entry (with the state before and after).
4. A concurrent clock-out loses on the shift's `rowversion` (D-019) and gets `409`, whose `state` is read again: it shows a shift another device opened meanwhile, if any.

**Errors** are `ProblemDetails`: `400` invalid paging, `401` no or unknown caller, `403` deactivated, `409` with the current state in `state`, `429` past a rate limit (D-072), `500` an unexpected error, `503` time unavailable. Empty `401`/`403` responses from the auth middleware get a problem body too (`UseStatusCodePages`).

### Current shift, history and the single button
- `GET /api/shifts/current` returns `200` with the clock state: `isClockedIn`, the open shift or `null`, and the company's `timeZone` (D-054).
- `GET /api/shifts?page=1&pageSize=50` returns the caller's own shifts, newest first, with `totalCount` (D-053). `pageSize` is at most 100.
- Each shift carries its UTC instants, the provider of each, `durationSeconds` (from the UTC instants, so DST can't distort it) and `isOverdue`.
- The UI shows **one button**. It reads "Clock in" or "Clock out" depending on that state.
- The backend keeps **two explicit endpoints** (`clock-in`, `clock-out`) rather than a single toggle endpoint. The button calls the endpoint that matches what it displayed. If the state changed in the meantime, for example after a double click or on a second device, the server returns `409` and the UI refreshes. A toggle endpoint would turn a double click into a clock-in followed by an immediate clock-out.

### Forgotten clock-outs
- A shift left open longer than 12 hours (the `Shifts:OverdueAfter` setting) is **flagged for the company admin** (`CompanyAdmin`): the shift responses carry `isOverdue: true` (D-014). The flag compares the clock-in with the server clock when the shift is read; it's never stored.
- The admin finds them with `GET /api/admin/shifts/overdue` (D-062).
- **Correction (milestone 5, D-015, D-065):** the admin closes a forgotten open shift with `POST /api/admin/shifts/{id}/close`, stating the real `clockOutUtc` and a required reason. It's the one exception to the time rule: a person's statement, so it's bounded (open shifts only, after the clock-in, at least a minute before now (server clock)) and fully traced (`ClockOutSource = "correction"`, a `Corrected` audit entry with the admin, the reason, before and after). A closed shift is never edited, and clock-in times can't be corrected.

### Auth & roles
- **Login (milestone 5, D-057):** `POST /api/auth/login` checks the email and password against `Employee.PasswordHash` (Identity's `PasswordHasher`, PBKDF2, without the Identity store) and issues a JWT (HS256, 8 hours, no refresh, D-059) carrying `company_id`, `employee_id` and `role`. Email is unique across all companies, so login finds the employee by email alone, through one of the two allowed `IgnoreQueryFilters()` calls (D-058; the other is the Development seed's check for an empty database, D-061).
- **Every request** is authenticated by that token only, in every environment (JWT bearer: our issuer, audience and key, HS256 only). Milestone 4's stand-in headers are gone (D-064). A middleware sets `ITenantContext` from the `company_id` claim; the endpoint groups require an authenticated caller (D-033). The signing key comes from user-secrets or `Jwt__SigningKey`, and the app refuses to start without one.
- **Roles (D-062):** `Employee` clocks in and out and sees their own shifts. `CompanyAdmin` is an employee too, and also sees every shift of their company and the overdue ones, closes a forgotten shift (D-065), and creates, deactivates (never the company's last active admin) and reactivates employees (D-071). Two policies on the route groups enforce them: `Employee` (either role) on `/api/shifts` and `/api/me`, `CompanyAdmin` on `/api/admin`. The role is read from the token (D-059), so a role change takes effect at the next login; whether the caller is still active is read from the database on every request (D-052).
- **First users (D-061):** in Development only, a seed creates a demo company with an admin and an employee, with the password from `DevSeed:Password`. Onboarding a real company is a platform-operator task for the production chapter.

### The UI (milestone 6)
- `web/`: Vite, React and TypeScript, with React as the only runtime library: no router, no data-fetching or state library, plain CSS (D-066). In development the Vite dev server proxies `/api` to the API, so the browser sees one origin (D-067).
- **One typed client** over `fetch` (`web/src/api/client.ts`): relative `/api` paths, the token as `Authorization: Bearer`, problem responses turned into errors with the API's message. A `401` to a request that carried a token ends the session, and so does a `403 Employee deactivated` (D-052), with a notice that the account was deactivated; a proxy error without a problem body reads as "the server can't be reached".
- **The token lives in memory only** (D-060): in the session's React state, never in browser storage. A reload means logging in again. After login, `GET /api/me` gives the role and the company's zone.
- **Everyone** gets the clock: one button from `GET /api/shifts/current` (D-016), clock requests with no body, a `409` shows the state the API returns, a `503` asks to try again and records nothing; and their history, paged.
- **A company admin** also gets the forgotten clock-outs, the employees (create, deactivate, reactivate) and, per employee, a window with one month's shifts and total from `GET /api/admin/employees/{id}/shifts` (D-068, D-069). Which shifts belong to the month and the total are computed on the server; the browser only shows them. There is no company-wide shift screen, and the correction has no form: it stays an API, with an example in the README (D-068, D-079). Hiding the admin screens from an `Employee` is display only: the `CompanyAdmin` policy is the check.
- **Times** go through one formatter (`web/src/format.ts`): `Intl.DateTimeFormat` with the company's `timeZone` and its name or offset, in the browser's locale (D-018). Durations are the API's `durationSeconds`, shown to the second in the employee's own history and in hours and minutes in the admin's month.

### Cross-cutting
- `ProblemDetails` for errors; an unexpected exception is a `500` with a `traceId` and no details outside Development.
- Structured logging with Serilog (D-073): compact JSON on the console, levels from the `Serilog` configuration section. An enricher gives every event written during a request `CompanyId`, `EmployeeId` and `CorrelationId` (the `traceId` problem responses return), including the exception handler's line for a `500`, and one summary event per request has the method, the path without its query string, the status and the time taken. No emails, names, passwords, tokens, headers or bodies are logged. A static logger catches failures before the host is built.
- Rate limits with ASP.NET Core's built-in limiter (D-072): login per email (checked in the endpoint, since the email is in the body) with a high per-address ceiling, clock-in and clock-out per employee from the token, fixed windows from the `RateLimiting` configuration section (validated at startup). A refused request is a `429` `ProblemDetails` with `Retry-After`: the per-address and clock limits refuse before the endpoint, the per-email limit inside it, before the password is checked. The counters live in the instance's memory.
- HTTPS and CORS (D-074): outside Development and Testing, `http` is redirected to `https` and HSTS is sent. CORS allows only the exact origins in `Cors:AllowedOrigins`, validated at startup and empty by default, since the UI reaches the API through the Vite proxy or the same origin (D-067). Behind a TLS-terminating proxy, forwarded headers would be needed (production chapter).
- Health checks (`/health`: the database, `Unhealthy` when it's down; the time provider since milestone 2, `Degraded` after a failed call, read from the last result without calling it, D-039).
- Configuration via `appsettings` + environment variables; no secrets in the repo.

## Time handling rules

- Each company has a time zone (`Company.TimeZone`, an IANA name such as `Europe/Zurich`). The first customer uses `Europe/Zurich`, as the brief requires.
- **Why the company has a zone:** The UTC instant is enough for durations. Payroll and display also need local time: which calendar day a shift belongs to, and night or Sunday rules, which follow the local clock.
- **Everything is UTC.** The database stores every instant as UTC (`datetime2`, in columns named `...Utc`), and the API sends and receives UTC (ISO 8601 with `Z`). No offset is stored or sent, because local time can always be derived from the instant and the company's zone.
- Compute durations from absolute instants. Never subtract local wall-clock times, because DST would break it.
- **Display:** The API also returns the company's `timeZone`. The UI converts each time to that zone, and formats it with the browser's locale (date format and language). The browser's own time zone is never used, so the employee and the company admin always see the same times.
- Record which provider produced the timestamp, for audit and payroll disputes.
