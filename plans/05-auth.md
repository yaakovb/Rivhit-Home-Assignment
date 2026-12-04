# Plan Milestone 05: Auth

- **Milestone:** 5, "Auth" (`documentation/PROJECT.md`: login, roles (CompanyAdmin / Employee), tenant from token)
- **Branch:** `milestone-5`, from `main` after milestone 4 was merged (`8ff6437`)
- **Status:** draft, waiting for your review. Nothing is built until you approve the plan and decide the proposals below
- **Date:** 2026-12-04

## Goal

A real caller instead of a stand-in. After this milestone an employee logs in with their company, email and password, gets a token, and calls the clock API with it; the tenant comes from that token only. A company admin sees every shift of their company, the forgotten clock-outs, and manages the employees. The stand-in headers (D-050) are gone from every environment, and the API can be tried by hand locally (D-056), so a reviewer can run it with `curl` or the UI in milestone 6.

The clock endpoints don't change: they already read the `company_id` and `employee_id` claims, which the token now carries.

## Scope

**In scope**
- Login: `POST /api/auth/login` returns a signed JWT carrying `company_id`, `employee_id` and the role (P1, P2, P3).
- Passwords stored as hashes on the employee (P1, P7).
- JWT bearer authentication in every environment; the stand-in and "no login yet" schemes removed (P8).
- Roles: `CompanyAdmin` and `Employee` as authorization policies, checked on the server for every endpoint.
- `GET /api/me`: who the caller is, their role and the company's time zone (the UI needs all three in milestone 6).
- Admin endpoints (P6): the company's shifts, the forgotten clock-outs, and creating, listing and deactivating employees.
- How the first company and users are created (P5, D-056).
- Tests: login, token, roles, and `TenantIsolation` through the new admin endpoints.
- Every item deferred to milestone 5 (see "Items deferred to this milestone").

**Out of scope**
- The React UI (milestone 6). Only the token-storage choice it depends on is made here (P4).
- Rate limiting, including on login, HTTPS enforcement and CORS (milestone 7, already deferred there).
- The forgotten clock-out correction API (D-015): stays in milestone 8, "revisit when closing the MVP".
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
| The correction API, "revisit in milestone 5 if time allows" | Plan 04, P6 | **Re-deferred to milestone 8** as D-015 and plan 04's deferred table already say: two days left, and the auth work comes first |
| Token storage in the browser | `frontend-standards` ("until milestone 5 decides") | P4 |
| JWT expiry needs the current time | Plan 01 risks | **No longer applies.** D-031 was revised to code review only, and `CLAUDE.md` allows the server clock for token expiry |

**`/test` in milestone 5:** every required category must be present and pass. No exception.

## Decisions

All **(proposal)**: none is agreed until you decide it. Each agreed one is recorded in full format with `/decision-document` in step 0.

**P1. How users and passwords are stored (proposal).**
1. **Our own:** a password hash column on `Employee`, hashed with ASP.NET Core's `PasswordHasher<T>` (PBKDF2), and our own login endpoint that issues a JWT. No Identity tables.
2. ASP.NET Core Identity (its user, role and claim tables) linked to `Employee`, plus our own JWT.
3. Identity's built-in API endpoints (`MapIdentityApi`). They issue Identity's own bearer tokens, not JWTs.
4. An external identity provider (Entra ID, Auth0).

*Recommendation: option 1.* Identity's user store treats user names as unique across the whole database, which fights "the same email in two companies" (plan 00), and it adds about seven tables we wouldn't use. Option 1 uses Identity's password hasher (the security-sensitive part) without its store. It's about one column and one service, and easy to explain and change live. Option 4 is the right answer for paying customers, but needs an outside service and can't run from a clean clone, so it goes in the production chapter.
*What we give up:* lockout, password reset, security stamps and two-factor login, which Identity would bring. All are production-chapter items.

**P2. How login finds the company (proposal; plans 00 and 03).**
1. **Login names the company:** the body carries a company code (a short, unique, URL-safe slug such as `acme-zurich`), plus email and password. Login looks up the company (not tenant-owned, no filter), sets `ITenantContext` to it, then finds the employee through the normal filtered query.
2. Make email unique across all companies, and look the employee up by email alone, as a narrow, reviewed exception to the filter rule.
3. Look up by email across companies; if more than one company matches, ask the user to pick one.

*Recommendation: option 1.* Nothing bypasses the tenant filter, so the "no `IgnoreQueryFilters()`" rule stays absolute. The same person can work for two companies. It's how many B2B products log in (a workspace or company name first). It needs a `Company.Code` column with a unique index (one migration). Option 2 changes the data model and makes one person in two companies impossible; option 3 needs the bypass and tells a stranger which companies an email belongs to.

**P3. Token lifetime and refresh (proposal).**
1. **One access token, no refresh:** a JWT signed with HS256, valid for a setting (default 8 hours, about a shift). When it expires, the user logs in again.
2. A short access token (15 minutes) plus a rotated refresh token stored in the database.
3. Cookie authentication instead of a token.

*Recommendation: option 1.* The smallest thing that's safe here. A stolen token can't outlive its lifetime, and deactivation already takes effect at once, because every shift request checks `IsActive` (D-052). Option 2 is the production answer (short tokens, revocation) and goes in the production chapter. Option 3 needs CSRF protection and couples the API to one browser origin.
*Signing key:* from user-secrets or an environment variable, at least 32 bytes, and the app refuses to start without one. Never in `appsettings*.json`. A key vault and key rotation are production-chapter items.

**P4. Where the browser keeps the token (proposal; `frontend-standards`).**
1. **In memory only:** safest against a script reading it; refreshing the page means logging in again.
2. `sessionStorage`: survives a page refresh in the same tab; any script on the page can read it.
3. An HttpOnly cookie: needs P3 option 3.

*Recommendation: option 1*, as the frontend rule already says. The UI is a single page, so a reload is rare, and the cost is one login. If it gets annoying in milestone 6, option 2 is a one-line change and a new decision.

**P5. How the first company and users are created (proposal; D-056).**
1. **A Development-only seed at startup:** if the database is empty, create a demo company (`Europe/Zurich`, code `demo`) with one `CompanyAdmin` and one `Employee`. Their password comes from configuration (`DevSeed:Password`, user-secrets), never from the repo; without it the seed is skipped with a log line. The admin then creates employees through the API (P6).
2. A one-off setup endpoint protected by a setup key, which creates a company and its first admin.
3. A SQL script in the README.

*Recommendation: option 1.* It makes the README's "try it" section two commands, and it never runs outside Development, so it's no risk in production (a test proves it). Onboarding a real customer company is a platform-operator job, recorded in the production chapter. Option 2 is a second auth path to secure; option 3 has to hash passwords by hand.

**P6. Which admin endpoints (proposal; plan 04 scope, D-014).** You may pick more than one.
1. **The company's shifts:** `GET /api/admin/shifts` (every employee, paged, optional `employeeId`), with `isOverdue` on each.
2. **Forgotten clock-outs:** `GET /api/admin/shifts/overdue`, the open shifts past the threshold.
3. **Employees:** `POST /api/admin/employees` (create, with an initial password), `GET /api/admin/employees`, `POST /api/admin/employees/{id}/deactivate`.
4. The forgotten clock-out correction (D-015).

*Recommendation: 1, 2 and 3.* They're what `ARCHITECTURE.md` gives the admin role ("manages employees, views all shifts"), and D-014 promised the overdue list here. Option 4 stays in milestone 8 (D-015): it's the biggest of the four, and the time is better spent on auth first.

**P7. Password rules and failed logins (proposal).**
1. **Minimum length 10, no other complexity rules; every failed login gets the same `401`** ("company, email or password is wrong"), whether the company, the email or the password was wrong, or the employee is deactivated. No lockout now; login is rate-limited in milestone 7.
2. The same, plus a lockout after 5 failures.

*Recommendation: option 1.* Length matters more than complexity rules (current NIST guidance), and one generic answer doesn't reveal which companies or emails exist. A per-account lockout lets anyone lock a known employee out, so rate limiting (milestone 7) is the better defence.

**P8. What happens to the stand-in scheme (proposal; D-050).**
1. **Remove it everywhere.** Tests get real tokens from a small test helper that uses the same token service with a test key; a few tests go through `POST /api/auth/login` end to end.
2. Keep it for the Testing environment only.

*Recommendation: option 1.* It closes D-050's remaining risk (a host deployed as Development), and tests then use the same path as production. The test helper is a few lines; existing tests change only how they build their client.

**Not a decision (follows from the docs):** roles are ASP.NET Core authorization policies on route groups (D-033); the tenant still comes only from the `company_id` claim (D-042); login and token tests get a new other category, `Auth`, and the five required categories don't change (D-020); D-050 and D-056 get their "Challenged" or follow-up notes when replaced; `ARCHITECTURE.md`'s "Identity + JWT" line is updated to whatever P1 decides.

## Steps

One commit per step at least, following the git standard. Each commit builds and its tests pass.

| # | Step | Output |
|---|------|--------|
| 0 | Record the decisions | Full-format entries for the agreed proposals with `/decision-document`; D-050 and D-056 marked as replaced where P8 and P5 replace them |
| 1 | Data for login | `Company.Code` (unique, P2) and `Employee.PasswordHash` (P1); one migration (`AddLogin`); domain rules for the code and the password length (P7); unit tests |
| 2 | Token and login | `JwtOptions` (issuer, audience, key, lifetime; the app refuses to start without a valid key), a token service, `POST /api/auth/login` (P2, P3, P7), `GET /api/me` |
| 3 | JWT everywhere, stand-in removed | JWT bearer in every environment; `StandInAuthenticationHandler` and `NoLoginYetAuthenticationHandler` deleted; the tenant middleware unchanged; the test factory and helper mint tokens (P8); every existing test moved to tokens |
| 4 | Roles and admin endpoints | `CompanyAdmin` and `Employee` policies; the admin endpoints chosen in P6, each in the `/api/admin` group behind the `CompanyAdmin` policy; `ProblemDetails` for `400`, `403`, `404`, `409` |
| 5 | First users and a local try | The Development seed (P5); the README's "try it" section with `curl` (log in, clock in, current, clock out, the admin views) |
| 6 | Docs | `documentation/API.md` (login, `me`, the admin endpoints, the auth header), `ARCHITECTURE.md` (auth as built), `DATA.md` (the new columns), `TESTING.md` (`Auth`), `README.md`, `CLAUDE.md` (status, the JWT key setting), `frontend-standards` (P4) |
| 7 | Close the milestone | `/complete-milestone` passes, then `milestone-5` is merged into `main` after your approval |

## Verification

Performance tests are out of scope (D-001). Every check is run by an agent; you review only your own judgments (approving decisions, choosing agent models, approving the merge). For tests that guard security (tenant isolation, roles, a bad token), the agent breaks the code on purpose once and confirms the test fails (a bite check).

| # | What is checked | How | Why this method |
|---|-----------------|-----|-----------------|
| 0 | Every agreed decision is in full format | **Agent test:** the nine fields, in order, for each entry. **Manual review:** you approve the entries | Decisions are yours |
| 1 | The new columns and rules hold in the database | **Unit tests:** the code's format, the password length. **Integration tests:** the migration applies to an empty database and to one with milestone 4's data; a duplicate company code fails with SQL error 2601 | Uniqueness only exists in a real database |
| 2 | Login issues a correct token and reveals nothing | **Unit tests:** the token's claims, issuer, audience and expiry (with a fake `TimeProvider`); a missing or short key stops startup. **Integration tests (`Auth`):** a right login gets a token; a wrong password, an unknown email, an unknown company and a deactivated employee all get the same `401` body; `GET /api/me` returns the caller | The claims are the tenant boundary, so they must be exact |
| 3 | Only a valid token gets in, and the stand-in is gone | **Integration tests (`Auth`):** no token, an expired token, a token signed with another key and a tampered `company_id` all get `401`; the old `X-Company-Id` headers are ignored in every environment. **Agent test:** a search finds no `StandIn` or `NoLoginYet` left in `src/`. **Bite check:** disable signature validation, and the tampered-token test fails. All earlier tests pass on tokens; `StandInProductionTests` becomes the "headers ignored everywhere" test | A forged `company_id` is the attack that matters most |
| 4 | Roles and tenants are enforced on every admin endpoint | **Integration tests:** an `Employee` gets `403` on each admin endpoint; a `CompanyAdmin` sees only their company's shifts and employees (`TenantIsolation`); the overdue list contains exactly the open shifts past the threshold; a deactivated employee can't log in or clock. **Bite check:** remove the policy from the admin group, and the `403` tests fail | The UI hiding a button is not authorization (`security-standards`) |
| 5 | The seed is Development-only, and the README's local try works | **Integration test:** in Production and Testing the seed creates nothing. **Agent test:** on a clean clone, follow the README's "try it" section step by step: the seed runs, login works, clock in and out work with the token | The brief grades the run instructions; D-056 is closed by this |
| 6 | The docs describe what was built | **Agent review** of every changed doc against the code, then `code-review` at the close | The docs are graded |
| 7 | The milestone is complete | `/complete-milestone`, including `code-review` on the model you choose, and CI green on the last commit | The standard gate |

## Risks

- **Time.** Two days left, with the UI, hardening and the docs still to come. *Mitigation:* P1 option 1 and P3 option 1 are the smallest safe choices; if time runs short, P6's employee management (option 3) is the first thing to cut, back to the seed.
- **Where the code is built.** This cloud session has no .NET SDK or Docker. *Mitigation:* build and test on your machine as in earlier milestones; CI is the shared check, and a close run from the cloud takes `/test`'s result from CI, as milestone 4's did.
- **A signing key in the repo.** *Mitigation:* the key comes only from user-secrets or environment variables, the app refuses to start without one, the test key is generated per test run, and `code-review` checks it.
- **The migration on an existing database.** `Company.Code` is required and unique, and a local database may already hold companies. *Mitigation:* the migration fills the code for existing rows (from the id) before adding the unique index; step 1 tests it on a database with data.
- **Moving the HTTP tests to tokens.** The endpoint tests send the stand-in headers. *Mitigation:* they build their requests through one helper (`ApiClient`), and only `ShiftEndpointContractTests` and `StandInProductionTests` touch the headers directly, so the change is in a few places; the full suite (157 tests) must pass before step 3's commit.

## Done criteria

- [ ] Every proposal is decided, and each agreed one is in `DECISIONS.md` in full format, approved by you.
- [ ] Every item deferred to milestone 5 is done or re-deferred with a reason.
- [ ] Login issues a JWT; every endpoint requires one; the tenant comes only from it; the stand-in scheme is gone.
- [ ] Roles are enforced on the server, and the admin endpoints are tenant-isolated, proven by tests including bite checks.
- [ ] The API can be tried locally from the README.
- [ ] All five required categories, and `Auth`, pass locally and in CI.
- [ ] Each verification above has passed, or is recorded as deferred with a reason.
- [ ] `/complete-milestone` passes, and `milestone-5` is merged into `main` after your approval.

## Deferred to later milestones

| Finding | Moves to | What to do there |
|---------|----------|------------------|
| The forgotten clock-out correction API (D-015, plan 04 P6) | Milestone 8, when closing the MVP | Unchanged: build it if time allows, otherwise a known limitation |
| Password reset, lockout, two-factor login, refresh tokens and revocation, key rotation and a key vault, an external identity provider (P1, P3, P7) | Milestone 8, production chapter | List them as what's missing for paying customers |
| Onboarding a new customer company (P5) | Milestone 8, production chapter | A platform-operator path; today only the Development seed creates a company |
| Rate limiting on login (P7) | Milestone 7, Hardening | Add login to the rate-limiting work already deferred there |
| Every item deferred to milestones 6–8 by plans 00 to 04 | As listed there | Unchanged by this plan |

## Claude corrections

None yet. Logged here as they happen.
