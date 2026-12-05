# Testing

How the code is tested, and the test categories the brief's risks require. This is the single list of required categories (D-020): the `test` skill, the `code-review` agent and `complete-mvp` point here.

## Strategy

- **Unit tests** (`tests/TimeClock.UnitTests`): pure logic with no database. The domain invariants (`Company`, `Employee`, `Shift`), the time provider's parsing and checks, the failover and resilience pipeline with a stub HTTP handler, the shift views (overdue flag, durations, audit JSON) and the tenant-filter guard.
- **Integration tests** (`tests/TimeClock.IntegrationTests`): the real API hosted in memory (`WebApplicationFactory`, environment `Testing`) against a **real SQL Server** started by Testcontainers (D-032), with the image pinned to the same cumulative update as `docker-compose.yml`. One container per run; each test class creates its own database, which the app migrates at startup (D-044). The filtered unique index, the check constraint, `rowversion`, transactions and the tenant query filters only exist in a real SQL Server, so an in-memory provider would prove little (D-055).
- **The time provider is never called** (D-040). Unit tests replay recorded time.now answers through a stub HTTP handler. Integration tests replace `ITimeSource` with `FakeTimeSource`, whose time the test sets and moves, or which fails like an outage.
- **No test hosts `Development`**, which loads the developer's user-secrets. The Development seed is run directly, and its environment gate is proven from `Testing` and `Production`.
- **Callers** send real tokens, issued by the app's own token service with a signing key generated for each test run (D-064); `LoginTests` goes through `POST /api/auth/login` end to end, and `TokenTests` proves that expired, wrongly signed and tampered tokens and milestone 4's old headers are refused.
- **Tests that must be able to fail were checked to fail.** For the atomic save, the races and the Production check (plan 04), for signature validation and the admin role gate (plan 05), and for the month bucketing, the company-zone formatter, the bodiless clock requests, the in-memory token and the admin screens' role gate (plan 06), the code under test was broken on purpose once, and the test failed.
- **Frontend tests** (`web/`, Vitest and React Testing Library in jsdom, D-070): the API client, the login and session, the clock button, the history, the admin screens, with `fetch` stubbed. They check the rules the UI owns: clock requests carry no body or time, times show in the company's zone (the tests run with the process zone set to `Pacific/Kiritimati`, UTC+14, and a test asserts it), `409` shows the real state, `503` asks to try again, a `401` returns to the login, the token never reaches browser storage, and an `Employee` sees no admin screen. The API's own behaviour is proven by the integration tests, so there are no browser end-to-end tests.
- **Performance tests are out of scope** (D-001).

## Running

```bash
dotnet test                                          # everything; Docker must be running
dotnet test --filter-trait "Category=Concurrency"    # one category
dotnet test --project tests/TimeClock.UnitTests      # one project
```

The runner is Microsoft.Testing.Platform, so VSTest's `--filter` doesn't work. CI runs the full suite on every push.

The frontend, from `web/`:

```bash
npm test             # Vitest, once
npm run typecheck    # TypeScript, strict
npm run lint         # Oxlint, warnings fail
```

CI runs them, and the build, in its own `web` job.

## Required categories

The brief's risks. Each must have at least one test, marked with `[Trait("Category", "<name>")]`, and `/test` reports any that is missing.

| Category | What it proves |
|----------|----------------|
| `TenantIsolation` | Company A can't read, update or delete company B's data, in the database and through the endpoints; a tenant-owned entity without a filter stops the app (blocking a cross-tenant insert comes after the MVP, D-043) |
| `TimeSourceFailure` | A provider that fails, hangs or answers wrongly rejects the action (`503`) and writes nothing; failover between configured providers (proven with stubs); a clock-out time not after the clock-in, or a clock-in time not after the last clock-out, is rejected (D-051) |
| `Dst` | The provider's answers around a DST change convert correctly, a shift across a Zurich DST change has its true length, and a month with a DST change totals the real hours (D-069) |
| `DoubleClock` | Clocking in twice or out twice returns `409` and changes nothing |
| `Concurrency` | Parallel clock-ins open exactly one shift; parallel clock-outs close it once |

## Other categories

| Category | What it covers |
|----------|----------------|
| `Health` | `/health`: healthy, unhealthy when the database is lost after startup, no start without a database |
| `Schema` | The database's own invariants: one open shift per employee, clock-out after clock-in, email unique across all companies (D-058), `rowversion`, UTC reads |
| `Clock` | The clock service's rules against SQL Server: audit entries, deactivated employees (D-052), paging (D-053), atomic shift and audit save |
| `Endpoints` | The HTTP contract: a caller is required, each refusal is a `ProblemDetails` with its status, the end-to-end flow, the admin endpoints, and an employee's month bucketed in the company's zone (D-069) |
| `Auth` | Login and tokens (D-057 to D-059, D-063, D-064): the token's claims and expiry, the same `401` for every failed login, expired, wrongly signed and tampered tokens refused, no start without a key, an `Employee` refused on every admin endpoint |
| `Seed` | The Development seed (D-061): nothing outside Development even with a password, the demo admin and employee log in, a second run adds nothing, no seed without a valid password |
| `RateLimit` | Rate limits (D-072): the next login for one email gets `429` with `Retry-After` and a `ProblemDetails` from any address and in any letter case, while a colleague on the same address gets in; one address has a ceiling across emails while another address gets in; the next clock action of one employee gets `429`, calls no provider and writes nothing, while reads go on and another company's employee clocks in; a limit that isn't positive stops the app at startup. The other tests run with limits too high to reach; these set their own. A test-only startup filter gives each request a client address, which the in-memory test server doesn't have |
| `WebSecurity` | HTTPS and CORS (D-074): in Production, `http` is redirected to `https` and an `https` response carries HSTS; Testing is neither; a preflight from an allowed origin gets the CORS headers without credentials, another origin, or any origin under the empty default, gets none; `*`, a bare host or an origin with a path stops the app at startup. The requests use a host other than `localhost`, which HSTS skips |
| `Logging` | Structured logs (D-073): every event of a request, and its summary, carry the company id, the employee id and the `traceId` the response returns (`ErrorHandlingTests` checks the same on a `500`'s error line); a request with no caller has a correlation id and no tenant; no event holds an email, a password or a token. The tests read Serilog's events through a sink registered in the test host (`CapturedLogs`), the same pipeline production writes |

Some tests carry two categories, such as an endpoint test that is also `TimeSourceFailure`.
