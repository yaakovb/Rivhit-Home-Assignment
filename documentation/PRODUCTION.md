# Production chapter

The MVP clocks employees in and out with times from an external provider, keeps each company's data apart, and lets an admin see and correct forgotten clock-outs. This chapter lists what a paying customer would still need (Part 1) and what already exists in the code (Part 2), D-076. Decisions are in [DECISIONS.md](../DECISIONS.md).

## Part 1: what's missing

What the brief asks for is built and tested (Part 2). What follows is what a paying customer would expect on top, grouped and kept short. Each item names its decision, where the details and the reasons are.

### Security

- **Tenant isolation on writes.** Reads are filtered by company; writes rely on the code. Add a `SaveChanges` check or SQL Server row-level security, and composite foreign keys so a shift can't point at another company's employee (D-043).
- **Account security.** Password reset, lockout, two-factor login, single sign-on, refresh tokens with revocation, and signing-key rotation in a key vault (D-057, D-059).
- **Login hardening.** Equal-time answers so timing doesn't reveal which emails have accounts; the admin's create reveals it too (D-058, D-063). Rate limits shared across instances and on the admin endpoints. Known limitation: someone who knows an email can keep that person's logins refused for a minute at a time (D-072).
- **Tamper-proof history.** The audit trail records every change the app makes; append-only storage would stop changes made directly in the database (D-019).

### Data

- **Deployment-run migrations.** Today the app migrates itself, so its login needs schema rights; production runs a reviewed script under a separate login (D-044).
- **Backups, retention and privacy.** Backups and restore drills; 5-year retention of working-time records (ArGV 1), raw provider answers included; exporting and deleting personal data, and a hosting region, under the Swiss FADP (D-048, [DATA.md](DATA.md)).
- **A growing model.** Changing a company's zone, zones per site, keyset paging for long histories, an audit of activation changes (D-046, D-011, D-053, D-071).

### Operations

- **Time provider resilience.** A second, independent provider with an SLA (the failover is built and tested); a time limit on a slow response body; a zone alias in an answer counted as a match, not a failure (D-012, D-041, D-047).
- **Hosting.** Behind a TLS-terminating proxy: forwarded headers, the https port, a health probe over https; hosting the built UI; telling a proxy's `502` apart from "the server can't be reached" in the UI (D-074, D-067).
- **Observability and capacity.** A log store with alerts, separate readiness and liveness checks, and load tests for the morning rush (D-073, D-039, D-001). Known limitation of the test harness: the race tests' static hooks need to be per test database if tests in one class ever run in parallel.

### Product

- **Company management.** Onboarding a new company and restoring its last admin (a platform-operator role), closing the race where two admins deactivate each other, one person in two companies, role changes and editing an employee (D-061, D-062, D-058).
- **Clocking and corrections.** The correction form, with the DST-ambiguous hour (an API today, with a README example); limits on corrections (an admin's own shift, a maximum length); `Idempotency-Key` replay for retries; a per-company overdue threshold and notifications; the UI's text says "more than 12 hours" even if `Shifts:OverdueAfter` is configured otherwise (D-079, D-065, D-016, D-014).
- **Payroll.** Splitting a night shift at a month's end, overtime and pay rounding rules, and an export to a payroll system (D-069, D-075).

## Part 2: what already exists

| What | Where to look |
|------|---------------|
| **Record times only from the external provider.** Clock-in and clock-out take their time from `ITimeSource`, never the server clock; the action is refused with `503` when no time is available | [ITimeSource.cs](../src/TimeClock.Application/Time/ITimeSource.cs), [ClockService.cs](../src/TimeClock.Application/Shifts/ClockService.cs), D-013, D-031 |
| **Failover-ready time source.** An ordered list of providers (`TimeSource:Providers`) tried in turn, with one retry inside a time budget and a circuit breaker. Adding the second provider is a new client and a configuration entry | [FailoverTimeSource.cs](../src/TimeClock.Infrastructure/Time/FailoverTimeSource.cs), [TimeSourceServiceCollectionExtensions.cs](../src/TimeClock.Infrastructure/Time/TimeSourceServiceCollectionExtensions.cs), D-012, D-037 |
| **Each provider answer is checked:** strict parsing, the zone we asked for, and an offset that matches the zone's rules at that instant. A clock-in time not after the employee's last clock-out is refused | [ProviderAnswerChecks.cs](../src/TimeClock.Infrastructure/Time/ProviderAnswerChecks.cs), [ClockService.cs](../src/TimeClock.Application/Shifts/ClockService.cs), D-038, D-051 |
| **A drift warning** in the log when a provider time is far from the server clock | `LogDrift` in [FailoverTimeSource.cs](../src/TimeClock.Infrastructure/Time/FailoverTimeSource.cs), `TimeSource:DriftWarning` |
| **Health:** `/health` reports `Degraded` when the time provider is down | [TimeSourceHealthCheck.cs](../src/TimeClock.Api/Health/TimeSourceHealthCheck.cs), D-039 |
| **Tenant isolation on reads.** The company comes from the token, and EF Core query filters scope every read of every table; tested in the `TenantIsolation` category | [TimeClockDbContext.cs](../src/TimeClock.Infrastructure/Persistence/TimeClockDbContext.cs), [TenantMiddleware.cs](../src/TimeClock.Api/Auth/TenantMiddleware.cs), D-042, D-043 |
| **One open shift per employee, enforced by the database:** a filtered unique index, a `rowversion` on shifts and a check that clock-out is after clock-in; tested in the `DoubleClock` and `Concurrency` categories | [ShiftConfiguration.cs](../src/TimeClock.Infrastructure/Persistence/Configurations/ShiftConfiguration.cs), D-016 |
| **An audit trail** for every clock-in, clock-out and correction, with the provider's raw answer | [ShiftAuditEntry.cs](../src/TimeClock.Domain/Shifts/ShiftAuditEntry.cs), D-019, D-045, D-048 |
| **UTC everywhere**, converted to the company's zone only when presenting; DST-crossing shifts tested in the `Dst` category | [UtcDateTimeConverter.cs](../src/TimeClock.Infrastructure/Persistence/UtcDateTimeConverter.cs), [TimeZones.cs](../src/TimeClock.Domain/TimeZones.cs), D-017, D-018 |
| **The forgotten clock-out:** an overdue list and an audited correction with a required reason | [AdminEndpoints.cs](../src/TimeClock.Api/Admin/AdminEndpoints.cs), [AdminService.cs](../src/TimeClock.Application/Admin/AdminService.cs), D-014, D-065 |
| **Login:** PBKDF2 password hashes, a signed JWT whose key must be at least 32 bytes, one answer for every failed login | [AccountService.cs](../src/TimeClock.Application/Auth/AccountService.cs), [TokenService.cs](../src/TimeClock.Infrastructure/Auth/TokenService.cs), [JwtOptions.cs](../src/TimeClock.Infrastructure/Auth/JwtOptions.cs), D-057, D-059, D-063 |
| **Roles and the last-admin check:** company admin and employee, with a check that a company keeps one active admin | [Policies.cs](../src/TimeClock.Api/Auth/Policies.cs), [AdminService.cs](../src/TimeClock.Application/Admin/AdminService.cs), D-062 |
| **Rate limits:** login per email and per address, clocking per employee; `429` with `Retry-After` | [RateLimits.cs](../src/TimeClock.Api/RateLimiting/RateLimits.cs), D-072 |
| **HTTPS and CORS:** HSTS and https redirection outside Development and Testing; CORS from a validated allow-list | [WebSecurity.cs](../src/TimeClock.Api/Security/WebSecurity.cs), D-074 |
| **Structured logs** with the company, the employee and a correlation id on every line | [RequestLogging.cs](../src/TimeClock.Api/Logging/RequestLogging.cs), D-073 |
| **Errors as `ProblemDetails`,** including a `500` that shows no internals outside Development | [Problems.cs](../src/TimeClock.Api/Problems.cs), `UseExceptionHandler` in [Program.cs](../src/TimeClock.Api/Program.cs) |
| **Versioned migrations** for the schema | [Persistence/Migrations/](../src/TimeClock.Infrastructure/Persistence/Migrations/), D-044 |
| **Secrets outside the repo:** user-secrets locally, environment variables elsewhere | [README.md](../README.md), `security-standards` in [.claude/rules/](../.claude/rules/) |
| **Tests and CI:** unit tests, integration tests against a real SQL Server in Testcontainers, the five required categories, UI tests, and a CI workflow with actions pinned by commit | [TESTING.md](TESTING.md), [ci.yml](../.github/workflows/ci.yml), D-020, D-032, D-070 |
