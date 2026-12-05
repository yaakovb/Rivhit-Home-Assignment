# Plan Milestone 06: Frontend

- **Milestone:** 6, "Frontend" (`documentation/PROJECT.md`: a minimal React UI over the API)
- **Branch:** `milestone-6`, from `main` after milestone 5 was merged (`df82147`)
- **Status:** P1–P4 decided by you (2026-12-05), all as recommended. Waiting for your approval of the plan; no step starts before it
- **Date:** 2026-12-05

## Goal

A simple React UI over the API, so the product can be used without `curl`. An employee logs in and sees **one button** that reads "Clock in" or "Clock out" from `GET /api/shifts/current` (D-016), and their own shifts, every time shown in the **company's** zone (D-018). A company admin also sees the forgotten clock-outs, the company's shifts and the employees. The backend owns every rule; the UI only shows what the API answers and never sends a time of its own (the time rule).

The brief puts the focus on the backend, so the UI stays small: few screens, few libraries, and tests on the behaviour that touches the brief's risks (no client time, `409` refresh, `503` message, the company's zone).

## Scope

**In scope**
- A `web/` app (P1) that a reviewer can start next to the API with one command (P2).
- Login with email and password; the token kept in memory only (D-060); a `401` returns to the login screen.
- The employee view: the single clock button, the current shift, the history (paged, D-053).
- The admin view (P3): the overdue list, the company's shifts and the employees (list, create, deactivate). The correction stays API-only.
- Frontend tests and the `web/` build and tests in CI (P4).
- Every item deferred to milestone 6 (see "Items deferred to this milestone").

**Out of scope**
- HTTPS enforcement, CORS for a deployed origin, rate limiting: milestone 7 (already deferred there).
- Production hosting of the UI (a CDN, or the API serving the built files): production chapter, milestone 8.
- End-to-end browser tests (Playwright), visual polish, accessibility audits, translations.
- New API endpoints. If the UI needs one, it's a decision for you, not a silent change.

## Items deferred to this milestone

| Item | Source | Where in this plan |
|------|--------|--------------------|
| The `web/` build and tests in the CI workflow | Plan 01 | P4, step 1 |
| Rewrite D-018 (display time zone from the company) in the full format | Plan 00 (D-026) | Step 0 |
| The UI must resolve the DST-ambiguous local hour to UTC for a correction | Plan 05 (review note on D-065) | **Re-deferred** with the correction form (P3 option 1): no screen in this milestone turns a local time into an instant. Moves to milestone 8 (see the table below) |

## Decisions

Proposed and decided on 2026-12-05 (multiple-choice questions), each as recommended. Each is recorded in full format with `/decision-document` in step 0.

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

**P3. The admin screens. Decided: option 1, as recommended.**
1. **The overdue list, the company's shifts and the employees (list, create, deactivate); the correction stays API-only** (documented with `curl`).
2. Option 1 plus the correction form: the admin enters the end of the shift as a local time in the company's zone, and the UI converts it to UTC, asking which one is meant on the DST fall-back hour and refusing a time that doesn't exist on the spring-forward night.
3. Only the overdue list and the employees.

*Recommendation: option 1.* The correction is the one place the UI would have to turn a local wall time into an instant, the exact DST trap the brief warns about, and the browser has no built-in zone-to-UTC conversion (it needs a library or a careful helper, plus tests for both DST nights). With the deadline tomorrow, the API path is enough to show it; the form goes to milestone 8 if time allows.
*What we give up:* an admin can't fix a forgotten clock-out without `curl`. The overdue list says how.

**P4. Frontend tests and CI. Decided: option 1, as recommended.**
1. **Vitest and React Testing Library on the behaviour that matters,** with `fetch` stubbed: the clock button sends no body and no time; a `409` refreshes the state; a `503` shows "try again"; times show in the company's zone, not the browser's (tests run with a different `TZ`); a `401` returns to login; admin screens aren't shown to an `Employee` (display only, the server decides). CI gets a `web` job: install, type-check, test, build.
2. Option 1 plus Playwright end-to-end against the real API.
3. No frontend tests; CI only builds `web/`.

*Recommendation: option 1.* It proves the frontend rules that touch the brief (no client time, the company's zone, `409` and `503`) in seconds. The backend's integration tests already prove the API end to end; Playwright would need the API, SQL Server and a browser in CI, too much for the time left.

## Steps

| # | Step | What |
|---|------|------|
| 0 | Record the decisions | Full-format entries for the agreed proposals with `/decision-document`; D-018 rewritten in full |
| 1 | Scaffold `web/` | Vite + React + TypeScript (P1), the dev proxy (P2), Vitest (P4), strict TypeScript, ESLint; the CI `web` job; `.gitignore` for `node_modules` and `dist` |
| 2 | API client and login | A typed client over `fetch` (JSON, `ProblemDetails`), the token in memory (D-060), the login screen, `GET /api/me` for the role and the zone, `401` back to login, logout |
| 3 | The employee view | The single clock button from `current` (D-016), `409` refresh, `503` message; the history with paging; times in the company's zone with `Intl.DateTimeFormat` (D-018), durations from the API's `durationSeconds` |
| 4 | The admin view | P3's screens: overdue, company shifts (paged, by employee), employees (list, create with the initial password, deactivate, the `409` messages) |
| 5 | The correction form | **Not in this milestone** (P3 option 1); the overdue screen says the correction is made through the API, as the README shows |
| 6 | Docs | README (run the UI, try it in the browser), `ARCHITECTURE.md` (the UI as built), `TESTING.md` (the frontend tests), `frontend-standards` if a rule changed, `CLAUDE.md` (status, commands) |
| 7 | Close | `/complete-milestone`, including `code-review` on the model you choose, and CI green on the last commit |

## Verification

Performance tests are out of scope (D-001). Every check is run by an agent; you review only your own judgments (the decisions, the agent model, the merge, and how the UI looks).

| # | What is checked | How | Why this method |
|---|-----------------|-----|-----------------|
| 0 | Every agreed decision is in full format | **Agent test:** the nine fields, in order, for each new entry and D-018. **Manual review:** you approve the entries | Decisions are yours |
| 1 | `web/` builds and tests run, locally and in CI | **Agent test:** `npm ci`, `npm run typecheck`, `npm test`, `npm run build` locally; the CI `web` job green on the push | The scaffold is only useful if every later step can be checked |
| 2 | Login works and the token never leaves memory | **Unit tests (Vitest):** login stores the token in memory and sends it as `Authorization: Bearer`; a `401` returns to login; a search finds no `localStorage` or `sessionStorage` in `web/src`. **Agent test:** through the dev proxy, the seeded admin and employee log in | D-060 and the security rules are checked by code, not by looking |
| 3 | The clock button follows the rules | **Unit tests:** clock-in and clock-out requests carry no body and no time (a search also finds no `Date.now()` or `new Date()` sent to the API); `409` refreshes the state; `503` shows "try again"; times show in the company's zone with the process `TZ` set elsewhere. **Bite check:** format with the browser's zone, and the zone test fails | The brief's hard constraint and D-018 are the UI's only real risks |
| 4 | Admin screens show the API's answers and hide nothing that matters | **Unit tests:** an `Employee` sees no admin screen; create shows the `409` message; deactivate shows the last-admin `409`. **Agent test:** the seeded admin sees the overdue list and the employees through the proxy | Hiding a screen isn't authorization; the server's `403` tests (milestone 5) are the real check |
| 5 | The correction form | Not applicable (P3 option 1) | — |
| 6 | The docs describe what was built | **Agent review** of every changed doc against the code, then `code-review` at the close. **Manual test:** you open the UI and try it | The docs are graded; how the UI looks is your judgment |
| 7 | The milestone is complete | `/complete-milestone`, including `code-review` on the model you choose, and CI green on the last commit | The standard gate |

## Risks

- **Time.** The deadline is tomorrow 10:00, with milestone 7 (hardening) and milestone 8 (docs and submission) still to come. *Mitigation:* the smallest options in P1–P4; the admin screens are cut first if needed (back to the overdue list only), then the paging UI.
- **Showing times in the wrong zone.** `new Date(...).toLocaleString()` silently uses the browser's zone. *Mitigation:* one formatting helper that always passes the company's `timeZone`; a test run with `TZ` set to another zone; the bite check in step 3.
- **A client time sneaking into a request.** *Mitigation:* the clock calls send no body; a test asserts it; a search for `Date.now()` and `new Date()` in request code; `code-review` checks it.
- **CI gets slower or flaky.** *Mitigation:* the `web` job is separate from the .NET job and only installs, type-checks, tests and builds; `npm ci` with the lockfile committed.
- **Node version drift.** *Mitigation:* `engines` in `package.json` and the same major version in CI as locally (Node 24).

## Done criteria

- [x] P1–P4 are decided (2026-12-05).
- [ ] Each agreed proposal, and D-018, is in `DECISIONS.md` in full format, approved by you.
- [ ] Every item deferred to milestone 6 is done or re-deferred with a reason.
- [ ] An employee logs in, clocks in and out with one button, and sees their shifts in the company's zone; an admin sees the screens P3 decides.
- [ ] No client time is sent, and times are shown in the company's zone, proven by tests including a bite check.
- [ ] The `web/` build and tests run in CI and pass.
- [ ] The README says how to run and try the UI.
- [ ] Each verification above has passed, or is recorded as deferred with a reason.
- [ ] `/complete-milestone` passes, and `milestone-6` is merged into `main` after your approval.

## Deferred to later milestones

| Finding | Moves to | What to do there |
|---------|----------|------------------|
| The correction form, and with it the DST-ambiguous local hour (P3, plan 05's row) | Milestone 8, if time allows | A form that turns a local time in the company's zone into UTC, asking on the fall-back hour and refusing the spring-forward gap, with tests on both Zurich DST nights |
| Every item deferred to milestones 7–8 by plans 00 to 05 | As listed there | Unchanged by this plan |

## Claude corrections

| # | What Claude got wrong | How it was caught and fixed |
|---|----------------------|-----------------------------|
