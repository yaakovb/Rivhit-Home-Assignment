# Plan Milestone 05: Auth

- **Milestone:** 5, "Auth" (`documentation/PROJECT.md`: login, roles (CompanyAdmin / Employee), tenant from token)
- **Branch:** `milestone-5`, from `main` after milestone 4 was merged (`8ff6437`)
- **Status:** P1–P9 decided (P1–P8 on 2026-12-04, P9 on 2026-12-05). **Plan approved by you (2026-12-05).** Steps 0–6 done (2026-12-05; step 0 in a cloud session, the rest on your machine), the decision entries approved by you. Step 7: the first two `/complete-milestone` runs failed (two, then one important finding), each fixed with the cheap minor findings (see "Review fixes" below); the third run passed with minor findings, fixed before the merge
- **Date:** 2026-12-04

## Goal

A real caller instead of a stand-in. After this milestone an employee logs in with their email and password, gets a token, and calls the clock API with it; the tenant comes from that token only. A company admin sees every shift of their company and the forgotten clock-outs, closes a forgotten clock-out with an audited correction, and manages the employees. The stand-in headers (D-050) are gone from every environment, and the API can be tried by hand locally (D-056), so a reviewer can run it with `curl` or the UI in milestone 6.

The clock endpoints don't change: they already read the `company_id` and `employee_id` claims, which the token now carries.

## Scope

**In scope**
- Login: `POST /api/auth/login` with email and password returns a signed JWT carrying `company_id`, `employee_id` and the role (P1, P2, P3).
- Passwords stored as hashes on the employee (P1, P7).
- JWT bearer authentication in every environment; the stand-in and "no login yet" schemes removed (P8).
- Roles: `CompanyAdmin` and `Employee` as authorization policies, checked on the server for every endpoint.
- `GET /api/me`: who the caller is, their role and the company's time zone (the UI needs all three in milestone 6).
- Admin endpoints (P6): the company's shifts, the forgotten clock-outs, creating, listing and deactivating employees, and correcting a forgotten clock-out (D-015, P9).
- How the first company and users are created (P5, D-056).
- Tests: login, token, roles, and `TenantIsolation` through the new admin endpoints.
- Every item deferred to milestone 5 (see "Items deferred to this milestone").

**Out of scope**
- The React UI (milestone 6). Only the token-storage choice it depends on is made here (P4).
- Rate limiting, including on login, HTTPS enforcement and CORS (milestone 7, already deferred there).
- Password reset, lockout, two-factor login, refresh tokens, signing-key rotation, an external identity provider: production chapter (milestone 8).
- Creating companies through the API: a platform-operator task, production chapter.

## Items deferred to this milestone

| Item | Source | Where in this plan |
|------|--------|--------------------|
| Login when the same email exists in two companies; how `Employee` links to the Identity user | Plan 00 | P1, P2 |
| Login can't find an employee before the tenant is known (`Employees` is filtered, `IgnoreQueryFilters()` is banned, email unique per company only) | Plan 03, review #5 | P2 |
| Replace the stand-in scheme with JWT carrying the same claims; remove the Development-environment risk | D-050, plan 04 risks | P8, step 3 |
| How the first company and users are created | D-056 | P5, step 5 |
| The admin views: all shifts of the company, the list of forgotten clock-outs | Plan 04 scope, D-014 | P6, step 4 |
| The correction API, "revisit in milestone 5 if time allows" | Plan 04, P6 | **Brought into this milestone** (P6, your choice), so plan 04's milestone 8 row is done here. D-015 is rewritten, and P9 settles how it fits the time rule |
| Token storage in the browser | `frontend-standards` ("until milestone 5 decides") | P4 |
| JWT expiry needs the current time | Plan 01 risks | **No longer applies.** D-031 was revised to code review only, and `CLAUDE.md` allows the server clock for token expiry |

**`/test` in milestone 5:** every required category must be present and pass. No exception.

## Decisions

P1–P8 decided on 2026-12-04 (multiple-choice questions). P9 was added after your P6 answer and decided on 2026-12-05. Each agreed one is recorded in full format with `/decision-document` in step 0. **Recorded (step 0):** P1 is D-057, P2 D-058, P3 D-059, P4 D-060, P5 D-061, P6 D-062 (and D-015 rewritten), P7 D-063, P8 D-064, P9 D-065. Amended: D-043 (the login exception), D-050 and D-056 (replaced), D-052 (limitation lifted). Three edge cases Claude first settled on its own were reopened and then decided by you on 2026-12-05: admin endpoints trust the token's role, no database re-check (D-059); an admin may deactivate themselves (D-062); no dummy hash for unknown emails, to avoid scope creep (D-063).

**P1. How users and passwords are stored. Decided: option 1, as recommended.**
1. **Our own:** a password hash column on `Employee`, hashed with ASP.NET Core's `PasswordHasher<T>` (PBKDF2), and our own login endpoint that issues a JWT. No Identity tables.
2. ASP.NET Core Identity (its user, role and claim tables) linked to `Employee`, plus our own JWT.
3. Identity's built-in API endpoints (`MapIdentityApi`). They issue Identity's own bearer tokens, not JWTs.
4. An external identity provider (Entra ID, Auth0).

*Recommendation: option 1.* Identity's user store treats user names as unique across the whole database, which fights "the same email in two companies" (plan 00), and it adds about seven tables we wouldn't use. Option 1 uses Identity's password hasher (the security-sensitive part) without its store. It's about one column and one service, and easy to explain and change live. Option 4 is the right answer for paying customers, but needs an outside service and can't run from a clean clone, so it goes in the production chapter.
*What we give up:* lockout, password reset, security stamps and two-factor login, which Identity would bring. All are production-chapter items.

**P2. How login finds the employee's company (plans 00 and 03). Decided: option 2, email unique across all companies** (against the recommendation). Login takes email and password only. One person can't belong to two companies; that's recorded as a known limitation. Finding the employee before the tenant is known needs one exception to the "no `IgnoreQueryFilters()`" rule (D-043, `backend-standards`): a single lookup by email in the login service, the only use in `src/`, named in the rule and checked by `code-review`. The unique index moves from `(CompanyId, Email)` to `Email`.
1. **Login names the company:** the body carries a company code (a short, unique, URL-safe slug such as `acme-zurich`), plus email and password. Login looks up the company (not tenant-owned, no filter), sets `ITenantContext` to it, then finds the employee through the normal filtered query.
2. Make email unique across all companies, and look the employee up by email alone, as a narrow, reviewed exception to the filter rule.
3. Look up by email across companies; if more than one company matches, ask the user to pick one.

*Recommendation: option 1.* Nothing bypasses the tenant filter, so the "no `IgnoreQueryFilters()`" rule stays absolute. The same person can work for two companies. It's how many B2B products log in (a workspace or company name first). It needs a `Company.Code` column with a unique index (one migration). Option 2 changes the data model and makes one person in two companies impossible; option 3 needs the bypass and tells a stranger which companies an email belongs to.

**P3. Token lifetime and refresh. Decided: option 1, as recommended.**
1. **One access token, no refresh:** a JWT signed with HS256, valid for a setting (default 8 hours, about a shift). When it expires, the user logs in again.
2. A short access token (15 minutes) plus a rotated refresh token stored in the database.
3. Cookie authentication instead of a token.

*Recommendation: option 1.* The smallest thing that's safe here. A stolen token can't outlive its lifetime, and deactivation already takes effect at once, because every shift request checks `IsActive` (D-052). Option 2 is the production answer (short tokens, revocation) and goes in the production chapter. Option 3 needs CSRF protection and couples the API to one browser origin.
*Signing key:* from user-secrets or an environment variable, at least 32 bytes, and the app refuses to start without one. Never in `appsettings*.json`. A key vault and key rotation are production-chapter items.

**P4. Where the browser keeps the token (`frontend-standards`). Decided: option 1, as recommended.**
1. **In memory only:** safest against a script reading it; refreshing the page means logging in again.
2. `sessionStorage`: survives a page refresh in the same tab; any script on the page can read it.
3. An HttpOnly cookie: needs P3 option 3.

*Recommendation: option 1*, as the frontend rule already says. The UI is a single page, so a reload is rare, and the cost is one login. If it gets annoying in milestone 6, option 2 is a one-line change and a new decision.

**P5. How the first company and users are created (D-056). Decided: option 1, as recommended.**
1. **A Development-only seed at startup:** if the database is empty, create a demo company (`Demo`, `Europe/Zurich`; the company code went with P2's option 1) with one `CompanyAdmin` and one `Employee`. Their password comes from configuration (`DevSeed:Password`, user-secrets), never from the repo; without it the seed is skipped with a log line. The admin then creates employees through the API (P6).
2. A one-off setup endpoint protected by a setup key, which creates a company and its first admin.
3. A SQL script in the README.

*Recommendation: option 1.* It makes the README's "try it" section two commands, and it never runs outside Development, so it's no risk in production (a test proves it). Onboarding a real customer company is a platform-operator job, recorded in the production chapter. Option 2 is a second auth path to secure; option 3 has to hash passwords by hand.

**P6. Which admin endpoints (plan 04 scope, D-014). Decided: all four** (one more than recommended: the correction API moves here from milestone 8).
1. **The company's shifts:** `GET /api/admin/shifts` (every employee, paged, optional `employeeId`), with `isOverdue` on each.
2. **Forgotten clock-outs:** `GET /api/admin/shifts/overdue`, the open shifts past the threshold.
3. **Employees:** `POST /api/admin/employees` (create, with an initial password), `GET /api/admin/employees`, `POST /api/admin/employees/{id}/deactivate`.
4. The forgotten clock-out correction (D-015).

*Recommendation: 1, 2 and 3.* They're what `ARCHITECTURE.md` gives the admin role ("manages employees, views all shifts"), and D-014 promised the overdue list here. Option 4 stays in milestone 8 (D-015): it's the biggest of the four, and the time is better spent on auth first.

**P7. Password rules and failed logins. Decided: option 1, as recommended.**
1. **Minimum length 10, no other complexity rules; every failed login gets the same `401`** ("The email or password is wrong.", after P2 dropped the company code), whether the email or the password was wrong, or the employee is deactivated. No lockout now; login is rate-limited in milestone 7.
2. The same, plus a lockout after 5 failures.

*Recommendation: option 1.* Length matters more than complexity rules (current NIST guidance), and one generic answer doesn't reveal which companies or emails exist. A per-account lockout lets anyone lock a known employee out, so rate limiting (milestone 7) is the better defence.

**P8. What happens to the stand-in scheme (D-050). Decided: option 1, as recommended.**
1. **Remove it everywhere.** Tests get real tokens from a small test helper that uses the same token service with a test key; a few tests go through `POST /api/auth/login` end to end.
2. Keep it for the Testing environment only.

*Recommendation: option 1.* It closes D-050's remaining risk (a host deployed as Development), and tests then use the same path as production. The test helper is a few lines; existing tests change only how they build their client.

**P9. How a correction fits the time rule (follows from P6 option 4). Decided: option 1, as recommended.** The time rule says a clock-in or clock-out time comes only from `ITimeSource`. A correction closes a forgotten clock-out at a time the admin states, which is not a clock reading.
1. **An audited admin statement, not a clock reading:** `POST /api/admin/shifts/{id}/close` with `clockOutUtc` and a required `reason`. The shift is closed with `ClockOutSource = "correction"`, and a `Corrected` audit entry stores the admin, the reason, and the before and after values. The time must be after the clock-in and not in the future (checked against the server clock: a check, not a record time). Only open shifts can be closed this way; a closed shift is never edited. The time rule in `CLAUDE.md` and `backend-standards` gets one sentence naming this exception.
2. The same, but the admin can also edit a closed shift's times.
3. No admin-stated time: a correction closes the shift at the provider's current time, flagged as corrected.

*Recommendation: option 1.* Payroll needs the real end of the shift, which only a person knows; the audit entry makes it traceable, and the source column tells a corrected time from a provider time. Option 2 is a wider power to misuse and more to test; option 3 records a time everyone knows is wrong. It also lifts D-052's known limitation: a deactivated employee's open shift can now be closed by the admin.

**Not a decision (follows from the docs):** roles are ASP.NET Core authorization policies on route groups (D-033); the tenant still comes only from the `company_id` claim (D-042); login and token tests get a new other category, `Auth`, and the five required categories don't change (D-020); D-050 and D-056 get their "Challenged" or follow-up notes when replaced; `ARCHITECTURE.md`'s "Identity + JWT" line is updated to whatever P1 decides.

## Steps

One commit per step at least, following the git standard. Each commit builds and its tests pass.

| # | Step | Output |
|---|------|--------|
| 0 | Record the decisions | Full-format entries for the agreed proposals with `/decision-document`; D-015 rewritten (P6), D-043 amended for the login lookup (P2); D-050, D-052 and D-056 updated where P8, P9 and P5 replace them |
| 1 | Data for login | `Employee.PasswordHash` (P1) and the email index changed from unique per company to unique everywhere (P2); one migration (`AddLogin`); the password-length rule (P7); `backend-standards` names the one allowed `IgnoreQueryFilters()`; unit tests |
| 2 | Token and login | `JwtOptions` (issuer, audience, key, lifetime; the app refuses to start without a valid key), a token service, `POST /api/auth/login` (P2, P3, P7), `GET /api/me` |
| 3 | JWT everywhere, stand-in removed | JWT bearer in every environment; `StandInAuthenticationHandler` and `NoLoginYetAuthenticationHandler` deleted; the tenant middleware unchanged; the test factory and helper mint tokens (P8); every existing test moved to tokens |
| 4 | Roles and admin endpoints | `CompanyAdmin` and `Employee` policies; the admin endpoints from P6 in the `/api/admin` group behind the `CompanyAdmin` policy: shifts, overdue, employees; `ProblemDetails` for `400`, `403`, `404`, `409` |
| 4b | Correcting a forgotten clock-out | `POST /api/admin/shifts/{id}/close` as P9 decides, with its `Corrected` audit entry; the time-rule sentence in `CLAUDE.md` and `backend-standards` |
| 5 | First users and a local try | The Development seed (P5); the README's "try it" section with `curl` (log in, clock in, current, clock out, the admin views) |
| 6 | Docs | `documentation/API.md` (login, `me`, the admin endpoints, the auth header), `ARCHITECTURE.md` (auth as built), `DATA.md` (the new columns), `TESTING.md` (`Auth`), `README.md`, `CLAUDE.md` (status, the JWT key setting), `frontend-standards` (P4) |
| 7 | Close the milestone | `/complete-milestone` passes, then `milestone-5` is merged into `main` after your approval |

## Verification

Performance tests are out of scope (D-001). Every check is run by an agent; you review only your own judgments (approving decisions, choosing agent models, approving the merge). For tests that guard security (tenant isolation, roles, a bad token), the agent breaks the code on purpose once and confirms the test fails (a bite check).

| # | What is checked | How | Why this method |
|---|-----------------|-----|-----------------|
| 0 | Every agreed decision is in full format | **Agent test:** the nine fields, in order, for each entry. **Manual review:** you approve the entries | Decisions are yours. **Result (2026-12-05): agent test passed.** A script checked the nine fields, in order, in D-057 to D-065 and in the amended D-015, D-043, D-050, D-052 and D-056. **Your review of the entries: approved (2026-12-05).** |
| 1 | The new column and the email rule hold in the database | **Unit tests:** the password length. **Integration tests:** the migration applies to an empty database and to one with milestone 4's data; the same email in a second company now fails with SQL error 2601. **Agent test:** a search finds exactly one `IgnoreQueryFilters()` in `src/`, in the login lookup | Uniqueness only exists in a real database **Result (2026-12-05): passed.** `Employee.PasswordHash` (nullable, `varchar(256)`; null means no login) with `SetPasswordHash`, and `Employee.IsAcceptablePassword` (at least 10 characters, D-063). The `AddLogin` migration drops `IX_Employees_CompanyId_Email`, adds the column, and creates a unique `IX_Employees_Email` plus a plain `IX_Employees_CompanyId` for the foreign key. 6 unit tests (the length boundary 9/10, the hash) and 2 integration tests (`Schema`): the same email in another company, differently cased, fails with 2601; `AddLogin` applied to a database migrated to `InitialSchema` and holding a company, an employee and a shift keeps the rows, with no password. `backend-standards` names the login lookup as the one allowed `IgnoreQueryFilters()`; the search for exactly one runs in step 2, where the lookup is written. `DATA.md` updated with the code. Full suite 164/164 |
| 2 | Login issues a correct token and reveals nothing | **Unit tests:** the token's claims, issuer, audience and expiry (with a fake `TimeProvider`); a missing or short key stops startup. **Integration tests (`Auth`):** a right login gets a token with the employee's own company; a wrong password, an unknown email and a deactivated employee all get the same `401` body; `GET /api/me` returns the caller | The claims are the tenant boundary, so they must be exact **Result (2026-12-05): passed.** `AccountService` (Application) logs in by email with the one `IgnoreQueryFilters()` (a search of `src/` finds exactly one call, in `LoginAsync`) and `PasswordHasher<Employee>`; every failure returns the same null, and `GET /api/me` reads the caller through the tenant filter. `JwtOptions` and `TokenService` (Infrastructure, `Microsoft.IdentityModel.JsonWebTokens` 8.19.2, the version JwtBearer 10.0.15 uses): HS256, `company_id`, `employee_id`, `role`, times from `TimeProvider`; the key is checked before the database is touched, so no key means no start. Api: `POST /api/auth/login`, `GET /api/me`, the JWT bearer handler (issuer, audience, key, HS256 only, 30 s skew, claims kept as issued), and enums sent by name. **Drift:** so step 2 could be tested on its own, a policy scheme sends bearer requests to JWT and the rest to the stand-in in Development and Testing until step 3; the "no login yet" scheme was deleted here, one step early, because JWT replaces it. 5 unit tests (`Auth`: claims, issuer and audience, expiry from a fixed clock, another key fails, a missing or 31-byte key refused) and 8 integration tests (`Auth`: a right login with any email case gets the company's token; a wrong password, an unknown email, no password and a deactivated employee all get the same `401` body; missing fields `400`; `me`; a token works on the clock endpoints; no key, no start). README, `CLAUDE.md` and `API.md` updated with the code (the key setting, login, `me`). Full suite 177/177 |
| 3 | Only a valid token gets in, and the stand-in is gone | **Integration tests (`Auth`):** no token, an expired token, a token signed with another key and a tampered `company_id` all get `401`; the old `X-Company-Id` headers are ignored in every environment. **Agent test:** a search finds no `StandIn` or `NoLoginYet` left in `src/`. **Bite check:** disable signature validation, and the tampered-token test fails. All earlier tests pass on tokens; `StandInProductionTests` becomes the "headers ignored everywhere" test | A forged `company_id` is the attack that matters most **Result (2026-12-05): passed.** JWT bearer is the only scheme in every environment; `StandInAuthenticationHandler` and the policy scheme are deleted (`NoLoginYet` went in step 2), and a search finds no `StandIn`, `NoLoginYet` or `X-Company-Id` left in `src/`. The tests' `ApiClient` gets a real token from the app's `TokenService` with a key generated per test run, so every earlier test runs on tokens. New `TokenTests` (`Auth`): a valid token gets in (the control); an expired token, a token signed with another key, a tampered `company_id` (also `TenantIsolation`), garbage and no token get `401`; the old headers on a real employee get `401` in Testing and Production. Development isn't hosted by any test, since it loads the developer's user-secrets; a first version did, and a check showed the local database untouched (correction 2). **Bite check:** with signature validation off, the other-key and tampered tests failed. `StandInProductionTests` is replaced by the headers test. Docs updated with the code (ARCHITECTURE auth, TESTING callers, API, README, CLAUDE status). Full suite 180/180 |
| 4 | Roles and tenants are enforced on every admin endpoint | **Integration tests:** an `Employee` gets `403` on each admin endpoint; a `CompanyAdmin` sees only their company's shifts and employees (`TenantIsolation`); the overdue list contains exactly the open shifts past the threshold; a deactivated employee can't log in or clock. **Bite check:** remove the policy from the admin group, and the `403` tests fail | The UI hiding a button is not authorization (`security-standards`) **Result (2026-12-05): passed.** `Policies` (Api): `Employee` (either role) on `/api/shifts` and `/api/me`, `CompanyAdmin` on the `/api/admin` group. `AdminService` (Application, through the tenant filters): the company's shifts (paged, optional `employeeId`), the overdue list (server clock, D-014), employees, create with an initial password (a unique-index violation is `409`, D-058) and deactivate (self allowed, D-062). The role is trusted from the token (D-059); the caller's active status is read on every admin call (D-052). Paging validation moved to a shared `Paging` helper. 21 integration tests (`Endpoints`, some `Auth` or `TenantIsolation`): an `Employee` gets `403` and no token `401` on all five endpoints; a deactivated admin `403`; an admin sees only their company's shifts and employees, an `employeeId` of another company returns nothing, and deactivating another company's employee is `404` and leaves them active; the overdue list holds exactly the shift open 13 h, not the one open 11 h or the closed one; a created employee (email normalized, no hash in the body) can log in, and after deactivation can't; an email of another company is `409` without naming it; each invalid field is a `400` naming it; an admin can deactivate themselves and is then refused; bad paging `400`. A deactivated employee clocking was already covered (`ShiftEndpointTests`). **Bite check:** with the admin group on the `Employee` policy, all five `403` tests failed. `API.md` (admin sections) and `TESTING.md` (the `Auth` category, missing since step 2: correction 3) updated with the code. Full suite 201/201 |
| 4b | A correction is audited and bounded | **Integration tests:** an admin closes an open shift of their company with a time and reason, and a `Corrected` audit entry holds the admin, the reason, before and after; a time not after the clock-in, a time in the future, a closed shift, another company's shift (`TenantIsolation`) and an `Employee` caller are all rejected; a deactivated employee's open shift can be closed. **Bite check:** remove the audit write, and the audit test fails | A corrected time is payroll data that didn't come from the provider, so its trail must be complete **Result (2026-12-05): passed.** `POST /api/admin/shifts/{id}/close` (`AdminService.CloseShiftAsync`): the body's `clockOutUtc` must be UTC with a `Z` and `reason` non-blank; only an open shift of the caller's company (another's is `404` through the tenant filter, a closed one `409`); the time must be after the clock-in and not after the server clock's now (`400`). The shift gets `ClockOutSource = "correction"` (`Shift.CorrectionSource`) and, in the same save, a `Corrected` audit entry with the admin as actor, the before JSON, and the after JSON with the reason (`ShiftViews.AuditJson` takes an optional reason). A concurrent clock-out by the employee wins (`rowversion`): the correction gets `409` and writes nothing. **Drift:** the reason's maximum of 500 characters is a validation default D-065 didn't set. 14 integration tests (`ShiftCorrectionTests`, `Endpoints`; one `TenantIsolation`, one `Auth`) plus the close endpoint in the admin `403`/`401` theories, and 1 unit test (the audit JSON's reason): the full audit trail; equal, earlier and future times refused and exactly now allowed (superseded at the close: the stated time must be at least a minute before now, review fixes, second run, row 2); a closed shift untouched; another company's shift `404` and still open; a deactivated employee's shift closable; each invalid field `400` (missing, no `Z`, an offset, no or blank reason); an `Employee` refused even on their own shift; every refusal leaves the shift open with no `Corrected` entry. **Bite check:** without the audit write, the audit test failed. The exception sentence is in `CLAUDE.md` and `backend-standards`; `API.md`, `ARCHITECTURE.md` (forgotten clock-outs) and `DATA.md` updated with the code. Full suite 218/218 |
| 5 | The seed is Development-only, and the README's local try works | **Integration test:** in Production and Testing the seed creates nothing. **Agent test:** on a clean clone, follow the README's "try it" section step by step: the seed runs, login works, clock in and out work with the token | The brief grades the run instructions; D-056 is closed by this **Result (2026-12-05): passed.** `DevelopmentSeed` (Infrastructure) creates the `Demo` company (`Europe/Zurich`), `admin@demo.example` (`CompanyAdmin`, Ada Admin) and `employee@demo.example` (`Employee`, Ben Keller), both with `DevSeed:Password`, in one transaction; Program runs it after the migrations in Development only. Without a valid password (at least 10 characters) it logs a warning and seeds nothing. **Drift (decided by you):** D-061 says a database that already has a company isn't seeded again, but with no tenant the filters hide every company and the only allowed `IgnoreQueryFilters()` was the login's. The first version learned "already seeded" from the demo admin's login and a duplicate email; you chose instead a second named exception, the seed's `Companies.IgnoreQueryFilters().AnyAsync()` (Development only, reads no row), so the seed follows D-061 as written. `backend-standards`, D-043, D-058, D-061 and the code comments name both; a search finds exactly two calls in `src/`. 8 integration tests (new `Seed` category): Testing and Production with a password seed nothing and the demo login fails; the seed's admin and employee log in with their roles, the company and the zone, and a second run adds nothing; a password changed after seeding adds nothing and keeps the old one; a database with another company isn't seeded; no, empty or short password seeds nothing. **Bite check:** without the `IsDevelopment()` gate, both environment tests failed. **Agent test:** a clean clone, run in Development with environment variables (which override user-secrets, so yours were never changed) against a throwaway `TimeClock_TryIt` database in the local container: the log showed the seed, and every command of the README's "try it" section, copied as written, answered as its comment says (login, `201` clock-in with a time.now time, current, `409`, clock-out, history, the three admin views, `403` for the employee). A second start skipped the seed quietly (after correction 5). After the second exception replaced that check, the restart case is covered by the integration tests, not run again by hand. The throwaway database was dropped; your `TimeClock` database was untouched. README (status, "try it", layout), `CLAUDE.md` (the seed password command, status) and `TESTING.md` (`Seed`) updated with the code. Full suite 225/225 (226/226 after the second exception) |
| 6 | The docs describe what was built | **Agent review** of every changed doc against the code, then `code-review` at the close | The docs are graded **Result (2026-12-05): agent review passed.** Each doc was read against the code: `ARCHITECTURE.md` (status through milestone 5, the tenant middleware, roles and policies as built, the seed, the correction), `API.md` (login, `me`, the admin endpoints and the correction, written with their steps), `DATA.md` (the password column, the email index, the correction's audit entry), `TESTING.md` (`Auth`, `Seed`, no Development hosting), README (status, "try it", layout), `CLAUDE.md` (status, the key and seed password commands, the time-rule exception) and `frontend-standards` (the token in memory only, D-060, replacing "until milestone 5 decides"). Searches find no stand-in header, no "until milestone 5" and no stale status left. **Found, not changed:** `ARCHITECTURE.md` and `backend-standards` name Serilog for structured logs, but no project references Serilog yet; that predates this milestone and is left for the close's review to place |
| 7 | The milestone is complete | `/complete-milestone`, including `code-review` on the model you choose, and CI green on the last commit | The standard gate |

## Risks

- **Time.** Two days left, with the UI, hardening and the docs still to come. *Mitigation:* P1 option 1 and P3 option 1 are the smallest safe choices; if time runs short, P6's employee management is the first thing to cut, back to the seed, then the correction API back to milestone 8.
- **Where the code is built.** This cloud session has no .NET SDK or Docker. *Mitigation:* build and test on your machine as in earlier milestones; CI is the shared check, and a close run from the cloud takes `/test`'s result from CI, as milestone 4's did.
- **A signing key in the repo.** *Mitigation:* the key comes only from user-secrets or environment variables, the app refuses to start without one, the test key is generated per test run, and `code-review` checks it.
- **The migration on an existing database.** The new unique email index fails if a database already holds the same email in two companies. *Mitigation:* local and CI databases hold none (D-056: the local database starts empty); the failure is clear, and step 1 tests the migration on a database with milestone 4's data.
- **The filter exceptions spread.** *Mitigation:* `backend-standards` names the only two allowed uses (the login lookup, P2, and the Development seed's empty-database check, D-061), the agent search counts them, and `code-review` checks them at the close.
- **A pinned image disappears.** Microsoft removed `2022-CU28-ubuntu-22.04` from its registry during this milestone (correction 6). *Mitigation:* pinned to `2022-CU27-GDR2-ubuntu-22.04`; CI is checked after every push, so a vanished tag shows within minutes; the image is named in two places only (`docker-compose.yml`, `SqlServerFixture.Image`).
- **Moving the HTTP tests to tokens.** The endpoint tests send the stand-in headers. *Mitigation:* they build their requests through one helper (`ApiClient`), and only `ShiftEndpointContractTests` and `StandInProductionTests` touch the headers directly, so the change is in a few places; the full suite (157 tests) must pass before step 3's commit.

## Review fixes (step 7)

The first `/complete-milestone` (2026-12-05, `code-review` on Opus) failed with 2 important and 5 minor findings and 2 nits. You chose to fix the important ones and the cheap minor ones, and to change D-062:

| # | Finding | Fix | Verified by |
|---|---------|-----|-------------|
| 1 | The README's "Try it" `sed` held a control byte instead of `\1`, and the `-w` format a line break, so the token was garbage (correction 7) | Fixed the bytes, put the line continuations back. The first search for other control bytes ran before this row was written, and this row itself then held the same byte (correction 8); a byte scan of every tracked file now finds none | **Agent test (2026-12-05): passed.** A clean clone run in Development with environment variables against a throwaway `TimeClock_TryIt` database (dropped afterwards; your `TimeClock` database untouched): the seed ran, and the README's step 2 and 3 blocks, extracted from the file by a script with only the placeholder password filled in, answered `201`, `200`, `409`, `200`, `200`, `200` ×3 and `403`, as their comments say |
| 2 | D-013, D-031, `DATA.md` and `PROJECT.md` still said corrections were out of scope | D-013 and D-031 name the D-065 exception; `DATA.md`'s edge cases and `PROJECT.md`'s answered questions and status line updated | Agent review; a search finds no "correction out of scope" left |
| 3, 4 | A taken email reached the logs (EF logs the failed insert with the address), and any failed insert was called "email in use" | The create checks the address first through `AccountService.IsEmailInUseAsync`, which shares login's one lookup by email (no new `IgnoreQueryFilters()`); a failed insert is "email in use" only if a re-check finds the address taken, otherwise it's rethrown | Integration test: a taken email never reaches the logs (all levels captured). **Bite check:** without the pre-check, it failed |
| 5 | The correction's race with a clock-out had no test | Two `Concurrency` tests stage each side winning (an interceptor runs the other side just before the save) | Both pass. **Bite check:** without the correction's concurrency catch, the first failed |
| 6, 8 | The plan's status line and the P5 and P7 option texts were stale | Updated | Agent review |
| 7 | Serilog promised, not built | Deferred to milestone 7 (table below) | — |
| 9 | The email check accepted `a b@c` and checked the length before trimming | Trimmed first; exactly one `@` with text on both sides and no whitespace | Integration tests: three new invalid cases |
| D-062 | The last admin could lock the company out | **Changed by you:** the company's last active admin can't be deactivated (`409 Last active admin`); self-deactivation stays allowed while another admin is active | Integration tests: the last admin refused and still active, self-deactivation with another admin. **Bite check:** without the check, the test failed |

The second `/complete-milestone` run (2026-12-05, Opus) found 1 important finding, 5 minor and 4 nits. You chose to fix the important one and the wording findings, and two D-065 changes:

| # | Finding | Fix | Verified by |
|---|---------|-----|-------------|
| 1 | This plan held the same 0x01 byte twice and a line break that split the corrections table; the earlier byte search ran before these rows were written (correction 8) | Rewritten without escapes; row 7 on one line | A byte scan (`tr -d` of printable bytes) of every tracked file finds none |
| 2 | A correction "to now" could make the employee's next clock-in fail D-051 when the server clock runs ahead of the provider | **Changed by you (D-065):** the stated time must be at least a minute before the server's now | Integration tests: exactly now is now `400`, a minute before is `200`. **Bite check:** without the margin, the "exactly now" case failed |
| 3 | "A taken address never becomes a logged error" overclaimed: two simultaneous creates of the same new address can still log one | D-062 and the code comment say "normally", and name the race as a known limitation | Agent review |
| 4 | `TESTING.md`'s `Schema` row said "email unique per company" | Now "across all companies (D-058)" | Agent review |
| 5 | `API.md` said the admin `403` has no body | The row now says `Forbidden` only; the role tests assert a ProblemDetails body titled `Forbidden` | Integration tests (the five role `403` cases) |
| 6, 7 | The filter-exception wording said both run "before any tenant is known", and D-058 still said "one exception" | `backend-standards`, the `DbContext` comment, D-043 and D-058 describe the email lookup's two uses (login, and the admin's yes-or-no check) and the seed's | Agent review; a search still finds exactly two calls |
| 8 | `CLAUDE.md`'s status was a step behind | Updated | Agent review |
| 9 | The taken-email log test was tagged `TenantIsolation` | The tag removed; it's an `Endpoints` test | — |
| D-065 | Any open shift can be closed, not only an overdue one | **Stated in D-065 by you;** no code change | — |
| 10 | The race tests' hook is a static field, safe only while a class's tests run one at a time | Deferred (table below) | — |

The third run (2026-12-05, Opus) passed: no important findings. You chose to fix its minor findings before the merge: the README's time-rule section, the `code-review` agent and `complete-mvp` now name the D-065 exception (so the gate doesn't flag it, and a second such path still stands out); `API.md` documents the framework's plain `400` for an unknown `role` or an unreadable `clockOutUtc`; the create's `201` has no `Location` (no endpoint serves one employee; the test asserts it); this status line and row 4b are current.

## Done criteria

- [x] P1–P9 are decided (2026-12-04 and 2026-12-05).
- [x] Each agreed proposal is in `DECISIONS.md` in full format, approved by you (2026-12-05).
- [x] Every item deferred to milestone 5 is done or re-deferred with a reason (each row of "Items deferred to this milestone" is done in its step; token-expiry timing no longer applies).
- [x] Login issues a JWT; every endpoint requires one; the tenant comes only from it; the stand-in scheme is gone.
- [x] Roles are enforced on the server, and the admin endpoints are tenant-isolated, proven by tests including bite checks.
- [x] The API can be tried locally from the README (checked on a clean clone, step 5).
- [x] All five required categories, and `Auth`, pass locally and in CI.
- [x] Each verification above has passed, or is recorded as deferred with a reason.
- [x] `/complete-milestone` passes (third run, 2026-12-05), and `milestone-5` is merged into `main` after your approval.

## Deferred to later milestones

| Finding | Moves to | What to do there |
|---------|----------|------------------|
| Password reset, lockout, two-factor login, refresh tokens and revocation, key rotation and a key vault, an external identity provider (P1, P3, P7) | Milestone 8, production chapter | List them as what's missing for paying customers |
| Onboarding a new customer company (P5) | Milestone 8, production chapter | A platform-operator path; today only the Development seed creates a company |
| Rate limiting on login (P7) | Milestone 7, Hardening | Add login to the rate-limiting work already deferred there |
| One person in two companies (P2: email unique everywhere) | Milestone 8, production chapter | A known limitation; a person-to-company membership table would lift it |
| Login timing reveals whether an email has an account (D-063) | Milestone 8, production chapter | Equal-time answers (a dummy hash); rate limiting in milestone 7 slows it meanwhile |
| Two admins deactivating each other at once can leave a company with no active admin (D-062: the last-admin check takes no lock) | Milestone 8, production chapter | A platform-operator path to restore an admin |
| Structured logging is promised but not built: `ARCHITECTURE.md` and `backend-standards` name Serilog, the tenant id and a correlation id, and no project references Serilog (review finding 7, predates milestone 5) | Milestone 7, Hardening | Add Serilog with the tenant and correlation ids, or change the docs to what is built |
| An admin can correct their own open shift; a stated clock-out has no upper bound after the clock-in; the UI must resolve the DST-ambiguous local hour to UTC (review notes on D-065) | Milestone 6 (the UI hour) and milestone 8, production chapter (the rest) | The UI sends UTC and asks on the fall-back hour; the rest are known limitations |
| Login timing reveals whether an email has an account (review note on D-063, kept by you) | Milestone 7 rate limiting, milestone 8 production chapter | As the row above for D-063 |
| The admin's create tells any company's admin whether an email has an account anywhere (D-058, review note) | Milestone 8, production chapter | A known limitation of email unique everywhere; say it plainly in the interview |
| The race tests' `BeforeShiftUpdate.Once` hooks are static, safe only while a test class runs its tests one at a time (second review, finding 10) | Milestone 7, Hardening | Make the hook per test database (an instance on the interceptor) if parallelism inside a class is ever enabled |
| The last-admin check takes no lock; a serializable transaction would close the race (second review, D-062 note, not chosen now) | Milestone 8, production chapter | As the row above for two admins |
| Every item deferred to milestones 6–8 by plans 00 to 04 | As listed there | Unchanged by this plan |

## Claude corrections

| # | What Claude got wrong | How it was caught and fixed |
|---|----------------------|-----------------------------|
| 1 | While writing D-059, D-062 and D-063 in step 0, wrote three rules nobody had decided as if they were settled: admin endpoints read nothing from the database, an admin can't deactivate themselves, and unknown emails hash a dummy password | Claude noticed before reporting, marked the three as open in the entries, and listed them. You decided them as multiple-choice questions (trust the token; allow self-deactivation; no dummy hash), and the entries record your answers |
| 2 | Step 3: the "old headers are ignored" test also hosted the app in `Development`, which loads the developer's user-secrets, the reason the test factory uses `Testing` | Claude noticed after the run, checked that the local database was untouched (still at `InitialSchema`, no companies), and removed the `Development` case; the search for leftover stand-in code covers that environment |
| 3 | Steps 2 and 3 added tests in a new `Auth` category without listing it in `TESTING.md`, the single list of categories (D-020) | Caught while documenting step 4; the `Auth` row was added to `TESTING.md` in the step 4 commit |
| 4 | Step 4b: the first correction tests moved the server clock a day past the real time, so the tokens they issued weren't valid yet for the bearer handler (which checks the real clock), and then clocked in the seeded employee before their seeded shift, which D-051 refuses; every test failed in setup | The failures showed `401`, then a null state. The tests now keep the server clock at the real time, put the forgotten clock-in a day earlier, and use a new employee with no earlier shift |
| 5 | Step 5: the first seed learned "already seeded" only from the duplicate email, so every later Development start logged EF's duplicate-key error with a stack trace, which a reviewer following the README would read as a crash | Seen in the clean-clone agent test's second start. The seed then first checked whether the demo admin could log in, so a normal restart was quiet. You later chose a second `IgnoreQueryFilters()` exception instead, an empty-database check, which is quiet too and follows D-061 as written |
| 6 | Pushed steps 2 to 5 without checking CI, which was red from step 2 on: Microsoft had removed the pinned image `2022-CU28-ubuntu-22.04` (tag and digest) from its registry, so CI couldn't pull it, while local runs used the cached copy. A fresh clone's `docker compose up` would have failed the same way | Caught when checking CI in step 6. You chose `2022-CU27-GDR2-ubuntu-22.04`, the newest 2022 build still published (what `2022-latest` now points to), for `docker-compose.yml` and the test fixture together; the full suite passed on it (225/225). CI is now checked after every push |
| 7 | Step 5: the README's "try it" was written through a Python string in which `\1` became the control byte 0x01 and `\n` a real line break, so the committed `sed` commands broke the token. The clean-clone test typed the commands by hand instead of taking them from the file, so it didn't catch it, and the step's result wrongly said they were "copied as written" | Found by `code-review` at the close (finding 1). The bytes were fixed, every tracked text file was searched for control bytes, and the test was re-run with the commands extracted from the committed README |
| 8 | Fixing correction 7, the plan rows that describe it were again written through a Python string, so they held the same 0x01 byte and a line break that split the corrections table. The control-byte search had run before those rows were written, so the plan's "no other control byte" was false | Found by the second `code-review` run at the close (finding 1). The plan text was fixed by a script that names bytes by number instead of escapes, and a byte scan of every tracked file (`tr -d` of printable bytes) after the write finds none. Text with backslashes now goes through the editor, not a Python string |
