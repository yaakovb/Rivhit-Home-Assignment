# Plan Milestone 06: Frontend

- **Milestone:** 6, "Frontend" (`documentation/PROJECT.md`: a minimal React UI over the API)
- **Branch:** `milestone-6`, from `main` after milestone 5 was merged (`df82147`)
- **Status:** P1–P6 decided by you (2026-12-05; P3 revised after your review of the draft, P6 added at your request after step 6). Steps 0–6 done and recorded below. Step 7: `/complete-milestone` failed once on the unticked done criteria and passed on the second run (no important finding); merged after your approval
- **Date:** 2026-12-05

## Goal

A simple React UI over the API, so the product can be used without `curl`. An employee logs in and sees **one button** that reads "Clock in" or "Clock out" from `GET /api/shifts/current` (D-016), and their own shifts, every time shown in the **company's** zone (D-018). A company admin also sees the forgotten clock-outs and the employees, and clicks an employee to open a window with that employee's shifts and total time for a month, picked from a drop-down of the months they have worked (P3, P5). The backend owns every rule; the UI only shows what the API answers and never sends a time of its own (the time rule).

The brief puts the focus on the backend, so the UI stays small: few screens, few libraries, and tests on the behaviour that touches the brief's risks (no client time, `409` refresh, `503` message, the company's zone).

## Scope

**In scope**
- A `web/` app (P1) that a reviewer can start next to the API with one command (P2).
- Login with email and password; the token kept in memory only (D-060); a `401` returns to the login screen.
- The employee view: the single clock button, the current shift, the history (paged, D-053).
- The admin view (P3): the overdue list and the employees (list, create, deactivate); clicking an employee opens a window with their shifts and total time for the chosen month (P5). The correction stays API-only.
- One new API endpoint for that window (P5): an employee's shifts and total for one month, and the months to choose from, computed in the company's zone on the server.
- Frontend tests and the `web/` build and tests in CI (P4).
- Every item deferred to milestone 6 (see "Items deferred to this milestone").

**Out of scope**
- HTTPS enforcement, CORS for a deployed origin, rate limiting: milestone 7 (already deferred there).
- Production hosting of the UI (a CDN, or the API serving the built files): production chapter, milestone 8.
- End-to-end browser tests (Playwright), visual polish, accessibility audits, translations.
- Other new API endpoints. The one above is your decision (P5); any other would be a decision for you too, not a silent change.
- A screen with the company's shifts: you judged it of no value (P3 revised). `GET /api/admin/shifts` stays in the API.

## Items deferred to this milestone

| Item | Source | Where in this plan |
|------|--------|--------------------|
| The `web/` build and tests in the CI workflow | Plan 01 | P4, step 1 |
| Rewrite D-018 (display time zone from the company) in the full format | Plan 00 (D-026) | Step 0 |
| The UI must resolve the DST-ambiguous local hour to UTC for a correction | Plan 05 (review note on D-065) | **Re-deferred** with the correction form (P3 option 1): no screen in this milestone turns a local time into an instant. Moves to milestone 8 (see the table below) |

## Decisions

Proposed and decided on 2026-12-05 (multiple-choice questions), each as recommended. Each is recorded in full format with `/decision-document` in step 0: P1 is D-066, P2 D-067, P3 D-068, P4 D-070 and P5 D-069 (the month endpoint follows the admin screens it serves). P6, added after step 6, is D-071.

**P1. The frontend stack. Decided: option 1, as recommended.**
1. **Vite + React + TypeScript, few libraries:** React only at runtime (no router, no state or data-fetching library, no component kit), plain CSS, `fetch` behind one small API client.
2. The same, with React Router and TanStack Query.
3. Vite + React in plain JavaScript.
4. Next.js.

*Recommendation: option 1.* `ARCHITECTURE.md` already names Vite. TypeScript catches API-shape mistakes at build time, cheaply. Five or six screens don't need a router or a cache: a role-based view switch and `useState` are easy to read and to change live in the interview. Next.js brings server rendering this app doesn't use.
*What we give up:* URLs per screen (a reload goes back to the login anyway, D-060) and request caching.

**P2. How the UI reaches the API. Decided: option 1, as recommended.**
1. **The Vite dev server proxies `/api` to the API** (`http://localhost:5168`): same origin in the browser, no CORS, two terminals (`dotnet run`, `npm run dev`).
2. CORS on the API for the dev server's origin.
3. The API serves the built UI from `wwwroot` (one process, after `npm run build`).

*Recommendation: option 1.* No backend change, and CORS stays where milestone 7 already planned it, with the strict allow-list `security-standards` asks for. Option 3 is the production-like shape; it belongs to the hosting question in the production chapter.

**P3. The admin screens. Decided: option 1, then revised by you after the draft:** no company-shifts screen ("it doesn't have any value"); instead the overdue list, the employees, and a window per employee with their shifts and total time for a month chosen from a drop-down (P5). The correction stays API-only.
1. **The overdue list, the company's shifts and the employees (list, create, deactivate); the correction stays API-only** (documented with `curl`).
2. Option 1 plus the correction form: the admin enters the end of the shift as a local time in the company's zone, and the UI converts it to UTC, asking which one is meant on the DST fall-back hour and refusing a time that doesn't exist on the spring-forward night.
3. Only the overdue list and the employees.

*Recommendation: option 1.* The correction is the one place the UI would have to turn a local wall time into an instant, the exact DST trap the brief warns about, and the browser has no built-in zone-to-UTC conversion (it needs a library or a careful helper, plus tests for both DST nights). The API path already shows the correction end to end; the form goes to milestone 8.
*What we give up:* an admin can't fix a forgotten clock-out without `curl`. The overdue list says how.

**P4. Frontend tests and CI. Decided: option 1, as recommended.**
1. **Vitest and React Testing Library on the behaviour that matters,** with `fetch` stubbed: the clock button sends no body and no time; a `409` refreshes the state; a `503` shows "try again"; times show in the company's zone, not the browser's (tests run with a different `TZ`); a `401` returns to login; admin screens aren't shown to an `Employee` (display only, the server decides). CI gets a `web` job: install, type-check, test, build.
2. Option 1 plus Playwright end-to-end against the real API.
3. No frontend tests; CI only builds `web/`.

*Recommendation: option 1.* It proves the frontend rules that touch the brief (no client time, the company's zone, `409` and `503`) in seconds. The backend's integration tests already prove the API end to end; Playwright would need the API, SQL Server and a browser in CI, for little the integration tests don't already prove.

**P5. The employee's month: shifts and total time (added with the revised P3). Decided by you, each as recommended.**
- **Where it's computed:** 1. **a new endpoint,** `GET /api/admin/employees/{id}/shifts?month=YYYY-MM`, returning the month's shifts, the total in seconds, the employee's name and the months to choose from; 2. the UI pages through `GET /api/admin/shifts?employeeId=` and groups by month in the browser. *Decided: 1.* Payroll math and zone bucketing belong on the server, tested against SQL Server; the frontend standards forbid computing them in the browser.
- **Which month a shift belongs to:** 1. **the month of its clock-in, in the company's zone;** 2. split at local midnight between months. *Decided: 1.* One shift, one month, easy to explain and check; a night shift on the last evening counts fully in that month.
- **Which months the drop-down offers:** 1. **from the month of the employee's first shift to the current month** (company zone; only the current month if they have none); 2. a new hire date on `Employee` (a migration). *Decided: 1.* No schema change; a deactivated employee keeps their months.
- **Defaults Claude proposes with it (say if you disagree):** an open shift is listed but not counted in the total (it has no duration yet); the total is the sum of the closed shifts' `durationSeconds` (UTC instants, so DST can't distort it, D-017); the month is a `YYYY-MM` query parameter, defaulting to the current month; a month outside the range or malformed is `400`; another company's employee is `404` (tenant filter); the list isn't paged (one employee's month is a few dozen shifts at most).

**P6. Reactivating an employee (added after step 6, at your request while trying the UI).** A Reactivate button for a deactivated employee, with `POST /api/admin/employees/{id}/reactivate` behind it: same role and password, `404` for another company's employee, no confirmation. Recorded as D-071. At the same request, the employee's own history shows durations to the second.

## Steps

| # | Step | What |
|---|------|------|
| 0 | Record the decisions | Full-format entries for the agreed proposals with `/decision-document`; D-018 rewritten in full |
| 1 | Scaffold `web/` | Vite + React + TypeScript (P1), the dev proxy (P2), Vitest (P4), strict TypeScript, a linter (Oxlint, see the result in row 1); the CI `web` job; `.gitignore` for `node_modules` and `dist` |
| 2 | API client and login | A typed client over `fetch` (JSON, `ProblemDetails`), the token in memory (D-060), the login screen, `GET /api/me` for the role and the zone, `401` back to login, logout |
| 3 | The employee view | The single clock button from `current` (D-016), `409` refresh, `503` message; the history with paging; times in the company's zone with `Intl.DateTimeFormat` (D-018), durations from the API's `durationSeconds` |
| 4a | The month endpoint | `GET /api/admin/employees/{id}/shifts?month=` in `AdminService` (P5): months and bucketing in the company's zone, total of closed shifts; `API.md` with it |
| 4 | The admin view | P3's screens: overdue, employees (list, create with the initial password, deactivate, the `409` messages), and the employee window with the month drop-down and the total (P5) |
| 4b | Reactivate, and seconds | Your request after step 6 (P6, D-071): the reactivate endpoint and its button; seconds in the employee's history |
| 5 | The correction form | **Not in this milestone** (P3 option 1); the overdue screen says the correction is made through the API, as the README shows |
| 6 | Docs | README (run the UI, try it in the browser), `ARCHITECTURE.md` (the UI as built), `TESTING.md` (the frontend tests), `frontend-standards` if a rule changed, `CLAUDE.md` (status, commands) |
| 7 | Close | `/complete-milestone`, including `code-review` on the model you choose, and CI green on the last commit |

## Verification

Performance tests are out of scope (D-001). Every check is run by an agent; you review only your own judgments (the decisions, the agent model, the merge, and how the UI looks).

| # | What is checked | How | Why this method |
|---|-----------------|-----|-----------------|
| 0 | Every agreed decision is in full format | **Agent test:** the nine fields, in order, for each new entry and D-018. **Manual review:** you approve the entries | Decisions are yours. **Result (2026-12-05): agent test passed.** A script checked the nine fields, in order, in D-018 (rewritten in full between D-017 and D-019, its one-liner removed from "Recorded briefly") and in D-066 to D-070; each id appears once, and a byte scan finds no control characters. P3's revision and P5's proposed defaults are written into D-068 and D-069. **Your review of the entries: approved (2026-12-05).** |
| 1 | `web/` builds and tests run, locally and in CI | **Agent test:** `npm ci`, `npm run typecheck`, `npm test`, `npm run build` locally; the CI `web` job green on the push | The scaffold is only useful if every later step can be checked. **Result (2026-12-05): passed, locally and in CI (both jobs green).** `web/` from `create-vite` 9.4 (`react-ts`): React 19.3, Vite 8.4, TypeScript 7.0, with `strict` and `noUncheckedIndexedAccess`; the template's demo files removed. Vitest 5.1 in jsdom with React Testing Library and `jest-dom`; one smoke test (the title renders). `vite.config.ts` proxies `/api` to `http://localhost:5168` (D-067; `TIMECLOCK_API` overrides it). `engines` pins Node 24, the same major as CI. The root `.gitignore` already covered `node_modules` and `dist`, so the template's own `.gitignore` was dropped. CI gets a separate `web` job (Node 24, `npm ci`, type-check, lint, test, build). Locally: `npm ci`, `typecheck`, `lint`, `test` (1/1) and `build` all pass. **Drift:** the plan said ESLint; Vite's template now ships Oxlint instead, so the scaffold keeps Oxlint (with the React hooks rules, warnings fail the run) rather than adding a second linter; D-066 says so. |
| 2 | Login works and the token never leaves memory | **Unit tests (Vitest):** login stores the token in memory and sends it as `Authorization: Bearer`; a `401` returns to login; a search finds no `localStorage` or `sessionStorage` in `web/src`. **Agent test:** through the dev proxy, the seeded admin and employee log in | D-060 and the security rules are checked by code, not by looking. **Result (2026-12-05): passed.** `web/src/api/client.ts`: one typed client over `fetch`, relative `/api` paths, `Authorization: Bearer` when a token is held, `ProblemDetails` turned into an `ApiError` with the problem's detail or first validation message; a `401` to a request that carried a token ends the session, a failed login (no token) doesn't; a network failure, or a `5xx` without a problem body (the dev proxy's `502 text/plain` when the API is down, checked by hand), becomes "the server can't be reached", while the API's own `503` problem stays a `503`. The token is held in the session's React state and a holder inside the client, never in browser storage; a reload means logging in again (D-060). The login screen shows the API's message on failure; after login, `GET /api/me` gives the name, company, role and zone; log out clears the session. 16 unit tests (11 client, 5 login and session, replacing the step 1 smoke test): the bearer header, the login's JSON body, problem and validation messages, `401` with and without a token, unreachable and proxy errors, `503`, login and both roles, a wrong password, nothing in `localStorage` or `sessionStorage`, log out. **Bite check:** with the token written to `localStorage`, the storage test failed. A search of `web/src` finds `localStorage` and `sessionStorage` only in a comment. **Agent test:** the API (Development) and Vite running locally; through the proxy on port 5173 the seeded employee and admin logged in and `GET /api/me` returned their role and `Europe/Zurich`; a wrong password and no token got `401`. **Drift:** that a `401` returns the screen to the login is proven at the client (`onUnauthorized`) here; the screen-level test comes in step 3, the first screen that calls the API after login |
| 3 | The clock button follows the rules | **Unit tests:** clock-in and clock-out requests carry no body and no time (a search also finds no `Date.now()` or `new Date()` sent to the API); `409` refreshes the state; `503` shows "try again"; times show in the company's zone with the process `TZ` set elsewhere. **Bite check:** format with the browser's zone, and the zone test fails | The brief's hard constraint and D-018 are the UI's only real risks. **Result (2026-12-05): passed.** `EmployeeView`: one button from `GET /api/shifts/current` (D-016) that calls the endpoint matching what it showed, disabled while a request runs; clock-in and clock-out are posted with no body, so no time and no `Content-Type`. A `409` shows the state from the problem's `state` (or reads `current` again) and a notice, never the other action; a `503` shows the API's message and "Nothing was recorded; please try again", with no local time. The open shift's clock-in and the overdue warning; the history, 10 per page with Previous and Next. `format.ts`: one formatter, `Intl.DateTimeFormat` with the company's `timeZone` and its name or offset (CET or CEST, or GMT+1 or GMT+2 by locale, so the doubled October hour reads differently), in the browser's locale; durations from the API's `durationSeconds`. `vite.config.ts` sets the test process's zone to `Pacific/Kiritimati` (UTC+14), and a test asserts it. 20 new unit tests, 36 in all: the formatter (winter CET, summer CEST, the two 02:30s of the autumn night, another company zone, durations), the button (no body on either action, the clock-in time in Zurich not the process zone, `409` with and without a state and a single POST, `503`, overdue), the history (zone and duration, a corrected clock-out marked, paging), and at the screen level a `401` from `current` returns to the login with a notice (closing step 2's drift). **Bite checks:** formatting in the browser's zone failed 6 tests; a clock-in sending `{ at: Date.now() }` failed the no-body test. A search of `web/src` (tests excluded) finds no `Date.now()` or `performance.now()`, and `new Date` only where an API time is parsed for display |
| 4a | The month endpoint counts the right shifts in the right month | **Integration tests (real SQL Server):** a shift clocked in at 00:30 local on the 1st counts in the new month although its UTC instant is still in the previous month, and one clocked in at 23:30 local on the last day counts in the old month; a month with a DST change totals the true UTC durations; an open shift is listed but not in the total; the months run from the first shift's month to now; another company's employee is `404` (`TenantIsolation`); an `Employee` caller is `403`; a bad `month` is `400`. **Bite check:** bucket by the UTC month instead of the company's, and the midnight test fails | Month bucketing in a zone is exactly where payroll goes wrong silently. **Result (2026-12-05): passed.** `GET /api/admin/employees/{id}/shifts?month=YYYY-MM` (`AdminService.GetEmployeeMonthAsync`, behind `CompanyAdmin`): the month's local start and the next month's, in the company's zone, become UTC bounds, and the shifts whose clock-in lies between them are returned oldest first; `totalSeconds` adds the closed shifts' durations, `openShifts` counts the open ones; `months` runs newest first from the first shift's month to the current month (the server clock in the company's zone, a range check, not a record time). A malformed month is a validation `400` naming `month`; a month outside the range is `400 Month out of range` (new `AdminOutcome.MonthOutOfRange`); another company's employee is `404` through the tenant filter. The month start handles a zone whose clocks jump at midnight (first valid minute, or the first of a doubled midnight); Zurich's never does. **Drift:** the response also carries `isActive` and `openShifts`, for the window; P5 didn't name them. 14 integration tests (new `EmployeeMonthTests`, `Endpoints`; one `Dst`, one `TenantIsolation`, one `Auth`), plus the endpoint in the admin `403`/`401` theories (2 more): 00:30 on 1 November in Zurich (still 31 October in UTC) and 23:30 on 30 November (ending in December) both count in November; the October month across the DST night totals 7 real hours for 6 on the wall clock; an open December shift is listed with a total of 0; the months run from October 2026 to the current month, newest first, and no `month` means the current one; an employee with no shifts gets only the current month; a deactivated employee keeps their months; five malformed months and two out of range (before the first shift, next month) are `400`; another company's employee and an unknown id are `404`; an `Employee` gets `403` even for their own month. The server clock stays at the real time (the bearer handler checks token times against it), so the current month is the real one, computed in the test as the server does. **Bite check:** with the month bounds taken as UTC midnights, 3 tests failed, the midnight test among them. `API.md` (the endpoint) and `TESTING.md` (`Dst`, `Endpoints`) updated with the code. Full suite 250/250 |
| 4 | Admin screens show the API's answers and hide nothing that matters | **Unit tests:** an `Employee` sees no admin screen; create shows the `409` message; deactivate shows the last-admin `409`; the employee window shows the API's total and loads the month picked from the drop-down. **Agent test:** the seeded admin sees the overdue list and the employees through the proxy | Hiding a screen isn't authorization; the server's `403` tests (milestone 5) are the real check. **Result (2026-12-05): passed.** `web/src/admin`: `AdminView`, shown only when `GET /api/me` says `CompanyAdmin`; `OverdueList` (each forgotten clock-out with its clock-in in the company's zone, and how to close one through the API, since the correction stays API-only, D-068); `Employees` (the list; create with name, email, role and an initial password, showing the API's `400` and `409` messages; deactivate after a browser confirmation, showing the last-admin `409`); `EmployeeMonthWindow`, opened by clicking a name: the month drop-down holds the API's `months`, a choice loads that month, and the total, the open-shift note and the shifts are the API's (D-069), with times in the company's zone. 12 new unit tests, 48 in all: the overdue list in Zurich time and its empty state; the list; create posts the form as JSON and reloads; the email `409`; deactivate after confirming, nothing sent when not confirmed, the last-admin `409`; the window opens on the current month with the API's total and open-shift note, the drop-down offers exactly the API's months and loads the one picked, and it closes; at the app level an admin sees both admin sections and an `Employee` sees neither and calls no admin endpoint. **Bite check:** with the admin screens shown to every role, the `Employee` test failed. **Agent test:** API and Vite running locally; through the proxy the seeded admin got the overdue list (empty), the two employees and Ben's December month (his one shift, the total, only the current month offered); a malformed month got `400`, and the seeded employee `403` |
| 4b | Reactivation works only within the company, and the history shows seconds | **Unit tests:** `Employee.Reactivate`; the button shows only for a deactivated employee and sends one request; durations with seconds. **Integration tests:** a reactivated employee logs in and clocks again; another company's employee is `404` and stays deactivated (`TenantIsolation`); an `Employee` gets `403`. **Bite check:** look the employee up without the tenant filter, and the `404` test fails | A new admin endpoint is a new way across tenants. **Result (2026-12-05): passed.** `Employee.Reactivate`, `AdminService.ReactivateEmployeeAsync` (through the tenant filter, idempotent), `POST /api/admin/employees/{id}/reactivate`. 1 unit test and 4 integration tests (the reactivated employee's login fails before and works after, `current` answers, twice is fine; another company's deactivated employee `404` and still refused; the endpoint added to the admin `403`/`401` theories). In the UI, a deactivated employee's row shows Reactivate instead of Deactivate, with no confirmation, and the history shows `8 h 00 min 05 s`; the admin's month keeps hours and minutes. 5 new frontend tests, 53 in all. **Bite check:** with the lookup ignoring the tenant filter, the `404` test failed. The API was running locally (yours), so the .NET build and tests ran into a separate artifacts folder. `API.md`, `ARCHITECTURE.md`, README and D-071 updated with the code. Full suite 255/255 |
| 5 | The correction form | Not applicable (P3 option 1) | — |
| 6 | The docs describe what was built | **Agent review** of every changed doc against the code, then `code-review` at the close. **Manual test:** you open the UI and try it | The docs are graded; how the UI looks is your judgment. **Result (2026-12-05): agent review passed; your manual test done** (trying the UI led to P6 and the seconds). Each doc was read against the code: README (status; Node 24 in the prerequisites; "Run the UI" as step 4 of running locally, with the proxy and the in-memory token; a browser walk-through for the employee and the admin in "Try it"; the month endpoint in the admin `curl` list; the frontend tests; the CI `web` job; `web` in the layout), `ARCHITECTURE.md` (status through milestone 6, a new "The UI" section: stack, proxy, client, session, screens, formatter), `TESTING.md` (the frontend tests and how they run, the plan 06 bite checks), `CLAUDE.md` (status, Node 24, the UI's run and test commands) and `API.md` (the month endpoint, written in step 4a). `frontend-standards` needed no change: every rule in it holds as built. `PROJECT.md`'s deliverables checklist is ticked in milestone 8, with the others |
| 7 | The milestone is complete | `/complete-milestone`, including `code-review` on the model you choose, and CI green on the last commit | The standard gate |

## Risks

- **Showing times in the wrong zone.** `new Date(...).toLocaleString()` silently uses the browser's zone. *Mitigation:* one formatting helper that always passes the company's `timeZone`; a test run with `TZ` set to another zone; the bite check in step 3.
- **A client time sneaking into a request.** *Mitigation:* the clock calls send no body; a test asserts it; a search for `Date.now()` and `new Date()` in request code; `code-review` checks it.
- **CI gets slower or flaky.** *Mitigation:* the `web` job is separate from the .NET job and only installs, type-checks, tests and builds; `npm ci` with the lockfile committed.
- **Node version drift.** *Mitigation:* `engines` in `package.json` and the same major version in CI as locally (Node 24).

## Done criteria

- [x] P1–P5 are decided (2026-12-05; P3 revised and P5 added after your review of the draft).
- [x] Each agreed proposal, and D-018, is in `DECISIONS.md` in full format, approved by you.
- [x] Every item deferred to milestone 6 is done or re-deferred with a reason.
- [x] An employee logs in, clocks in and out with one button, and sees their shifts in the company's zone; an admin sees the overdue list and the employees, and each employee's shifts and monthly total (P3, P5).
- [x] No client time is sent, and times are shown in the company's zone, proven by tests including a bite check.
- [x] The `web/` build and tests run in CI and pass.
- [x] The README says how to run and try the UI.
- [x] P6 (reactivation, D-071) and seconds in the employee's history are built and tested.
- [x] Each verification above has passed, or is recorded as deferred with a reason.
- [x] `/complete-milestone` passes, and `milestone-6` is merged into `main` after your approval.

## Review fixes (step 7)

`/complete-milestone`, first run (2026-12-05, `code-review` on Opus): no important finding; check 6 failed because the done criteria hadn't been ticked as the steps finished. You chose to fix that and minor findings 1 to 6, defer the nits, and write the Challenged lines as proposed.

| # | Finding | Fix |
|---|---------|-----|
| 1, 3 | Reactivation (D-071) lets an employee clock out a stale open shift at the provider's time, and the overdue warning told them to ask the admin while the button still worked; a closed shift can't be corrected | The warning says what clocking out records, and clocking out an overdue shift asks first. D-071's edge cases and DATA.md say so. 3 unit tests (cancel sends nothing, confirm clocks out, a normal shift doesn't ask). **Bite check:** without the guard, the cancel test failed |
| 2 | The skipped and doubled midnight branches of the month start were never run | The helper moved to `TimeZones.StartOfMonthUtc` (Domain) and is tested with a custom zone that changes its clocks at midnight on the 1st, plus four Zurich months (7 unit tests, `Dst`). **Bite check:** with the first occurrence's offset swapped for the second, the doubled-midnight test failed. For a skipped midnight, the standard offset gives the same instant as the first valid minute, so the test pins the result rather than the loop |
| 4 | The logout test never sent a request after logging out | It logs in again and checks the login carries no token. **Bite check:** with the token left in the client, it failed |
| 5 | A `403 Employee deactivated` left the user on screens where every request failed | It ends the session like a `401`, with its own notice; a role's `403` doesn't. 3 unit tests. **Bite check:** without it, 2 tests failed |
| 6 | DATA.md lacked the month rule | Added to its edge cases |
| 11 | P6 sat between P4 and P5, and the mapping sentence left out D-071 | P6 moved after P5; the sentence names D-071 |

The nits (7 to 10) are in the table below. Frontend tests 59/59, .NET 262/262 (7 new unit tests).

`/complete-milestone`, second run (2026-12-05, `code-review` on Opus): pass, no important finding, and agreement with every Challenged line. Of its 5 nits, you chose to fix 2, 3 and 5 and defer 1 and 4 (below): the reactivate test now clocks in (nit 2), D-071 says a pre-deactivation token works again after reactivation until it expires (nit 3), and the Status line is current (nit 5).

## Deferred to later milestones

| Finding | Moves to | What to do there |
|---------|----------|------------------|
| The correction form, and with it the DST-ambiguous local hour (P3, plan 05's row) | Milestone 8 | A form that turns a local time in the company's zone into UTC, asking on the fall-back hour and refusing the spring-forward gap, with tests on both Zurich DST nights |
| Second-run nit 1: the skipped-midnight loop in `TimeZones.StartOfMonthUtc` doesn't change the result, since `GetUtcOffset` gives the standard offset for a skipped time | Milestone 7 | Remove the loop, or say in the comment that it's there for readability |
| Second-run nit 4: the question before clocking out an overdue shift uses the `isOverdue` read at load, so a shift that becomes overdue while the page stays open isn't asked about | Milestone 7 | Read `current` again before deciding, or note it as a soft guard (the server is unaffected) |
| Review nit 7: each shift's duration is truncated to whole seconds before the month adds them, so a total can be a few seconds short | Milestone 7 | Sum the exact `ClockOutUtc - ClockInUtc` and truncate once, or document the rounding |
| Review nit 8: after picking a month, the drop-down shows the old month until the new one loads, and a failed load leaves the old data next to the error | Milestone 7 | Keep the picked month in state and clear or mark the old data while loading |
| Review nit 9: the month tests compute the current month separately from the server, so a run across a Zurich month boundary can fail | Milestone 7 | Read the current month from the response, or retry once |
| Review nit 10: a `401` from `/api/me` right after a successful login shows "session ended" for a session that never started | Milestone 7 | Don't end a session from the login screen's own `me` call |
| D-067 note: any 5xx without a problem body reads as "the server can't be reached" | Milestone 8 (production chapter) | Revisit when a production reverse proxy sits in front of the API |
| Every item deferred to milestones 7–8 by plans 00 to 05 | As listed there | Unchanged by this plan |

## Claude corrections

| # | What Claude got wrong | How it was caught and fixed |
|---|----------------------|-----------------------------|
| 1 | Step 3's history test expected the clock-out as `15:00` or `3:00 PM`, which held on this machine's `he-IL` locale but not on CI's `en-US`, which writes `03:00 PM`; the `web` job went red on the step 3 push. D-018 also said the formatter shows CET or CEST, but `en-US` shows `GMT+1` or `GMT+2` | CI caught it. The time assertions now allow the leading zero, checked against the `en-US`, `en-GB`, `de-CH`, `fr-CH` and `he-IL` output; D-018, the formatter's comment and row 3 say "name or offset, by locale" |
