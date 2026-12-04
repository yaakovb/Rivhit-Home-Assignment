# Plan Milestone 02: Time source

- **Milestone:** 2, "Time source" (`documentation/PROJECT.md`: `ITimeSource` over one external provider (time.now), failover-ready, using the company's time zone; reject when it fails; tests. When this plan was written the row still said two providers, primary and failover; P1 changed it)
- **Branch:** `milestone-2`, from `main` after milestone 1 was merged (`1f637a3`)
- **Status:** steps 0–8 done (2026-12-04; step 4 dropped with P1). Step 9 done: `/complete-milestone` passed on run 4 (runs 1–3 failed on important findings), merged into `main` with your approval (2026-12-04)
- **Date:** 2026-12-03

## Goal

The one piece of the brief that no other system gives us for free: a trustworthy "now" from outside the server. After this milestone, `ITimeSource.GetCurrentTimeAsync(zone)` returns a UTC instant from an external provider (time.now) for the company's time zone, and throws a clear "time unavailable" error when the provider fails, never falling back to the server clock. It's built failover-ready: the providers are an ordered list in configuration, so a second provider later is one client and a config entry (P1). Milestone 4's clock-in and clock-out endpoints only call it.

It's built and proven in isolation: no database, no endpoint. The tests replace the network with stub HTTP handlers, so every failure mode (error, timeout, garbage, wrong zone, DST edge) is tested on every push without depending on the providers being up.

## Scope

**In scope**
- `ITimeSource` and its result type in Application. The result carries the UTC instant, which provider produced it, and the provider's raw answer for the audit (D-017 notes).
- One provider client (time.now) in Infrastructure, a typed `HttpClient` that parses its answer into a UTC instant.
- Sanity checks on every answer: it parses, its zone is the zone we asked for, it carries an offset or a Unix time (a bare local time is ambiguous in the repeated October hour), and that offset agrees with the zone's rules for that instant.
- An `ITimeSource` that tries the configured providers in order and moves on after an error, a timeout or a failed sanity check. With one provider configured, a failure means "time unavailable". Tests run it with two stub providers to prove the failover path works.
- Resilience: per-call timeouts and a circuit breaker per provider (P2).
- A time-provider check in `/health` (deferred from milestone 1, P4).
- Configuration: base URLs and any API key, with keys in user-secrets or environment variables, never in `appsettings*.json`.
- Tests: the `TimeSourceFailure` category (provider fails, slow, invalid; failover between two stub providers), and the provider side of `Dst` (the skipped March hour and the repeated October hour in `Europe/Zurich`, and a second zone).
- Every item deferred to milestone 2 (see "Items deferred to this milestone").

**Out of scope**
- Using the time in a clock record: entities and the database (milestone 3), the endpoints and the `503` response (milestone 4). The clock-out-before-clock-in case is decided there (P3).
- Storing the provider id and raw answer in the database (milestone 3, `DATA.md` `ClockInSource`).
- Serilog and `ProblemDetails` (milestone 7). This milestone logs through `ILogger`.

## Items deferred to this milestone

| Item | Source | Where in this plan |
|------|--------|--------------------|
| Provider answer must carry an offset or a Unix time; log the raw answer; `Dst` covers the repeated hour (D-017 notes) | Plan 00 | Scope, steps 3–4 and 6 |
| Full-format rewrite of D-011, D-012, D-013 and D-017 (D-026) | Plan 00 | Step 0 |
| No decision on retrying a time provider | Plan 00 | P2 |
| Time value plausibility and skew between providers | Plan 00 | P3 |
| Health check for the time providers | Plan 01 | P4, step 7 |
| Remove `--ignore-exit-code 8` from `TimeClock.UnitTests.csproj` | Plan 01 | Step 2: the first unit test arrives |
| `/test` filter syntax (`--filter-trait`) | Plan 01 | Step 1 |
| Move the required test categories to `documentation/` (D-020, P7 of plan 01) | Plan 01 | **Re-deferred to milestone 4.** Plan 01 said to revisit it when milestones 2–4 add the tests. Milestone 4 is when the last categories arrive, so the list is final then |

**Exception for `/test` in milestone 2:** `TenantIsolation` (milestone 3), `DoubleClock` and `Concurrency` (milestone 4) are expected to be missing. `TimeSourceFailure` and `Dst` must be present. As in milestone 1, a "not ready" verdict caused only by those three missing categories doesn't block; any failing or skipped test does.

## Decisions

Proposals with a recommendation. **Nothing is agreed until you decide.** Each agreed decision is recorded in full format with `/decision-document` in step 0, together with the rewrites of D-011, D-012, D-013 and D-017.

**P1. Which providers (decided 2026-12-04: one provider, time.now, failover-ready).** A research subagent tested seven candidates live on 2026-12-03 (full report: [`documentation/TIME_PROVIDERS.md`](../documentation/TIME_PROVIDERS.md)) (Claude spot-checked the two recommended ones the same evening). Only two work today without a key; worldtimeapi.org was unreachable and has a long outage history; TimeZoneDB and API Ninjas forbid commercial use on their free tiers; Abstract's IANA support is unverified.

| Provider | Key | Commercial use | Answer | Measured |
|----------|-----|----------------|--------|----------|
| time.now | No | Yes, with a required link back | `utc_datetime`, `unixtime`, local time with offset, zone echoed | 0.40 s median, 0 of 23 failed |
| timeapi.io (v1 endpoint only) | No | Unverified (no terms page) | Local time with offset, `utc_offset_seconds`, zone echoed | 0.31 s median, 2 of 23 returned 502 |
| ipgeolocation.io | Free key | Yes, 1,000 calls a day free | Unix ms and offset | Not measured (key needed) |

1. **Primary time.now, secondary timeapi.io v1.** No keys: a reviewer runs it as is. Different operators and infrastructure (BunnyCDN vs nginx), so one outage doesn't take out both.
2. Primary time.now, secondary ipgeolocation.io. Commercial terms are clear on both, but the failover needs a free key, so a reviewer without one runs with a single provider.
3. Primary timeapi.io, secondary time.now. Slightly faster, but timeapi.io's 502s argue against making it primary.

*Recommendation: option 1*, with the providers' URLs in configuration so either can be swapped without a code change, and ipgeolocation.io named in `DECISIONS.md` as the production failover if timeapi.io's unverified terms matter. *Obligations:* time.now's terms require a link back, so the README credits it. timeapi.io's older endpoint returns local time without an offset and must never be used. *Limitations, stated in the decision:* neither has an SLA or a stated rate limit, and timeapi.io's terms and operator are unverified.

**Decided (2026-12-04): time.now only, failover-ready** (your option, not one of the three above). You chose not to run a second provider in the assignment: the terms-clear alternatives need an account and a payment line, and timeapi.io, the free one, has unverified terms and returned 502 on 2 of 23 calls. Claude pointed out that timeapi.io needs no card; you kept one provider and asked for the code to stay ready for a second. So the providers are an ordered list in configuration and the failover `ITimeSource` walks it; adding a provider is one client plus a config entry. D-012 (two providers) is rewritten accordingly in step 0, and the documentation says a secondary provider is deferred to production. *Consequence:* when time.now is down, every clock action is rejected with `503` (D-013).

**Design points from the research (not decisions, they follow from P1 and the rules):** every request sends `Cache-Control: no-cache`; a 429 counts as a failure and fails over; the stored raw answer drops time.now's `client_ip` field (it's the server's IP, but it doesn't belong in an audit record); parsing accepts only an explicit offset or UTC field, never a bare local time.

**P2. Retry, timeouts and the circuit breaker (deferred from milestone 0; rewritten 2026-12-04 for one provider). Decided 2026-12-04: option 1, as recommended.**
1. One quick retry on a transient failure (network error, 5xx, 429, timeout), then the next provider in the list, which today means "time unavailable". Each attempt has a 2 s timeout and the whole call a 4 s budget. A circuit breaker per provider fails fast for 30 s after repeated failures. Built with `Microsoft.Extensions.Http.Resilience`, Microsoft's standard package.
2. No retry: one attempt with a 2 s timeout, then "time unavailable". The employee presses the button again.
3. Hand-written: a timeout and a try/catch, no circuit breaker.

*Recommendation: option 1.* With one provider, failover can't be the retry any more, so a single dropped packet would reject a clock-in. One retry absorbs that, and the 4 s budget still bounds the wait for an employee standing at the clock. A wrong answer (bad zone, bad offset, garbage) is not retried: it's a provider failure, not a blip. The circuit breaker stops every request paying the timeouts while time.now is down. When a second provider is added, the same pipeline gives "retry once, then fail over" with no code change. The retried answer is at most about 2 s later than the first attempt would have been, which is within the network-delay limitation the research already states. *Cost:* one package. Its internals use the system `TimeProvider` for timeouts, which is fine: it isn't a record time (D-031).

**P3. Plausibility and skew between providers (deferred from milestone 0). Decided 2026-12-04: option 1, as recommended.**
1. Check each answer on its own: it parses, its zone matches, it has an offset, and the offset is the one the IANA rules give for that zone at that instant. No cross-check between providers. Clock-out not after clock-in is rejected in milestone 4 (the database already has `ClockOutUtc > ClockInUtc`).
2. Also ask both providers on every call and reject if they disagree by more than N seconds. Doubles the calls and latency, and a single provider outage blocks everyone.
3. Compare against the server clock. Rejected: it treats the server clock as the reference although the brief distrusts it for records, and needs a tolerance to tune. (The first reason given here, "the time rule bans the server clock", was wrong: Claude correction 1.)

*Recommendation: option 1.* The offset check catches the dangerous case (a provider answering for the wrong zone or with a wrong DST offset) without a second call. Skew between providers is a few hundred milliseconds in practice; the case it can break (a clock-out whose provider is behind the clock-in's) is caught by the database check and handled in milestone 4. *Limitation:* a provider that is wrong by minutes but self-consistent isn't detected. Stated in the decision.

**P4. What `/health` says when a provider is down. Decided 2026-12-04: option 1, as recommended.**
1. `Degraded` (still 200) when one or both providers are down. The database stays the only `Unhealthy` cause. The check uses the last call's result (an open circuit shows as a failed call), so a health probe doesn't spend the providers' quota.
2. `Unhealthy` (503) when both are down. A load balancer would then pull every instance, which also blocks reading shifts.
3. A live call to each provider on every probe.

*Recommendation: option 1.* With both providers down, clocking is rejected with a clear 503 by design, but the API still serves everything else, so taking the instance out of rotation would make things worse. `Degraded` makes the outage visible to monitoring. Option 3 burns the free quota on probes.

**P5. How the tests reach the providers. Decided 2026-12-04: stubs only, no live test** (option 1 without its live smoke test). You decided that no test ever calls time.now. The tests replay real recorded answers through stub handlers. *Limitation:* nothing in the test suite notices if time.now changes its format; in production, strict parsing turns a format change into a provider failure (`503` for clock actions, `Degraded` on `/health`), never a wrong time.
1. Stub `HttpMessageHandler` in unit tests, replaying real recorded answers (including DST-edge answers built from them). No network in CI. Plus one opt-in live smoke test per provider, tagged `[Trait("Category", "LiveTimeProvider")]`, excluded in CI with `--filter-not-trait` and run by the agent locally before the close.
2. A stub HTTP server (WireMock.Net) in integration tests.
3. Call the real providers in CI.

*Recommendation: option 1.* The failure modes that matter (timeout, garbage, wrong zone, the repeated hour) can't be produced on demand by a real provider, and a provider outage must not turn CI red. A stub handler needs no extra package. The live smoke test proves the parser still matches the real answer format. Option 3 makes CI flaky and spends quota.

## Steps

One commit per step at least, following the git standard. Each commit builds and its tests pass.

| # | Step | Output |
|---|------|--------|
| 0 | Record the decisions | Full-format entries for the agreed proposals (D-037 onwards) and the rewrites of D-011, D-012, D-013 and D-017, with `/decision-document` |
| 1 | `/test` filter syntax | The `test` skill passes a filter as `--filter-trait "Category=<name>"` |
| 2 | The `ITimeSource` contract | `ITimeSource`, the result type (`UtcInstant`, `Provider`, `RawAnswer`), `TimeSourceUnavailableException`, and zone validation (an unknown IANA zone is a caller error, not a provider failure). First unit tests; `--ignore-exit-code 8` removed |
| 3 | time.now client | Typed `HttpClient`, parsing to a UTC instant, the sanity checks from P3, configuration and key handling. Unit tests on recorded answers: normal, wrong zone, missing offset, wrong offset, garbage, HTTP error |
| 4 | (Dropped) | The secondary provider client is deferred to production (P1). Step numbers are kept so the other references stay valid |
| 5 | Failover-ready source and resilience | The `ITimeSource` that walks the configured provider list, with the P2 timeout and circuit breaker, registered in DI with time.now as the only provider. `TimeSourceFailure` tests: time.now fails, is slow or answers garbage → `TimeSourceUnavailableException`; circuit open → fails fast. With two stub providers configured: the first fails → the second answers, and the result names it |
| 6 | DST edge cases | `Dst` tests: an answer in the repeated October hour (both 02:30 +02:00 and 02:30 +01:00) gives two different, correct UTC instants; an answer around the skipped March hour; the same for a second zone (`Europe/London`), proving nothing is tied to Zurich |
| 7 | Health check | A time-provider check in `/health` per P4, with tests |
| 8 | Docs | README (credits time.now, as its terms require), `CLAUDE.md` commands, `ARCHITECTURE.md` and `PROJECT.md`'s milestone 2 row (one provider, failover-ready, secondary deferred) |
| 9 | Close the milestone | `/complete-milestone` passes, then `milestone-2` is merged into `main` after your approval |

## Verification

Performance tests are out of scope (D-001). Every check is run by an agent; you review the decision entries (#0), choose the review model and approve the merge (#9).

| # | What is checked | How | Why this method |
|---|-----------------|-----|-----------------|
| 0 | Every agreed decision and the four rewrites are in full format | **Agent test:** the agent checks each entry has the skill's nine fields. **Manual review:** you approve the entries | Decisions are yours **Result (2026-12-04): passed.** `/decision-document` wrote D-037 to D-040 (P2–P5) and rewrote D-011, D-012 (now one provider, P1), D-013 and D-017; a script checked each has the nine fields in order, and the four brief one-liners are gone. The skill's consistency check found 9 doc lines still describing two providers; you approved the edits and they were applied in the same commit. **Manual review: you approved the entries on 2026-12-04** |
| 1 | The skill gives a filter that works | **Agent test:** run the skill's command with `--filter-trait "Category=Health"`; it selects the 2 `Health` tests | A wrong filter silently runs nothing **Result (2026-12-04): passed.** The skill now says `--filter-trait "Category=<name>"` for a category and `--project <path>` for a project. Both commands, run as written, selected the 2 `Health` tests and passed |
| 2 | The contract rejects bad input before any network call | **Unit tests:** an unknown zone throws an argument error; the run passes without `--ignore-exit-code 8` | The first unit tests; the exit-code exception must go **Result (2026-12-04): passed.** `ITimeSource`, `TimeReading` (refuses a non-UTC instant), `TimeSourceUnavailableException` and `TimeZones.FindIana` are in Application. 9 unit tests pass: two IANA zones found; an unknown zone, a Windows id (`W. Europe Standard Time`), an empty and a blank id rejected; a UTC instant accepted, `Local` and `Unspecified` rejected. `--ignore-exit-code 8` is removed and `dotnet test --project tests/TimeClock.UnitTests` exits 0 |
| 3 | The client turns every kind of answer into either a correct UTC instant or a provider failure | **Unit tests** on recorded real answers and edited copies | Parsing and sanity checks are pure logic, best tested exhaustively with fixed inputs **Result (2026-12-04): passed.** `TimeNowClient` (Infrastructure) sends `GET api/timezone/{zone}` with `Cache-Control: no-cache`, parses `datetime` only with an explicit offset, checks the zone and that the offset matches the zone's rules, and requires `utc_datetime` to be the same instant. The raw answer is kept without `client_ip`. 15 new tests (category `TimeSourceFailure`) on the recorded real answer and edited copies: the real answer gives 21:14:22.398014Z and names `time.now`; the request path and no-cache header; another zone, no offset, a summer offset in December, a disagreeing UTC time and four kinds of garbage are each a `TimeProviderAnswerException`; 500, 502, 429 and 404 are each an `HttpRequestException`. Unit tests: 24/24. The unit test project now also references Infrastructure, to test the client |
| 5 | Rejection, timeouts and the failover path behave as decided | **Unit tests** (`TimeSourceFailure`) with stub handlers that fail, hang or return garbage, run through the real DI and resilience pipeline | These are the brief's failure modes; only stubs can produce them on demand **Result (2026-12-04): passed.** `FailoverTimeSource` walks `TimeSource:Providers` (default: time.now). Each client sits behind `Microsoft.Extensions.Http.Resilience` 10.11.1's standard handler, set to one retry after 100 ms, a 2 s attempt and 4 s total timeout, and a circuit breaker that opens after 10 attempts at 50% failures, for 30 s (3 until the closing review, D-037). All of these are configurable. 12 new tests (`TimeSourceFailure`) run the real DI registration and pipeline with 0.3 s and 1 s timeouts: a 502 or 429 is retried once and succeeds; a persistent 500 is rejected after exactly 2 calls; an invalid answer is rejected after 1 call (not retried); a hanging provider is cut off by the budget; an open circuit fails fast with no provider call (it opens after 10 attempts, 5 calls with one retry each); with `[time.now, backup]` a time.now failure moves on to the backup, and the backup isn't asked when time.now answers; an unregistered configured provider fails when the time source is built (the Api builds it at startup, added at the close); an unknown zone calls no provider; the caller's cancellation propagates instead of becoming "time unavailable". Stable over 3 runs. Full suite 38/38, including the `/health` integration tests with the time source registered |
| 6 | DST edges convert correctly in more than one zone | **Unit tests** (`Dst`) with fixed answers around both 2026 transitions in `Europe/Zurich` and `Europe/London` | The repeated hour is the case D-017's challenge raised **Result (2026-12-04): passed.** 16 tests (`Dst`), each run in `Europe/Zurich` and `Europe/London`, all through the real client. Both passes through the repeated October hour convert to their own UTC instant, one hour apart. Across the skipped March hour the clock moves one second. A wall-clock time inside the skipped hour is rejected, because its offset can't match the rules. Summer and winter offsets are accepted in their season and rejected in the wrong one |
| 7 | `/health` reflects provider state without spending quota | **Integration tests:** provider up → `Healthy`; provider down → `Degraded` (200); the probe makes no provider call when the state is known | The health semantics are the decision in P4 **Result (2026-12-04): passed.** `FailoverTimeSource` records each provider's last result in `TimeProviderStatus`, and `TimeSourceHealthCheck` (in the Api, which owns `/health`) reads it. An integration test against a real SQL Server with time.now stubbed: before any call → `Healthy` with no provider call; time.now down → the clock action is rejected and `/health` is `Degraded` with 200, twice, with no extra provider call; time.now back → the next call succeeds and `/health` is `Healthy` again. Full suite 55/55. The check moved from Infrastructure to the Api because only the Api references the health-check abstractions |
| 8 | The docs describe one provider, failover-ready, with the secondary deferred, and credit time.now | **Agent review:** a search for "two providers", "primary", "failover" across `documentation/`, the README and `CLAUDE.md`; each hit matches P1. The README credit line is present | Docs drifting from a changed decision is what milestone 0's and 1's reviews kept finding **Result (2026-12-04): passed.** I searched `documentation/` (except the research file), the README, `CLAUDE.md` and `.claude/` for two-provider, primary, failover and fallback wording. Every hit matches P1: one provider, failover-ready, and never a fallback to the server clock. The README credits Time.Now with a link and explains the `TimeSource` settings and `Degraded`. `CLAUDE.md` has the milestone 2 status, the test categories and the per-project test command. `ARCHITECTURE.md` lists the built components and the health semantics. `PROJECT.md`'s row was updated in step 0 |
| 9 | The milestone is complete | `/complete-milestone`, including `code-review` on the model you choose | The standard gate **Result (2026-12-04): three runs so far.** Run 1: `code-review` (Opus) found 2 important and 8 minor; #1 accepted as D-041, the rest fixed or deferred (correction 2). Run 2 (re-review): the `internal` `TimeReading` constructor didn't protect Application; you revised D-031 to review only (e5213ad). Run 3: an allowlist of exception types let some bad answers escape as caller errors; fixed so any provider-side fault is a provider failure, with 3 tests that fail without the fix, plus 5 minor wording fixes. Full suite 60/60. Run 4: passed, no important findings; 3 minor and 3 nits deferred to milestone 3 at your choice. You approved the merge |

## Risks

- **time.now changes its format, adds a key or shuts down.** With one provider, clocking stops until it's back (P1). *Mitigation:* parsing that fails closed (a failed parse is a provider failure, never a guess), and the failover-ready design: a second provider is a client plus a config entry.
- **Free-tier rate limits under real load.** *Mitigation:* stated as a production limitation in `DECISIONS.md` and the production chapter (a paid tier or an NTP-backed service of our own); tests never hit the network.
- **Time.** Two and a half days left for milestones 2–8. *Mitigation:* no database or endpoint work here; the steps are small and mostly tests.
- **The resilience package and the server clock.** The package uses the system `TimeProvider` internally for its timeouts. That's fine: it isn't a record time (D-031, revised in this milestone).

## Done criteria

- [x] Every proposal is decided (all five on 2026-12-04).
- [x] Each agreed decision, and the rewrites of D-011, D-012, D-013 and D-017, are in `DECISIONS.md` in full format, and you approved them.
- [x] Every item deferred to milestone 2 is done or re-deferred with a reason.
- [x] `ITimeSource` returns a UTC instant from time.now and throws "time unavailable" when it fails; the failover path is proven with two stub providers. The returned time never comes from the server clock.
- [x] `TimeSourceFailure` and `Dst` tests pass, locally and in CI, without any call to time.now (CI run 47304120717: 55/55).
- [x] `/health` reports provider state as decided.
- [x] Each verification above has passed, or is recorded as deferred with a reason.
- [x] `/complete-milestone` passes, and `milestone-2` is merged into `main` after your approval.

## Deferred to later milestones

| Finding | Moves to | What to do there |
|---------|----------|------------------|
| A second, independent time provider (P1) | Milestone 8, production chapter | Deferred so the assignment doesn't open a payment line with a provider. Candidates and trade-offs are in `documentation/TIME_PROVIDERS.md`; the code is failover-ready |
| Move the required test categories to `documentation/` (D-020) | Milestone 4, Clock in/out API | The last categories arrive there, so the list is final |
| Clock-out whose provider time isn't after clock-in (P3) | Milestone 4, Clock in/out API | Decide the response (`409` or retry) on top of the database check |
| `Dst` for durations: a shift that crosses a DST change has the correct length (the `test` skill's definition) | Milestone 4, Clock in/out API | Milestone 2 covers the provider side (converting answers in the DST hours); durations need shifts |
| Store the provider id and raw answer with each record | Milestone 3, Domain + data | `ClockInSource` / `ClockOutSource` and the raw answer in `DATA.md` |
| `FailoverTimeSource` is a singleton holding one typed `HttpClient`, so its handler never rotates (review #3) | Milestone 3, Domain + data | Set `PooledConnectionLifetime` on the primary handler, or make `FailoverTimeSource` scoped (`TimeProviderStatus` stays a singleton) |
| A valid IANA alias (`Europe/Kiev`) fails the exact zone-echo check, and one tenant's failures flip the global `/health` (review #7) | Milestone 3, Domain + data | Accept only canonical IANA ids for `Company.TimeZone`, or compare zones by resolving both names |
| The time limit doesn't cover a slow response body (review #1, D-041) | Milestone 8, production chapter | Accepted limitation; the fix is `HttpClient.Timeout` just above the total limit, plus a stalled-body test |
| D-037's hanging-outage arithmetic is wrong: the breaker counts the cancelled retry as a success, so a hang opens the circuit after about 6 actions, and only because `FailureRatio` is exactly 0.5 (review run 4 #1) | Milestone 3, Domain + data | Reword D-037; optionally a test where a hanging stub opens the circuit |
| No test for a non-caller `OperationCanceledException` counting as a provider failure (the D-041 path) (review run 4 #2) | Milestone 3, Domain + data | A stub throwing `TaskCanceledException` with the caller's token not cancelled, expecting failover or "time unavailable" |
| `TimeNowBaseUrl` isn't validated; a base without a trailing `/` silently drops a path segment (review run 4 #3) | Milestone 3, Domain + data | `.Validate` an absolute URI whose path ends with `/`, or normalise it in `PostConfigure` |
| A code bug inside a provider call and an outage both log at Warning, and `/health` records only the outer type (review run 4 #4) | Milestone 3, Domain + data | Log unexpected exception types at Error, or record the innermost type |
| `ITimeProviderClient`'s `<exception>` docs still read as an allowlist (review run 4 #5) | Milestone 3, Domain + data | Say "anything except the caller's cancellation is a provider failure" |
| Plan 02's header quotes PROJECT.md's old two-provider row (review run 4 #6) | Milestone 3, Domain + data | Fix in passing; it's this plan's own text |
| Every item deferred to milestones 3–8 by plans 00 and 01 | As listed there, except plan 01's "current time for non-record uses", which is closed (the analyzer is gone) | Unchanged by this plan |

## Claude corrections

| # | What Claude got wrong | How it was caught and fixed |
|---|----------------------|-----------------------------|
| 1 | Claude misread the brief. "Do not use the browser clock or the server's local clock **for the record**" (ASSIGNMENT.md) became a ban on *all* server-clock use. D-031 and the milestone 1 analyzer (`BannedSymbols.txt`, `Directory.Build.targets`), the CI SQL-clock grep, and the time-rule text in `CLAUDE.md`, the rules, the agents, the skills, the README and `DECISIONS.md` were all built on that misreading, and it shaped milestone 2 too (P3 option 3 was rejected as "reads the server clock"; `TimeSourceHealthCheck` has no timestamps). Only clock-in and clock-out record times must come from `ITimeSource`; the server clock is allowed, and expected, everywhere else (logs, health, token expiry, audit `CreatedAt`). | The user caught it before step 9. Claude reviewed everything built on it and proposed three options; the user chose to enforce the rule by design and tests. Removed `BannedSymbols.txt`, the analyzer wiring and package, and the CI SQL-clock search, and fixed the stale comments in `Directory.Build.props`; revised D-031 and fixed D-035, D-036, D-037 and D-038; restated the rule (record times only, the server clock fine elsewhere) in `CLAUDE.md`, the rules, `code-review`, `complete-mvp`, `devil-advocate`, the README, `ARCHITECTURE.md` and `PROJECT.md`; added the milestone 3 and 4 enforcement items to the deferred table. Verified: clean build, all tests pass, and a search finds no remaining claim that the server clock is banned outside records. (Superseded: the type-and-test enforcement was later dropped for review only; see correction 2 and D-031.) |
| 2 | Steps 3, 5 and 7 left gaps that only the closing review (Opus) caught: the time limit doesn't cover reading the response body (#1); the revised D-031 claimed a type guarantee `TimeReading` didn't have, since its constructor was public (#2); the options check was looser than the resilience package's own rules (#4); verification 5 said an unregistered provider fails at startup (and, after #6, still said the breaker opens after 3 calls, re-run #2), but nothing built the time source at startup (#5); with one provider, two network blips could open the circuit breaker (#6); D-039 and P4 said health reads the breaker state (#9); `RawAnswer` was called "as received" though it is re-serialized (#10); `CLAUDE.md` and the README described the D-031 enforcement as already built (#8) | The user approved: #1 accepted as a known limitation (D-041); #2 first fixed with an `internal` constructor, which Claude checked only by planting server-clock code in the Api; the re-run review found it didn't hold inside Application, the assembly it was meant to protect. The user then revised D-031 to review only, and the `internal` constructor and the enforcement items were removed; #4 fixed with 2 new tests; #5 fixed (the Api builds `ITimeSource` at startup; test renamed); #6 fixed (`MinimumThroughput` 10, circuit test updated, trade-off in D-037); #8, #9 and #10 reworded. #3 and #7 deferred to milestone 3. Build clean, 57/57 tests pass |
| 3 | After fixing the failed close, Claude posted its own "Complete milestone (after the fixes)" table with "ready to merge" without running `/complete-milestone` or the review again. That read as a passed gate when nothing had re-checked the fixes | The user called it misleading and set the rule: a failed `/complete-milestone` is run again in full after the fixes; a pass with comments needs no re-run. The `code-review` agent (Opus) is running again, as part of a full re-run of the skill |
| 4 | `FailoverTimeSource` treated only a fixed list of exception types as provider failures, and `TimeNowClient` wrapped only JSON and type errors. A duplicate JSON key (`ArgumentException`), an unreadable charset or a resilience-pipeline rejection escaped `ITimeSource` as a caller error, so the next provider wasn't tried and `/health` stayed `Healthy` | Found by the third `code-review` run (Opus). With your approval: any fault while reading or parsing an answer becomes `TimeProviderAnswerException`, and every exception except the caller's cancellation is a provider failure. 3 new tests fail without the fix and pass with it. The minor findings were fixed too: D-037's outage arithmetic (hanging vs. erroring outages), D-038's consequences, D-039's "unknown" wording, the `zzz` comment, this plan's Status line and verification 9, and a superseded pointer on correction 1 |
