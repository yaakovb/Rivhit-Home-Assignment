# Production chapter

The MVP clocks employees in and out with times from an external provider, keeps each company's data apart, and lets an admin see and correct forgotten clock-outs. This chapter says what is still missing before paying customers can rely on it, and what of it already exists in the code (D-076). Items are grouped, not ordered: it says what and why, not when.

Each item names the decision or plan where it was found. The decisions are in [DECISIONS.md](../DECISIONS.md), the plans in [plans/](../plans/).

## Part 1: what's missing

### Security

| Missing | Why it matters for paying customers | Source |
|---------|-------------------------------------|--------|
| A write layer for tenant isolation: a `SaveChanges` check that stamps and verifies `CompanyId`, or SQL Server row-level security, with cross-tenant insert tests | Reads are filtered by company, but a bug in a write path could store a row under another company. One leak between customers is a breach of every customer's trust | D-043, plan 03 |
| Composite foreign keys: a shift's `(CompanyId, EmployeeId)` must match its employee, and an audit entry's must match its shift | Today the schema accepts a shift for company A that points at company B's employee. The database should refuse it even if the code doesn't. Needs a migration | D-043, plan 03 |
| Password reset, account lockout, two-factor login | Without reset, a forgotten password needs a database change. Lockout and a second factor are what customers' security reviews ask for | D-057, plan 05 |
| Refresh tokens and revocation | A token stays valid for about 8 hours. A fired employee or a stolen token can't be cut off sooner, and a demoted admin would keep admin rights until expiry once roles can change | D-059, plan 05 |
| Key rotation and a key vault | The JWT signing key is one secret in configuration. Rotating it today logs everyone out, and a leaked key lets anyone mint tokens | D-059, plan 05 |
| An external identity provider (single sign-on) | Larger customers want their employees to sign in with their company accounts | Plan 05 |
| Equal-time login answers (a dummy hash for unknown emails) | Response timing can show whether an email has an account. The rate limits slow this down but don't stop it | D-063, plans 05 and 07 |
| The admin's create reveals whether an email has an account in any company | Emails are unique across all companies, so an admin who creates an employee learns that the email is used elsewhere | D-058, plan 05 |
| **Known limitation:** someone who knows an email can keep that person's logins refused | The per-email limit counts attempts from any address, so 5 wrong passwords a minute hold one person out. The reviewer's suggested fix: a strict limit per email and address, and a looser one per email. Left as it is by the user's choice | D-072, plan 07 (close re-run, finding 1) |
| Rate limits shared across instances | The counters live in one instance's memory. With several instances, each allows the full limit. A shared store or the gateway's limiter fixes it | D-072 |
| A limit on the admin endpoints | Only login and clocking are limited | D-072 |
| Append-only storage for shifts and audit entries | The audit trail records every change the app makes, but someone with direct database access can rewrite history. Payroll disputes need records nobody can quietly change | D-019 |

### Data

| Missing | Why it matters for paying customers | Source |
|---------|-------------------------------------|--------|
| Migrations run by the deployment, not the app | Today the app migrates at startup, so its database login needs schema rights: a compromised app could drop tables. Production should run an idempotent script under a separate login, as a reviewed deployment step | D-044, plan 03 |
| Backups, restore drills and retention | Swiss law keeps working-time records for 5 years (ArGV 1). Nothing in the MVP sets up backups or prunes old data. Pruning must keep the audit's raw provider answers with their shifts | D-048 |
| Exporting and deleting an employee's personal data; a hosting region | Personal data falls under the Swiss revised FADP (nDSG). Customers must answer data-subject requests, and many will ask where their data is hosted. No decision covers either yet | [DATA.md](DATA.md) |
| Changing a company's time zone | The zone is fixed when the company is created. A change needs a rule for how past shifts are shown | D-046 |
| A time zone per site or per employee | A company with sites in several zones can't use one company zone | D-011, D-018 |
| Date filters and keyset paging on shift histories | Offset paging slows down as histories grow over years | D-053 |
| An audit of activation changes | Who deactivated or reactivated an employee, and when, isn't recorded | D-071 |

### Operations

| Missing | Why it matters for paying customers | Source |
|---------|-------------------------------------|--------|
| A second, independent time provider with an SLA | No clock action happens without an external time (D-013). With one provider, its outage stops every customer's clocking. time.now states no SLA, rate limit or legal entity. The code is failover-ready; candidates are in [TIME_PROVIDERS.md](TIME_PROVIDERS.md) | D-012, plan 02 |
| A time limit on the provider's response body | The time limits cover the response headers, not a body that arrives slowly. The fix is `HttpClient.Timeout` just above the total limit, plus a stalled-body test | D-041, plan 02 |
| A time-zone alias in the provider's answer | If the provider names the zone by an alias of the one we asked for, it counts as a provider failure: clocking gets `503`, and `/health` can turn `Degraded`. Fix by comparing zone rules, or by storing canonical ids at company creation | D-047, plan 03 |
| Hosting behind a TLS-terminating proxy | Forwarded headers must be configured, or the https redirect loops and every client shares the proxy's address for the login ceiling. The https port must be set, and `/health` probes over plain http get a `307` in Production | D-074, plan 07 |
| Proxy errors shown as "can't reach the server" | The UI reads any 5xx without a problem body that way. A proxy's own `502` or `504` would be misreported | D-067 note, plan 06 |
| Hosting the built UI | The dev server proxies `/api` to the API. Production needs a CDN, or the API serving the built files | D-067 |
| A log store, retention and alerting | Logs go to the console only. Operators need to search them by company and correlation id, and be alerted on provider outages and on 5xx | D-073 |
| Separate readiness and liveness checks | `/health` is one endpoint. An orchestrator needs to tell "restart me" apart from "don't send me traffic" | D-039 |
| Performance and load tests | No capacity numbers exist, for example for the morning rush when a whole site clocks in at once | D-001 |
| **Known limitation (test harness):** the race tests' static hooks | `BeforeShiftUpdate.Once` is static. It is safe because xUnit runs a class's tests one at a time; it must become per test database if parallelism inside a class is ever turned on | Plans 05 and 07 |

### Product

| Missing | Why it matters for paying customers | Source |
|---------|-------------------------------------|--------|
| Onboarding a new customer company | Only the Development seed creates a company. A platform operator needs a way to create a company, its zone and its first admin | D-009, D-061, plan 05 |
| Restoring a company's last admin, and closing the last-admin race | Two admins deactivating each other at the same moment can both pass the check, leaving none. A serializable transaction closes the race; a platform-operator path restores an admin | D-062, plan 05 |
| One person in two companies | An email is unique across all companies. A person-to-company membership table would lift it | D-058, plan 05 |
| The correction form | Correcting a forgotten clock-out is an API only (an example is in the README). The form must turn a local time in the company's zone into UTC, ask which hour on the autumn fall-back and refuse the spring-forward gap | D-068, D-079, plans 04 to 06 |
| Limits on corrections | An admin can correct their own open shift, and a stated clock-out has no upper bound after the clock-in. Both are audited, but a second approver or a maximum shift length would catch abuse and typos | D-065 notes, plan 05 |
| `Idempotency-Key` replay | A client that retries after a lost response gets `409` and has to read `current` to learn whether its action happened. Fine for a button, weak for a mobile app on a bad network | D-016, plan 04 |
| A forgotten-clock-out threshold per company | One global 12-hour threshold doesn't suit a company with 14-hour shifts | D-014, plan 04 |
| Notifications | The admin has to look at the overdue list; nobody is emailed or pushed | D-014 |
| Role changes and editing an employee's name or email | An admin can create, deactivate and reactivate employees, nothing more | D-062 |
| Payroll rules and an export | Night shifts across a month's end count in the month they start. There are no overtime rules, no rounding for pay and no export to a payroll system | D-069, D-075 |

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

**Half built:** the time source is failover-ready with one provider, so the failover code exists and is tested with fakes, but production has no second provider yet. Tenant isolation covers reads; the write layer and the composite foreign keys are missing.
