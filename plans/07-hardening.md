# Plan Milestone 07: Hardening

- **Milestone:** 7, "Hardening" (`documentation/PROJECT.md`: edge-case tests, logging, error handling with ProblemDetails)
- **Branch:** `milestone-7`, from `main` after milestone 6 was merged (`f1a3282`)
- **Status:** P1–P4 decided by you (2026-12-05): P1, P3 and P4 as recommended; P2 Serilog, after you asked for the options in depth. Plan approved by you (2026-12-05), with Opus for the close's review. Step 0 done: D-072 to D-075 written; steps 1 to 6 done. Step 7: the first `/complete-milestone` run failed, the re-run passed with comments. **Done:** merged into `main` with your approval (`dada214`)
- **Date:** 2026-12-05

## Goal

Close the gaps between what the standards promise and what the API does, before the MVP is called done. `security-standards` asks for rate-limited clock endpoints, a strict CORS allow-list and HTTPS; `backend-standards` and `ARCHITECTURE.md` promise structured logs with the tenant and a correlation id; every error should be a `ProblemDetails`, including an unexpected one. Then work through the items earlier milestones deferred here, each with a test that can fail.

## Scope

**In scope**
- An unexpected exception answers `500` as a `ProblemDetails` with a `traceId`, never a stack trace or an empty body, and is logged once.
- Structured logs with the tenant id and a correlation id on every request's lines, and no personal data or tokens (P2).
- Rate limiting on login and on the clock endpoints, answering `429` as a `ProblemDetails` with `Retry-After` (P1).
- HTTPS and CORS as `security-standards` requires (P3).
- How durations and month totals round (P4).
- Every item deferred to milestone 7 (see "Items deferred to this milestone").

**Out of scope**
- The production chapter and the final docs pass: milestone 8.
- Account lockout, token revocation, equal-time login answers: production chapter (milestone 8).
- A second time provider: production chapter (D-012).
- The correction form: milestone 8, if at all (D-068).
- Performance tests (D-001).

## Items deferred to this milestone

| Item | Source | Where in this plan |
|------|--------|--------------------|
| Rate limiting on the clock endpoints (`security-standards`) and on login (P7) | Plans 04, 05 | P1, step 3 |
| Structured logging promised but not built (Serilog, tenant id, correlation id) | Plan 05 (review finding 7) | P2, step 2 |
| HTTPS isn't enforced, and CORS isn't set up | Plan 04 (close re-run #2) | P3, step 4 |
| `durationSeconds` is truncated to whole seconds; the month total adds truncated values | Plan 04 (re-run #4), plan 06 (nit 7) | P4, step 5 |
| After losing a clock-out race, the `409` body says "not clocked in" even when another device opened a new shift meanwhile | Plan 04 (re-run #3) | Step 5 |
| A provider time far ahead blocks the employee's next clock-ins with `503` (D-051): optionally log a warning on a large drift | Plan 04 (re-run #1) | Step 5 |
| Pin GitHub Actions by commit SHA | Plan 01 (review #10) | Step 5 |
| The month-start loop in `TimeZones.StartOfMonthUtc` doesn't change the result | Plan 06 (second run, nit 1) | Step 5 |
| The overdue question uses the `isOverdue` read at load | Plan 06 (second run, nit 4) | Step 5 |
| The month drop-down shows the old month while the new one loads | Plan 06 (nit 8) | Step 5 |
| The month tests compute the current month apart from the server | Plan 06 (nit 9) | Step 5 |
| A `401` from the login screen's own `me` call shows "session ended" | Plan 06 (nit 10) | Step 5 |
| The race tests' `BeforeShiftUpdate.Once` hooks are static | Plan 05 (second review, finding 10) | **Re-deferred** to the production chapter (milestone 8): xUnit runs a class's tests one at a time and nothing enables parallelism inside a class, so the hook is safe; recorded as a known limitation of the test harness |
| Login timing reveals whether an email has an account (D-063) | Plan 05 | Rate limiting (P1) slows it here; equal-time answers stay in the production chapter (milestone 8) |

## Decisions

Decided by you on 2026-12-05 (multiple-choice questions). Each is recorded with `/decision-document` in step 0: P1 is D-072, P2 D-073, P3 D-074, P4 D-075.

**P1. Rate limiting. Decided: option 1, as recommended.**
1. **ASP.NET Core's built-in rate limiter:** login limited per client IP address (for example 10 attempts a minute), the clock endpoints per employee from the token (for example 20 a minute); over the limit, `429` as a `ProblemDetails` with `Retry-After`. Limits in configuration, so tests can set them low.
2. Only login, per IP address.
3. None in the app; leave it to a reverse proxy or gateway (production chapter).

*Recommendation: option 1.* `security-standards` names the clock endpoints, and D-063 counts on login being limited. The built-in limiter needs no package, and per-employee partitioning on the clock endpoints can't be dodged by changing IP address. The limiter's windows use the server clock, which the time rule allows (it isn't a record time).
*What we give up:* one instance's memory holds the counters, so several instances would each allow the limit (production chapter: a shared store or the gateway).

**P2. Structured logging. Decided: option 2, Serilog** (Claude recommended option 1; you chose Serilog after an in-depth comparison: flat properties, one summary line per request, sinks by configuration, and the docs already say Serilog).
1. **The built-in `ILogger` with the JSON console formatter,** and a middleware that opens a logging scope with the tenant id, the employee id and the correlation id (the request's trace id, also returned as `traceId` in every problem) for each request. The docs change from "Serilog" to what is built.
2. Serilog (`Serilog.AspNetCore`), with its request logging and enrichers for the same three values, as the docs say today.

*Recommendation: option 1.* It gives the same structured lines with no new dependency, and the existing `CapturedLogs` test provider can check the scope's values. Serilog is a fine choice too, but its main extras (sinks, request summaries) matter once logs are shipped somewhere, which is a production-chapter question.
*What we give up:* Serilog's sinks and its one-line request summary.

**P3. HTTPS and CORS. Decided: option 1, as recommended.**
1. **HTTPS redirection and HSTS outside Development and Testing; CORS from a configured allow-list** (`Cors:AllowedOrigins`, empty by default, since the UI goes through the proxy, D-067), never `AllowAnyOrigin`; no credentials, since the token is a header, not a cookie.
2. CORS as in option 1; HTTPS left to the host or reverse proxy that terminates TLS, documented for the production chapter.
3. Neither until production.

*Recommendation: option 1.* It meets `security-standards` in the code, and a test can prove both in the Production environment. Behind a TLS-terminating proxy, production also needs the forwarded headers configured; that's noted for the production chapter.
*What we give up:* nothing for local use: Development keeps plain `http://localhost:5168`.

**P4. How durations and the month total round. Decided: option 1, as recommended.**
1. **Keep `durationSeconds` as whole seconds, truncated, and the month total as the sum of the shown durations,** so an admin can add up the rows and get the total. Document both in `API.md`.
2. Keep `durationSeconds` truncated, but compute the month total from the exact instants and truncate once: up to a second per shift more, but the rows no longer add up to the total.
3. Send durations in milliseconds.

*Recommendation: option 1.* Payroll needs a total anyone can check against the rows; the difference is under a second per shift. Option 3 changes the API's contract for no gain in a time clock.
*What we give up:* a month total can be up to a second per shift below the exact sum.

## Steps

| # | Step | What |
|---|------|------|
| 0 | Record the decisions | Full-format entries for P1–P4 with `/decision-document` |
| 1 | Unexpected errors | `UseExceptionHandler` with `ProblemDetails`: `500`, a `traceId`, no exception details outside Development; logged once |
| 2 | Logging (P2) | Serilog (`Serilog.AspNetCore`): a bootstrap logger so startup failures are logged, compact JSON on the console, `LogContext` enrichment with tenant, employee and correlation id after authentication, one request-summary line per request without query strings or headers; no emails, names or tokens in any log line |
| 3 | Rate limiting (P1) | Login and the clock endpoints, `429` with `Retry-After`, limits in configuration |
| 4 | HTTPS and CORS (P3) | Redirection and HSTS outside Development and Testing; the CORS allow-list |
| 5 | Deferred fixes | The `409` race body re-reads the open shift; P4's rounding documented; a warning log on a large provider drift; Actions pinned by SHA; the month-start loop removed; the overdue question re-reads `current`; the month drop-down keeps the picked month; the month tests read the server's current month; the login screen's `me` call doesn't end a session |
| 6 | Docs | README (rate limits, CORS setting), `API.md` (`429`, `500`, rounding), `ARCHITECTURE.md` (cross-cutting as built), `backend-standards` (logging as built), `TESTING.md`, `CLAUDE.md` |
| 7 | Close | `/complete-milestone`, including `code-review` on the model you choose, and CI green on the last commit |

## Verification

Performance tests are out of scope (D-001). Every check is run by an agent; you review only your own judgments (the decisions, the agent model, the merge). Tests that guard a rule get a bite check: the code is broken once on purpose, and the test must fail.

| # | What is checked | How | Why this method |
|---|-----------------|-----|-----------------|
| 0 | Every agreed decision is in full format | **Agent test:** the nine fields, in order, for each entry. **Manual review:** you approve the entries | Decisions are yours. **Result (2026-12-05): agent test passed.** A script checked the nine fields, in order, in D-072 to D-075; each id appears once, and a byte scan finds no control characters. P2's in-depth comparison and your choice of Serilog against Claude's recommendation are recorded in D-073. **Your review of the entries: approved (2026-12-06, after the close's re-run, with D-072 as rewritten).** |
| 1 | An unexpected error is a clean `500` | **Integration test:** an endpoint made to throw (a test-only service replaced to fail) answers `500` `application/problem+json` with a `traceId` and no exception text, in Production; the exception is logged once. **Bite check:** remove the handler, and the test fails | An empty or detailed 500 leaks internals or breaks the UI's error handling. **Result (2026-12-06): passed.** `app.UseExceptionHandler()` outside Development, before the status-code pages; with `AddProblemDetails` it answers `500` `application/problem+json` with the `traceId`, and its own log line carries the exception. 1 integration test (`ErrorHandlingTests`, `Endpoints`), hosted in Production: a time source that throws an unexpected `InvalidOperationException` makes clock-in answer `500` with `status` and `traceId`, and the body holds neither the exception's message, its type nor a stack frame; the message reaches the logs exactly once. **Bite check:** without the handler, the test failed. `API.md` lists the `500` with the other statuses every endpoint can return. Full suite 263/263 |
| 2 | Logs carry the tenant and correlation id, and no personal data | **Integration tests (a Serilog sink captured in the test factory, so the tests read what production writes):** a clock-in's events carry the company id, employee id and the same trace id the response returns, and its request-summary event has the status; a failed login's events contain neither the email nor the password; no event contains a token. The existing `CapturedLogs` tests keep working (Serilog also writes to the `ILogger` providers, or they move to the sink). **Bite check:** drop the enrichment, and the test fails | Logs are only useful for a payroll dispute if a line can be tied to a tenant and a request **Result (2026-12-06): passed.** Serilog 10.0 (`Serilog.AspNetCore`; the 11.x line needs Microsoft.Extensions 11): a static logger for startup failures, the host's logger from the `Serilog` section with compact JSON on the console, `Enrich.FromLogContext`, and the request summary written through the host's logger. After authentication the log context carries `CompanyId`, `EmployeeId` and `CorrelationId` (the problem's `traceId`); the summary sets the same three from the diagnostic context. 3 integration tests (`LoggingTests`, `Logging`): with time.now stubbed down, every event inside a clock-in (the provider's failure, the HTTP client's retries) and its summary carry the company, the employee and the response's `traceId`, and the summary has status `503`; an anonymous `/health` has a correlation id and no tenant; after a failed login, a login and a request with the token, no event holds the email, either password or the token. `CapturedLogs` is now a Serilog sink registered in the test host, and the existing log tests pass on it. **Bite checks:** without `Enrich.FromLogContext`, without the diagnostic context, or with the `Authorization` header logged, a test failed. Leaving the query string out of the summary's path can't be bitten in-process (the test server gives Serilog no raw query), so the setting stays explicit and has no test. Full suite 266/266 |
| 3 | Limits hold, per partition | **Integration tests (new `RateLimit` category):** with low limits, the next login from one address gets `429` with `Retry-After` and a `ProblemDetails`, while another address still gets in; the next clock request of one employee gets `429` while another employee's succeeds; a `429` writes nothing. **Bite check:** remove the policy from the clock group, and the test fails | A limit that also blocks other tenants or employees would be an outage, not a protection **Result (2026-12-06): passed.** The built-in limiter with two fixed-window policies, `login` (per client IP address) on `POST /api/auth/login` and `clock` (per employee from the token) on clock-in and clock-out; the reads aren't limited. `UseRateLimiter` runs after authorization, so a caller without a token stays a `401`. Limits from `RateLimiting` (default 10 per 60 seconds each), validated at startup; a refusal is a `429` `ProblemDetails` with `Retry-After` and the seconds in its detail, which the UI already shows. 4 integration tests (`RateLimitTests`, `RateLimit`), limits set to 2: two failed logins from one address, then the right password is a `429` while another address logs in; an employee's third clock action is a `429` with no provider call and no shift written, while `current` answers and another company's employee clocks in; a zero limit or window stops the app at startup. The other tests run with limits of 100000, set in the test factory. **Bite checks:** without the policy on clock-in, with one clock partition for everyone, with one login partition for every address, or without the options validator, a test failed. Full suite 270/270 **Superseded at the close:** login is now limited per email with a per-address ceiling; see "Review fixes (step 7)", finding 1 |
| 4 | HTTPS and CORS as configured | **Integration tests:** in Production, an `http` request is redirected to `https` and an `https` response carries HSTS; Development and Testing aren't redirected; a preflight from an allowed origin gets the CORS headers and one from another origin doesn't. **Bite check:** allow any origin, and the denied-origin test fails | `security-standards` requires both, and they're easy to break silently **Result (2026-12-06): passed.** Outside Development and Testing, `UseHsts` and `UseHttpsRedirection` (`307`; the port comes from Kestrel's https binding or `ASPNETCORE_HTTPS_PORT`). CORS: a default policy from `Cors:AllowedOrigins` (empty by default), `GET` and `POST`, the `Authorization` and `Content-Type` headers, no credentials; each origin must be an exact `http` or `https` origin, validated at startup, so `*` can't be configured. 9 integration tests (`WebSecurityTests`, `WebSecurity`): Production redirects `http` and sends HSTS on `https`; Testing does neither; a preflight from the allowed origin gets `Access-Control-Allow-Origin` and the `authorization` header, without credentials; another origin, or any origin with the empty default, gets no CORS header on a preflight or a `GET`; `*`, a bare host and an origin with a trailing slash stop the app. HSTS skips `localhost`, so the tests use another host name. Development isn't hosted by the tests (it would read the developer's user-secrets); it shares the condition Testing proves. **Bite checks:** with any origin allowed, without HSTS, without the redirect, with HTTPS in every environment, or without the origin validation, a test failed. Full suite 279/279 |
| 5 | Each deferred fix | **Integration tests:** the lost clock-out race's `409` carries the new open shift; a provider time far from the server clock logs a warning and is still stored as given (the time rule); the month tests read the current month from the response. **Unit tests (Vitest):** the overdue question after `current` says overdue; the drop-down keeps the picked month while loading; a `401` from the login's `me` shows the login error, not "session ended". **Agent test:** each Actions `uses:` is a 40-character SHA with its tag in a comment, and CI is green | Each was a review finding; each test must fail without its fix **Result (2026-12-06): passed, nine commits.** (1) The lost clock-out race's `409` re-reads the open shift: the existing race test now also asserts that the body shows the shift device C opened; bite: without the re-read it failed. `API.md`'s clock-out `409` row says so. (2) An answer more than `TimeSource:DriftWarning` (default 2 minutes, validated positive) from the server clock logs a warning; the provider's time is still returned and recorded. **Drift from the plan:** tested in the `FailoverTimeSource` unit tests (3 cases: 30 s behind, no warning; 121 s behind and an hour ahead, one warning each, and the provider's time kept), not as an integration test: the server clock can't be moved there, since token lifetimes are checked against the real clock, and the seeded shift would make an answer near today a `503` (D-051). Bite: without the log call, the two warning cases failed. (3) The month-start loop removed, with a comment on why the result is the same; the 7 `MonthStartTests` pass unchanged. (4) The month tests read the current month from the same `ServerClock` instance the server reads, fixed for the class, so a run across a month boundary can't disagree. **No bite possible:** moving that clock a month makes every request a `401` (the token), old tests and new alike; the fix holds by construction. (5) P4: `API.md` states the truncation of `durationSeconds` and that `totalSeconds` is exactly the sum of the rows (D-075). (6) The four `uses:` lines are pinned to 40-character SHAs with the exact version in a comment (checkout v7.0.1, setup-dotnet v6.1.0, setup-node v7.2.0); a search finds no unpinned line, and CI on the push is green. (7) Clocking out reads `current` first: a shift that became overdue since the page loaded is asked about, and a shift closed elsewhere refreshes the view with no `POST` (2 Vitest tests; bite: both failed without the change). (8) The month drop-down shows the pick at once; the total and shifts show only for the picked month, "Loading…" meanwhile, and a failed month shows its error alone (2 Vitest tests; bite: both failed). (9) Only a request with the session's token ends a session; a `401` from the login's own `me` shows a login error (1 Vitest test; bite: it failed). Backend 282/282, UI 64/64, typecheck, lint and build clean |
| 6 | The docs describe what was built | **Agent review** of every changed doc against the code, then `code-review` at the close | The docs are graded **Result (2026-12-06): passed.** Each doc travelled with its code (README: logs, rate limits, HTTPS and CORS, the drift setting, pinned Actions; `API.md`: `500`, `429`, transport, rounding, the race `409`; `ARCHITECTURE.md`: cross-cutting as built; `TESTING.md`: the `Logging`, `RateLimit` and `WebSecurity` categories; `backend-standards`: logging as built). The review against the code found and fixed: `ARCHITECTURE.md`'s clock-out race and error list (now with `429`, `500` and the re-read `state`), `CLAUDE.md`'s status, and `PROJECT.md`'s status and milestone 7 row (Claude correction 2). Every log call in `src/` uses `[LoggerMessage]`, as the logging rule now says. One wording difference in a decision is left for your approval: D-072 says the policies sit "on the route groups", but they sit on the login endpoint and the two clock actions, since the shifts group also holds the reads, which aren't limited |
| 7 | The milestone is complete | `/complete-milestone`, including `code-review` on the model you choose, and CI green on the last commit | The standard gate |

## Risks

- **Rate limits that trip the tests or the UI.** The integration tests make many requests per employee. *Mitigation:* limits come from configuration; the test factory sets them high except in the rate-limit tests, which set them low.
- **HTTPS redirection breaking the tests or the local run.** *Mitigation:* only outside Development and Testing, and a test proves both sides.
- **Logging personal data by accident** (an email in an exception message, a token in a header dump). *Mitigation:* the request summary logs the path without the query string and no headers; a test scans the captured events for the email, the password and the token.
- **Serilog changes the logging pipeline under existing tests** (`CapturedLogs` checks, such as "a taken email never reaches the logs"). *Mitigation:* run the full suite after step 2 and keep those checks reading the same events production writes.
- **A provider-drift warning mistaken for a fallback to the server clock.** *Mitigation:* the server clock is only compared, never stored; the test asserts the provider's time is what's recorded, and `code-review` checks it.

## Done criteria

- [x] P1–P4 are decided (2026-12-05).
- [x] P1–P4 are recorded in full format, approved by you (2026-12-06).
- [x] Every item deferred to milestone 7 is done or re-deferred with a reason.
- [x] An unexpected error is a `500` `ProblemDetails` with a `traceId`, in every environment but Development.
- [x] Log lines carry the tenant and correlation id, and no personal data or tokens, proven by tests.
- [x] Login and the clock endpoints are rate-limited per partition, proven by tests.
- [x] HTTPS and CORS behave as P3 decides, proven by tests.
- [x] Each verification above has passed, or is recorded as deferred with a reason.
- [x] `/complete-milestone` passes, and `milestone-7` is merged into `main` after your approval.

## Review fixes (step 7)

`/complete-milestone`, first run (2026-12-06, `code-review` on Opus): check 3 failed on one important finding. You chose the per-email login limit with a per-address ceiling (D-072 rewritten), to fix minor finding 2 and nits 4 to 7 now (nit 3 is D-072's wording, fixed by the rewrite), and to write the four Challenged lines as proposed. Then the whole skill runs again.

| # | Finding | Fix |
|---|---------|-----|
| 1 (important) | Login limited per IP address only: a whole office behind one address shares 10 logins a minute, every reload is a login (D-060), so clock-ins are delayed, a payroll error; one company's guessing can block another's | Login per email (`LoginPerEmail`, 5 a minute, trimmed and lower case, checked in the endpoint before the password, since a policy can't read the body) and a per-address ceiling (`LoginPerAddress`, 100 a minute). 2 tests replace the per-address one: an email is limited from any address and in any case while a colleague on the same address logs in; one address has a ceiling across emails. **Bite checks:** without the per-email check, without its normalization, without the per-address policy, or keyed by address as before, a test failed |
| 2 | The `500`'s error line had no `CorrelationId`, `CompanyId` or `EmployeeId`: the exception handler logs outside the log-context middleware, while the docs said the error is logged with the id | An enricher (`CallerEnricher`) adds the three ids to every event written during a request, from `IHttpContextAccessor`; the middleware and the diagnostic-context code are gone. `ErrorHandlingTests` asserts them on the error line. **Bite check:** without the enricher, it and two logging tests failed. The correlation id comes from the request's own activity, not `Activity.Current`; no test can tell the two apart here, since no event is written inside an outgoing call's child activity |
| 3 (nit) | D-072 said the policies sit on route groups | Fixed in D-072's rewrite |
| 4 (nit) | README and `API.md` said HTTPS is enforced "outside Development"; the code also exempts Testing | Both say "outside Development and Testing" |
| 5 (nit) | `ErrorHandlingTests` hosts Production and passed only because no https port was known | It sets `https_port` and sends its requests over https |
| 6 (nit) | An allowed origin with a default port, user info or a fragment passed the startup check but could never match | Each origin must equal `scheme://authority`; 3 more startup cases and a test that a non-default port (`http://localhost:5173`) is allowed. **Bite check:** with the old check, the 3 cases failed |
| 7 (nit) | `UseCors` inside `UseExceptionHandler`: the handler clears headers, so a cross-origin `500` would lose its CORS header | **Didn't reproduce:** the CORS middleware adds its headers when the response starts, after the handler clears it. Kept as a guard test (a `500` for an allowed origin carries `Access-Control-Allow-Origin`); bite: without `UseCors` it failed |

`/complete-milestone`, re-run (2026-12-06, `code-review` on Opus): every check passed, no important finding, and the first run's seven findings were verified as fixed. You chose to leave finding 1 as it is, to fix 2 to 8 before the merge, and approved D-072 to D-075. A pass with comments, so no further re-run.

| # | Finding | Outcome |
|---|---------|---------|
| 1 (minor) | The per-email limit counts attempts from any address, so someone who knows an email can keep that person's logins refused | **Left as it is, by your choice.** The Challenged line of D-072 records the reviewer's suggestion (a strict limit per email and address, a looser one per email) |
| 2 (minor) | The per-address ceiling of 100 a minute can still block a very large site, while the README promised colleagues never block each other | D-072 and the README describe the ceiling as a flood guard, to raise for a larger site |
| 3 (minor) | Your approval of D-072 to D-075 wasn't recorded | Recorded in row 0 and the done criteria |
| 4 (minor) | `ARCHITECTURE.md` said every refused request never reaches the endpoint; the per-email limit refuses inside it | Reworded |
| 5 (nit) | `Program.cs` still said "Login per IP address" | Reworded |
| 6 (nit) | Verification row 3 described the replaced login limit | Points to review fix 1 |
| 7 (nit) | `Retry-After` is the whole fixed window, so it can overstate the wait | Stated in `API.md`'s `429` rows |
| 8 (nit) | The login email had no length cap before it became a limiter key and a query parameter | Over 256 characters is a `400`; 1 integration test. **Bite check:** without the cap, it failed |

## Deferred to later milestones

| Finding | Moves to | What to do there |
|---------|----------|------------------|
| The race tests' static `BeforeShiftUpdate.Once` hooks | Milestone 8, production chapter (known limitation) | Make the hook per test database if parallelism inside a class is ever enabled |
| Equal-time login answers (D-063) | Milestone 8, production chapter | A dummy hash for unknown emails |
| Behind a TLS-terminating proxy, forwarded headers are needed, or the https redirect loops and the per-address login ceiling is shared; `/health` probes over plain http get a `307` in Production (review of D-074) | Milestone 8, production chapter | Describe the hosting setup: forwarded headers, the https port, the health probe's scheme |
| Every item deferred to milestone 8 by plans 00 to 06 | As listed there | Unchanged by this plan |

## Claude corrections

| # | What Claude got wrong | How it was caught and fixed |
|---|----------------------|-----------------------------|
| 1 | Wired `UseSerilogRequestLogging` without a logger, so with `preserveStaticLogger` the request summaries went to the static startup logger, not the host's sinks (production's settings and the test sink never saw them) | Caught by the new logging test before the commit: no summary event arrived. Fixed by passing the host's `Serilog.ILogger` to the middleware (`RequestLogging.Configure`) |
| 2 | Left `PROJECT.md`'s status line at "milestones 0–4 closed and milestone 5 (Auth) at its close" through milestone 6's close | Found in step 6's docs pass. Fixed: the status line and milestone 7's outcome row now match what was built |
