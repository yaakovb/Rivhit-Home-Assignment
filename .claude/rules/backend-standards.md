---
paths:
  - "**/*.cs"
---

# Backend standards

Conventions for all ASP.NET Core and SQL Server code. If a task would break one of these, stop and ask the user instead of working around it.

## Time (the brief's hard constraint)

- Clock-in and clock-out times come **only** from the external time providers, through `ITimeSource`, for the company's time zone (`Company.TimeZone`).
- **Never** use `DateTime.Now`, `DateTime.UtcNow`, `DateTime.Today`, `DateTimeOffset.Now`, `DateTimeOffset.UtcNow`, `TimeProvider.System`, `TimeProvider.GetUtcNow()`, `TimeProvider.GetLocalNow()`, a SQL clock function (`SYSUTCDATETIME()`, `GETUTCDATE()`, `GETDATE()`, `SYSDATETIME()`, `SYSDATETIMEOFFSET()`, `CURRENT_TIMESTAMP`), or a time sent by the client for a clock record. The analyzer and the CI check enforce this in every project except the tests (D-031, from milestone 1 steps 3 and 7); never silence them (`#pragma`, `NoWarn`, `.editorconfig` severity, `[SuppressMessage]`) without an explicit, commented exception the user approved. There is no fallback to the server clock. If every configured provider fails, reject the action with `503`.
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

- Every schema change goes through an EF Core migration. Never edit the database by hand.
- Enforce invariants in the database, not only in code. For example, the filtered unique index allows only one open shift per employee (see `documentation/DATA.md`).

## Logging

- Structured logs (Serilog), including the tenant id and a correlation id.
- No personal data or tokens in logs (see `security-standards`).
