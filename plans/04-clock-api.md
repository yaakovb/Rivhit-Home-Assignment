# Plan Milestone 04: Clock in/out API

- **Milestone:** 4, "Clock in/out API" (`documentation/PROJECT.md`: endpoints, validation, double-click safety, concurrency safety)
- **Branch:** `milestone-4`, from `main` after milestone 3 was merged (`a22d8f3`)
- **Status:** steps 0–6 done; P1–P11 decided (2026-12-04). Step 7: the first `/complete-milestone` run failed on check 6 (plan bookkeeping); the re-run passed (2026-12-04, in a cloud session). **Done:** `milestone-4` merged into `main` with your approval (`1c879a9`)
- **Date:** 2026-12-04

## Goal

The brief's core feature, end to end on the server: an employee clocks in and out over HTTP, and every time comes from `ITimeSource` for the company's zone. After this milestone, `POST /api/shifts/clock-in`, `POST /api/shifts/clock-out` and `GET /api/shifts/current` work against the real database. A double click gets `409`, two devices racing can't open two shifts, a provider outage gets `503` and writes nothing, and every shift change is saved together with its audit entry.

Login and roles come in milestone 5. Until then the caller is identified by a stand-in that only exists in Development and tests (P1), behind the same abstraction milestone 5 fills from the token.

## Scope

**In scope**
- The three endpoints above (D-016: two explicit endpoints, one `current` query), plus `GET /api/shifts` for the caller's own shifts with their durations, paged (P8), which the UI needs in milestone 6.
- A clock service in Application: identify the employee, check they're active (P5), get the time from `ITimeSource` for the company's zone, then save the shift change and its audit entry atomically (deferred from milestone 3).
- Errors as `ProblemDetails`: `409` for a double clock or a lost race, `503` when the time source fails, `404`/`403` where they apply (backend standards).
- The forgotten clock-out flag (D-014, P4) on the shift responses.
- Tests: the last two required categories, `DoubleClock` and `Concurrency`; `Dst` for durations; `TimeSourceFailure` through the endpoint; `TenantIsolation` through the endpoint.
- Full-format rewrites of D-014, D-015 and D-016 (D-026).
- Every item deferred to milestone 4 (see "Items deferred to this milestone").

**Out of scope**
- Login, tokens, roles and the admin views (all shifts of the company, the list of forgotten clock-outs): milestone 5.
- The React UI: milestone 6.
- Serilog, rate limiting and a global exception handler: milestone 7.

## Items deferred to this milestone

| Item | Source | Where in this plan |
|------|--------|--------------------|
| `Idempotency-Key` vs `409` on a double click (ARCHITECTURE vs D-016) | Plan 00 | P2 |
| Full-format rewrite of D-014, D-015, D-016 (D-026) | Plan 00 | Step 0 |
| A forgotten clock-out can't be corrected; whether it needs a required test category | Plan 00 | P4, P6. No new required category: the overdue flag is covered by the `Endpoints` overdue test and the `ShiftViews` unit tests, and the correction is out of scope (D-015). Answered at the close (review finding #6) |
| Pin the SQL Server image to a CU tag in `docker-compose.yml` and the Testcontainers fixture | Plan 01 | Step 1 |
| Auth and the tenant are attached to the `MapGroup` (D-033) | Plan 01 | Step 3 (the group carries the caller requirement, P1) |
| Move the required test categories to `documentation/` (D-020) | Plan 02 | P7, step 6 |
| Clock-out whose provider time isn't after clock-in | Plan 02 | P3 |
| `Dst` for durations: a shift across a DST change has the right length | Plan 02 | Step 5 |
| Save a new shift and its audit entry atomically | Plan 03 | Step 2 |
| No test that a database lost after startup makes `/health` `Unhealthy` | Plan 03 | Step 1 |
| No test for the startup check that every tenant-owned entity has a filter | Plan 03 | Step 1 |
| The duplicate-email test accepts any `DbUpdateException` | Plan 03 | Step 1 |

**`/test` in milestone 4:** every required category must be present (`TenantIsolation`, `TimeSourceFailure`, `Dst`, `DoubleClock`, `Concurrency`). No exception any more.

## Decisions

P1 to P7 decided on 2026-12-04 (multiple-choice questions); P8 and P9 added the same day, when you asked about the history and `current` during step 0; P10 at the start of step 2, P11 in step 6. Each is recorded in full format with `/decision-document` in step 0, together with the rewrites of D-014, D-015 and D-016.

**P1. Who is calling, before there's a login. Decided: option 1, as recommended.**
1. **A stand-in authentication scheme for Development and tests only:** headers name the caller (`X-Company-Id` and `X-Employee-Id`, as claims), and a middleware sets `ITenantContext` from the company claim (changed in step 3, correction 3). It's registered only when the environment is Development or Testing, so it can't exist in production. Milestone 5 replaces it with JWT, and the endpoints don't change.
2. Swap milestones 4 and 5: build login first, then the clock endpoints on real tokens.
3. Build milestones 4 and 5 together.

*Recommendation: option 1.* The clock logic, its concurrency and its failure modes are the graded core, and option 1 gets them built and tested first without waiting on auth. The endpoints already require an authenticated caller, so milestone 5 only swaps the scheme. Options 2 and 3 put the riskier work later.
*Risk:* a header that names any employee is a hole if it ever ran in production. *Mitigation:* registered only for Development and Testing, and an integration test proves the header is ignored in Production.

**P2. A double click: `Idempotency-Key` or `409`** (plan 00; ARCHITECTURE mentions the key, D-016 says `409`). **Decided: option 1, as recommended.**
1. **No idempotency key. The second request gets `409` with the current state** ("already clocked in at 08:02"), and the UI refreshes. The database index makes it safe under races.
2. An `Idempotency-Key` header: a repeat with the same key replays the first response; keys kept 24 h in a table.

*Recommendation: option 1.* The two explicit endpoints already make a double click harmless: the second clock-in can't open a second shift, and it never turns into a clock-out (D-016). A replay store adds a table, a cleanup job and its own race to explain. Option 2 is a production-chapter item for flaky mobile networks.

**P3. The provider's clock-out time isn't after the clock-in** (plan 02, P3). **Decided: option 1, as recommended.** It can happen with skew between provider answers, or a clock-out within the same instant. *Extended at the close (review finding #1, your choice): a clock-in time not after the last clock-out gets the same `503`, so shifts never overlap.*
1. **Reject with `503` ("time source returned an inconsistent time, try again"), write nothing.** The check constraint stays as the last guard.
2. Reject with `409`.
3. Ask the provider once more, then reject.

*Recommendation: option 1.* It's a time-source problem, not a state conflict, and the employee's correct action is the same as for an outage: try again. Option 3 adds a second call for a case that should almost never happen with one provider.

**P4. When an open shift counts as a forgotten clock-out (D-014). Decided: option 1, as recommended.**
1. **Open longer than 12 hours.** The shift responses carry `isOverdue: true`, and milestone 5's admin view lists them. The threshold is a setting (`Shifts:OverdueAfter`), the same for every company.
2. 16 hours.
3. A setting per company.

*Recommendation: option 1.* Swiss law caps a working day well below that (with overtime, about 12.5 h of work), so 12 h of open shift almost certainly means a forgotten clock-out, while a long but real shift isn't flagged. A per-company setting is a production-chapter item.

**P5. A deactivated employee. Decided: option 2, neither** (your choice): a deactivated employee can't clock in or clock out (`403`). Extended during step 0: a deactivated employee gets `403` on every shift endpoint, reads included. An open shift stays open and is flagged for the admin (`isOverdue`).
1. **Can't clock in (`403`), but can still clock out an open shift**, so the shift is closed with a real time instead of staying open forever.
2. Can't do either.

*Recommendation: option 1.* An open shift closed by a real clock-out is payroll-accurate; one left open is a forgotten clock-out nobody can fix (D-015).

**P6. Correcting a forgotten clock-out (D-015; plan 00 asked to decide). Decided: out of scope for now, flagged** (your answer): the shift stays open and flagged; we revisit it when closing the MVP, and if there's time we build a correction API with an admin suite.
1. **Keep it out of scope:** the shift stays open and flagged (`isOverdue`); a correction API is a known limitation. The employee's next clock-in gets `409` until the open shift is closed by a clock-out.
2. A minimal admin endpoint: close a shift at a given time, with an audit entry (`Corrected`). Needs roles (milestone 5).

*Recommendation: option 1, and revisit option 2 in milestone 5 if time allows.* It needs the admin role, which doesn't exist yet. Note the effect: an employee who forgot yesterday's clock-out must clock out (closing yesterday's shift with today's time) before clocking in, which makes that shift wrong. That's the known limitation D-015 records; the flag makes it visible to the admin.

**P7. Where the required test categories live (D-020). Decided: option 1, as recommended.**
1. **`documentation/TESTING.md`**, the single list; the `test` skill, `code-review` and `complete-mvp` point to it instead of keeping copies.
2. Keep them in the `test` skill.

*Recommendation: option 1.* This milestone adds the last two categories, so the list is final, and today three files hold copies that drift (milestone 0's finding).

**P8. Limiting the shift history, `GET /api/shifts`. Decided: option 2, page and page size** (your choice).
1. A date range (`from`, `to` in the company's zone, default the current month, at most 62 days).
2. **`page` (from 1) and `pageSize` (default 50, at most 100), newest first, with the total count.**
3. A date range plus paging.
4. No limit.

*Recommendation was option 1*, because payroll is read by period. You chose option 2: a generic, bounded list. A per-period total is left to the admin reports.

**P9. What `GET /api/shifts/current` returns when the employee isn't clocked in. Decided: option 1, as recommended.**
1. **`200` with a state body:** `{ "isClockedIn": false, "shift": null }`; when clocked in, `isClockedIn: true` and the shift.
2. `204 No Content`.
3. `404 Not Found`.

*Recommendation: option 1.* "Not clocked in" is a normal state, not an error, and the button reads one shape either way.

**P10. Where the clock logic and its data access live** (asked at the start of step 2). **Decided: option 2** (your choice).
1. `ClockService` in Application with a small store interface implemented in Infrastructure.
2. **Application references EF Core and uses the database through an interface (`ITimeClockDbContext`) that `TimeClockDbContext` implements.**
3. `ClockService` in Infrastructure.

*Recommendation was option 1*, for unit tests of the rules with fakes. With option 2 the rules are tested against the real SQL Server instead, and the pure parts (the overdue flag, the audit JSON) by unit tests.

**P11. How a reviewer tries the clock API locally** (asked in step 6). **Decided: option 3** (your choice).
1. A Development-only seed: a demo company and employees created at startup when there are none.
2. A SQL insert script in the README.
3. **No local try yet:** the README lists the endpoints and points to the integration tests; trying by hand waits for login in milestone 5.

*Recommendation was option 1*, so a reviewer could call the endpoints with `curl`.

## Steps

Each step ends with a commit once its verification passes.

| # | Step | Output |
|---|------|--------|
| 0 | Record the decisions | Full-format entries for the agreed proposals and the rewrites of D-014, D-015 and D-016, with `/decision-document` |
| 1 | Milestone 1 and 3 carry-over | SQL Server image pinned to a CU tag in `docker-compose.yml` and the fixture; a `/health` test with the database taken offline after startup; a test for the missing-filter startup check; the duplicate-email test asserts error 2601 |
| 2 | Clock service | `ClockService` in Application: clock-in, clock-out, current shift, own shifts with durations. Shift and audit entry saved in one transaction; the audit `After` JSON carries the provider's raw answer (D-048); `AtUtc` from `TimeProvider` (D-045). Unit tests with a fake `ITimeSource` and `TimeProvider` where the logic allows |
| 3 | Caller identity and endpoints | The caller's claims (no `ICurrentEmployee` interface was needed: the endpoints read the employee claim); the stand-in scheme (P1) for Development and Testing; the `/api/shifts` group requiring an authenticated caller (D-033); the four endpoints; `ProblemDetails` for `400`, `403`, `404`, `409`, `503` |
| 4 | Endpoint tests: the happy path and failures | Integration tests through HTTP: clock in, current, clock out, history; `503` and nothing written when the time source fails; a deactivated employee gets `403` on every shift endpoint (P5); the stand-in header ignored in Production; `TenantIsolation` through the endpoints |
| 5 | Double clock, concurrency, DST | `DoubleClock`: a second clock-in or clock-out gets `409`. `Concurrency`: many parallel clock-ins for one employee give exactly one `201` and one open shift. `Dst`: a shift across the October and March changes in Zurich has its true length. P3 and P4 behaviour |
| 6 | Docs | `documentation/API.md` (each endpoint: auth, request, responses, examples; added at your request in the review); `documentation/TESTING.md` (P7) and the three files pointing to it; `ARCHITECTURE.md` (the clock flow as built, P2's resolution); README (status, the endpoints and why they can't be tried by hand yet, P11); `DATA.md` (the audit JSON); `CLAUDE.md`. **You review before the commit** |
| 7 | Close the milestone | `/complete-milestone` passes, then `milestone-4` is merged into `main` after your approval |

## Verification

Performance tests are out of scope (D-001).

| # | What is checked | How | Why this method |
|---|-----------------|-----|-----------------|
| 0 | Every agreed decision and the three rewrites are in full format | **Agent test:** nine fields each. **Manual review:** you approve the entries | Decisions are yours **Result (2026-12-04): passed.** `/decision-document` rewrote D-014, D-015 and D-016 in full (brief entries removed), revised D-020 (P7), and added D-050 (P1), D-051 (P3), D-052 (P5), D-053 (P8) and D-054 (P9); P2, P4 and P6 are folded into D-016, D-014 and D-015. A script checked the nine fields on all ten. The consistency check found six stale statements (the `Idempotency-Key` step, the undecided threshold, the unspecified rejection, the deactivated employee, "idempotency" in milestone 4's description, the open question), fixed with your approval. You extended P5 to every shift endpoint. `.claude/handover.md` deleted at your request |
| 1 | Each carry-over item is done | **Integration tests** (the offline database, error 2601); **unit test** (the filter check); **agent review** of the pinned image in both places | Each is a small, testable behaviour **Result (2026-12-04): passed.** The SQL Server image is pinned to `2022-CU28-ubuntu-22.04` in `docker-compose.yml` and `SqlServerFixture` (the same image id `2022-latest` pointed to, so no behaviour change); the local container was recreated on it and is healthy. New integration test: a database taken offline after startup makes `/health` return `503 Unhealthy`. The filter guard moved to `TimeClockDbContext.RequireTenantFilters` (public, so the unit tests can call it; see correction 2) with 3 unit tests: refused without a filter, accepted with one, not required for an entity that isn't tenant-owned. The duplicate-email test asserts SQL error 2601. Build clean, full suite 95/95 |
| 2 | The service makes the right decisions and saves atomically | **Unit tests** for the rules; **integration test:** a failure after the shift insert leaves neither the shift nor the audit entry | Atomicity only exists in a real database **Result (2026-12-04): passed.** With P10 (D-055), Application references EF Core and `TimeClockDbContext` implements `ITimeClockDbContext`. `ClockService` (clock-in, clock-out, current, paged history) asks the provider before any transaction, saves a clock-in and its audit entry in one transaction (two saves, since the entry needs the shift id) and a clock-out in one save; a lost race at the unique index or on `rowversion` is detected by re-reading the open shift, without SQL Server types. `TimeProvider` (registered as `TimeProvider.System`) gives `AtUtc` and the overdue flag; `Shifts:OverdueAfter` (12 h) is validated at startup. 4 unit tests (`ShiftViews`: the overdue threshold, a closed shift never overdue, the raw answer embedded as JSON in `After`, no answer in `Before`) and 16 integration tests (`Clock`, with `TimeSourceFailure` and `TenantIsolation` cases): clock in and out with their audit entries, `current`, a second clock-in asks no provider, outage and non-after time write nothing (D-051), a deactivated employee refused everywhere (D-052), another company's employee unknown, paging and invalid paging, and a failure on the audit save leaves neither row. Checked that the atomicity test bites: with the transaction removed it failed. Full suite 115/115 |
| 3 | The endpoints exist, require a caller, and map errors to the right status | **Integration tests:** no caller → `401`; each error → its `ProblemDetails` status | The contract the UI and milestone 5 build on **Result (2026-12-04): passed.** `StandInAuthenticationHandler` (Development and Testing only) turns the two headers into `company_id` and `employee_id` claims; elsewhere `NoLoginYetAuthenticationHandler` authenticates nobody. `UseTenantFromCaller` sets the tenant from the company claim. `/api/shifts` group with `RequireAuthorization()`: `POST clock-in` (`201`), `POST clock-out`, `GET current`, `GET /` (`page`, `pageSize`). `AddProblemDetails` and `UseStatusCodePages`, so auth refusals have a body too; a `409` carries the current state in `state`. 14 integration tests (`Endpoints`): no caller on each of the four endpoints, malformed headers and an employee outside the named company are `401` problems, double clock-in and clock-out without a shift are `409` with the state, an outage is `503`, invalid paging is `400`. No `404` arose: every endpoint acts on the caller's own data. Full suite 129/129 |
| 4 | The feature works end to end, fails safely, and can't cross tenants | **Integration tests** against a real SQL Server with a stub time source | The brief's core; only a real database proves it **Result (2026-12-04): passed.** 12 HTTP tests (`Endpoints`, with `TimeSourceFailure` and `TenantIsolation` cases): clock in (`201`, `Location`), current, clock out with the duration, then the history (paged, defaults page 1 of 50); an open shift past 12 h is `isOverdue`; an outage on clock-in is `503` with nothing written, on clock-out `503` with the shift still open, and a non-after provider time `503` with the shift open; a deactivated employee gets `403` on all four endpoints; one company's clocking and history never show in another's, and another company's employee under Acme's company id is `401`. The Production test seeds a real employee and checks the same headers give `200` in Testing and `401` in Production; checked that it bites by registering the stand-in in Production (it failed), after a first version didn't (correction 4). Full suite 141/141 |
| 5 | The brief's hard edges hold | **Integration tests:** `DoubleClock`, `Concurrency` (parallel requests on a real SQL Server), `Dst` durations | Races and DST can't be proven by reading code **Result (2026-12-04): passed.** `DoubleClock` (3): a second clock-in gets `409` with one open shift and one audit entry, a second clock-out gets `409` and closes the shift once, and a double clock-in never becomes a clock-out. `Concurrency` (2): 10 parallel clock-ins give exactly one `201`, nine `409` and one open shift with one audit entry; 10 parallel clock-outs give one `200` and nine `409`, with one clock-out entry. Stable over 5 runs; with the race handling switched off both failed, so the races really happen. `Dst` (3): 22:00 to 06:00 in Zurich is 9 h across the October 2026 change and 7 h across the March 2027 change (8 h on the wall clock), and 8 h on an ordinary night. P3 (`503` on a non-after time) and P4 (`isOverdue` after 12 h) are covered in steps 2 and 4. All five required categories present. Full suite 149/149 |
| 6 | The docs describe what was built | **Agent review**, then **your review** before the commit | The docs are graded **Result (2026-12-04): agent review passed; your review handed to `code-review` at the close (your call).** New `documentation/API.md` (each endpoint, examples from captured real responses, correction 5) and `documentation/TESTING.md` (strategy, running, the required and other categories); the `test` skill, `code-review`, `complete-mvp` and the AI guide point to it (D-020). `ARCHITECTURE.md`: the clock flow as built, errors, history, the stand-in auth; status "built through milestone 4". `DATA.md`: the audit JSON. README and `CLAUDE.md`: status, API and testing links, categories. P11 / D-056 (no local try until login). A search found no stale statement |
| 7 | The milestone is complete | `/complete-milestone`, including `code-review` on the model you choose | The standard gate. **Result (2026-12-04):** the first run **failed** on check 6; its 9 findings were handled with your choices (`3b2b5e0`, `c14a521`, `0ffe0a8`). **The re-run passed** all 7 checks. `/test` took its evidence from CI on `728af18`, your choice, because the cloud session has no .NET or Docker: build 0 warnings, 157/157 passed, 0 skipped, all five required categories present. `code-review` (Opus, your choice) confirmed the earlier fixes hold and found no important issues, 2 minor and 3 nits. Per your choices, #1 became a D-051 limitation, #1's drift warning, #2, #3 and #4 moved to milestone 7 (deferred table), and #5's handover file was deleted (`c1893a7`) |

## Risks

- **The stand-in header (P1) is a security hole if it ever reaches production.** *Mitigation:* registered only in Development and Testing; a test proves Production ignores it; milestone 5 removes it.
- **Concurrency tests can be flaky.** *Mitigation:* they assert outcomes (exactly one open shift, the rest `409`), never timing; each test uses its own employee.
- **The provider's time is fetched before the transaction**, so a slow provider doesn't hold locks. The open-shift check runs before the transaction, so the filtered unique index is the guard inside it: a racing clock-in that passed the check loses there and gets `409`.
- **Time.** About 1.5 days remain for milestones 4–8. *Mitigation:* no admin endpoints here; one service, four endpoints.

## Done criteria

- [x] Every proposal is decided.
- [x] Each agreed decision, and the rewrites of D-014, D-015 and D-016, are in `DECISIONS.md` in full format, and you approved them.
- [x] Every item deferred to milestone 4 is done or re-deferred with a reason.
- [x] Clock in, clock out, current and history work over HTTP against a real SQL Server, with times only from `ITimeSource`.
- [x] All five required categories are present and pass, locally and in CI.
- [x] Each verification above has passed, or is recorded as deferred with a reason.
- [x] `/complete-milestone` passes, and `milestone-4` is merged into `main` after your approval.

## Deferred to later milestones

| Finding | Moves to | What to do there |
|---------|----------|------------------|
| Correcting a forgotten clock-out: a correction API with an admin suite (P6, D-015) | Milestone 8, when closing the MVP | Revisit then; build it if time allows, otherwise it stays a known limitation |
| `Idempotency-Key` replay for flaky networks (P2) | Milestone 8, production chapter | Not needed while a double click gets `409` |
| A forgotten-clock-out threshold per company (P4) | Milestone 8, production chapter | One global setting for now |
| A provider time far ahead, stored as a clock-out, blocks the employee's next clock-ins with `503` (close re-run #1, D-051) | Milestone 7, Hardening | Recorded as a D-051 limitation. Optionally log a warning when a provider time drifts far from the server clock (not a record time, so `TimeProvider` is fine) |
| HTTPS isn't enforced (no `UseHttpsRedirection` or HSTS), and CORS isn't set up; no plan tracked either (close re-run #2, `security-standards`) | Milestone 7, Hardening | Enforce HTTPS and add a strict CORS allow-list for the UI's origin, as `security-standards` requires. Bearer tokens arrive in milestone 5 and the UI in milestone 6, so check both are in place before the MVP is called done |
| After losing a clock-out race, the `409` body says "not clocked in" even when another device opened a new shift meanwhile (close re-run #3, `ClockService.cs:151`) | Milestone 7, Hardening | Re-read the open shift for the body, so it shows the current state that `API.md` and D-054 promise. Harmless until then: the UI refreshes from `current` (D-016) |
| `durationSeconds` is truncated to whole seconds while the instants carry microseconds (close re-run #4, `ShiftViews.cs:70`) | Milestone 7, Hardening | Document the truncation in `API.md`, or state that reports compute durations from the instants |
| Every item deferred to milestones 5–8 by plans 00 to 03 | As listed there | Unchanged by this plan |

## Claude corrections

| # | What Claude got wrong | How it was caught and fixed |
|---|----------------------|-----------------------------|
| 1 | Step 0: D-054's edge case said a deactivated employee could still read `current` "so the UI can show why", a rule you hadn't decided (P5 covered only clock-in and clock-out) | Claude flagged it before committing and asked; you decided a deactivated employee gets `403` on every shift endpoint. D-052, D-054 and P5 were updated |
| 2 | Step 1: made the filter guard `internal` and added `InternalsVisibleTo` for the unit tests, although D-031 records that the code has no `InternalsVisibleTo` | Claude caught it re-reading D-031 before step 2. The guard is now `public` and `InternalsVisibleTo` is removed |
| 3 | D-050 (step 0) had a single `X-Employee-Id` header and the scheme "looking the employee up". With the tenant filters on and no tenant yet, that lookup would need `IgnoreQueryFilters()`, which the backend standards forbid | Caught when building step 3. The stand-in now takes `X-Company-Id` and `X-Employee-Id`, the same two claims a token will carry; an employee outside the named company gets `401` from the service. D-050 and P1 updated |
| 4 | Step 4: the first "headers ignored in Production" test used made-up ids on an empty database, so it got `401` (unknown employee) even with the stand-in registered in Production: it couldn't fail | Caught by the bite check (registering the stand-in in Production on purpose). The test now seeds a real employee and has a Testing control that returns `200` |
| 5 | Step 6: the docs step had no reference for the endpoints; the flow was only described in `ARCHITECTURE.md` | You caught it in the review. `documentation/API.md` documents each endpoint (auth, request, every status, examples), with the JSON taken from real responses captured by a temporary test, not written by hand |
| 6 | Step 2/3: `page` was only checked for `< 1`, so `(page - 1) * pageSize` could overflow and a huge `page` gave an unhandled `500` | Found by `code-review` at the close (finding #2). `page` is capped at `ClockService.MaxPage` (`int.MaxValue / 100`), with a `400` from the endpoint; tests for `page=2147483647` and one past the cap |
| 7 | Step 2: after losing a clock-out race, the service re-read "any open shift" of the employee instead of the shift it tried to close, so a clock-in from a third device in between turned a `409` into a `500` | Found by `code-review` (finding #3). It now re-reads the shift by id. A `Concurrency` test stages the race with an interceptor (B clocks out and C clocks in before A saves); it fails on the old code and passes on the fix |
| 8 | The plan was left stale while the work moved on: the Status line still said "step 0 next", done criteria 3–5 were unticked, the Risks section described the open-shift check as inside the transaction, step 6 still promised a README "try it" section that P11 reversed, plan 00's category question was unanswered, and `API.md` said the provider "isn't asked" on every clock-in `409` (only on the pre-check path). Verification 6 had claimed no stale statement | The first `/complete-milestone` run failed check 6, and `code-review` listed the rest (findings #5–#9). All fixed before the re-run |
