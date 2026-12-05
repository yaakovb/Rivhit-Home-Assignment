---
paths:
  - "**/*.cs"
---

# Backend standards

Conventions for all ASP.NET Core and SQL Server code. If a task would break one of these, stop and ask the user instead of working around it.

## Time (the brief's hard constraint)

- Clock-in and clock-out times come **only** from the external time providers, through `ITimeSource`, for the company's time zone (`Company.TimeZone`).
- **Never** use the server clock (`DateTime.Now`/`UtcNow`, `DateTimeOffset.Now`/`UtcNow`, `TimeProvider`, a SQL clock function or default), or a time sent by the client, for a clock-in or clock-out time. Code review checks this (D-031). There is no fallback to the server clock. If every configured provider fails, reject the action with `503`.
- **The one exception (D-065):** the admin's correction of a forgotten clock-out records the time the admin states, with a required reason, `ClockOutSource = "correction"` and a `Corrected` audit entry. Only an open shift, after its clock-in and at least a minute before now (server clock). No other code may take a record time from a person or the server clock.
- Everything that isn't a record time (logs, health, token expiry, rate limiting, `Company.CreatedAtUtc`, `ShiftAuditEntry.AtUtc`, D-045) uses the server clock through an injected `TimeProvider`, so tests can fake it.
- Store and send every instant in **UTC** (`datetime2` columns named `...Utc`). Convert to the company's time zone only when presenting. Never hard-code a zone.
- Compute durations from UTC instants, never from local wall-clock times, so DST changes can't distort them.

## Structure

- Thin endpoints. Logic lives in services, and data access goes through EF Core.
- Keep the layering light (see `documentation/ARCHITECTURE.md`). Don't add a layer, interface or abstraction the code doesn't need.

## Async

- Async all the way down. No `.Result` or `.Wait()`.
- Accept a `CancellationToken` and pass it through every call.

## Errors

- Return `ProblemDetails` with the correct status code: `400` invalid input, `401`/`403` auth, `404` not found, `409` state conflict (e.g. already clocked in), `503` time source unavailable.
- Never return `200` with an error inside it.

## Data

- Every schema change goes through an EF Core migration. Never edit the database by hand. The app applies migrations at startup (D-044).
- Never use `IgnoreQueryFilters()` or raw SQL on tenant-owned tables in `src/`: the global query filters are the tenant isolation (D-043), and code review checks this. **There are exactly two exceptions:** the lookup of an employee by email across all companies (D-058, in `AccountService`: login, before any tenant is known, and the admin's check that a new email is free, which learns only yes or no), and the Development seed's check whether any company exists (D-061, `DevelopmentSeed.RunAsync`, Development only, reads no row). No other use is allowed; a search must find exactly these two.
- Primary keys are `int` identity (D-049). Every `DateTime` is read back as UTC by a converter (D-017).
- Enforce invariants in the database, not only in code. For example, the filtered unique index allows only one open shift per employee (see `documentation/DATA.md`).

## Logging

- Structured logs (Serilog, D-073), including the tenant id and a correlation id: inject `ILogger<T>` and log with message templates (`[LoggerMessage]`), never string interpolation. The request's `CompanyId`, `EmployeeId` and `CorrelationId` are added to every event by an enricher (`CallerEnricher`); don't add them by hand.
- No personal data or tokens in logs (see `security-standards`).
