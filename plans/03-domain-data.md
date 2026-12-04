# Plan Milestone 03: Domain + data

- **Milestone:** 3, "Domain + data" (`documentation/PROJECT.md`: tenants, employees, shifts, audit log; migrations; tenant isolation)
- **Branch:** `milestone-3`, from `main` after milestone 2 was merged (`b2e92b3`)
- **Status:** done. `/complete-milestone` passed (2026-12-04) and `milestone-3` was merged into `main` with your approval
- **Date:** 2026-12-04

## Goal

The data the brief's payroll depends on, stored so it can't be wrong or leak. After this milestone the database has companies, employees, shifts and the shift audit trail, created by an EF Core migration, with the invariants in the database itself: at most one open shift per employee, no clock-out before clock-in, one email per company. Every tenant-owned row carries its `CompanyId`, and integration tests against a real SQL Server prove that company A can't read, update or delete company B's data (blocking a cross-tenant insert comes after the MVP, D-043).

There are still no endpoints and no login: milestone 4 adds clock in and out on top of this model, and milestone 5 fills the tenant from the token. Here the tenant comes from a small `ITenantContext` that the tests set (P1).

Tenant isolation in this milestone is EF Core's global query filters only (P2): reads are isolated, and a stronger layer for writes is deferred to a later version after the MVP, to avoid scope creep.

## Scope

**In scope**
- Domain entities with their invariants: `Company` (name, IANA time zone), `Employee` (email, name, role, active flag), `Shift` (clock-in and clock-out instant, the provider for each, `rowversion`), `ShiftAuditEntry` (action, actor, before and after including the provider's raw answer (P7), time).
- `ITenantContext` and tenant isolation through EF Core global query filters (P2).
- The EF Core model: tables, keys, the constraints and indexes in `DATA.md`, and every `DateTime` read back as UTC (`Kind=Utc`, D-017 notes).
- The first migration, applied by the app at startup in every environment (P3). The test fixture switches from `EnsureCreated` to the migrations.
- Integration tests on a real SQL Server: the `TenantIsolation` category, and a new `Schema` category for the database invariants.
- Every item deferred to milestone 3 (see "Items deferred to this milestone").

**Out of scope**
- Clock-in and clock-out use cases and endpoints, the `409` on a double clock, the forgotten-clock-out threshold (D-014), and what happens to an open shift when an employee is deactivated: milestone 4.
- Login, roles in the token, Identity, and how companies and employees are first created (seed data or an admin path): milestone 5.
- Admin corrections (D-015): out of scope.

## Items deferred to this milestone

| Item | Source | Where in this plan |
|------|--------|--------------------|
| Set `Kind=Utc` when reading times from the database; block or snapshot company zone changes (D-017 notes) | Plan 00 | Step 3 (converter); P5 |
| Tenant isolation relies only on EF global query filters: decide a second layer, and cover cross-tenant writes in `TenantIsolation` | Plan 00 | P2: decided against a second layer for now (filters only); the write layer is re-deferred, see "Deferred to later milestones" |
| Full-format rewrite of D-019 (D-026) | Plan 00 | Step 0 |
| Where `ShiftAuditEntry.AtUtc` comes from | Plan 00 | P4 |
| `/test` fails while required categories are missing | Plan 00 | "Exception for `/test`" below |
| How migrations are applied; switch the fixture from `EnsureCreated` to the migrations | Plan 01 | P3, step 4 |
| Store the provider id and raw answer with each record | Plan 02 | P7: the provider id on the shift, the raw answer in the audit entry; steps 2–3 |
| `FailoverTimeSource` holds one typed `HttpClient` forever, so its handler never rotates (review #3) | Plan 02 | Step 1 |
| A valid IANA alias fails the exact zone-echo check, and one tenant's failures flip `/health` (review #7) | Plan 02 | P6: left as is, recorded as a known limitation |
| D-037's hanging-outage arithmetic (about 6 actions, relies on a 0.5 ratio) (run 4 #1) | Plan 02 | Step 1 |
| No test for a non-caller `OperationCanceledException` counting as a provider failure (run 4 #2) | Plan 02 | Step 1 |
| `TimeNowBaseUrl` isn't validated (run 4 #3) | Plan 02 | Step 1 |
| A code bug and an outage both log at Warning; `/health` records only the outer type (run 4 #4) | Plan 02 | Step 1 |
| `ITimeProviderClient`'s `<exception>` docs read as an allowlist (run 4 #5) | Plan 02 | Step 1 |
| Plan 02's header quotes PROJECT.md's old two-provider row (run 4 #6) | Plan 02 | Step 1 |

**Exception for `/test` in milestone 3:** `DoubleClock` and `Concurrency` (milestone 4) are expected to be missing. `TenantIsolation`, `TimeSourceFailure` and `Dst` must be present. A "not ready" verdict caused only by those two missing categories doesn't block; any failing or skipped test does.

## Decisions

All eight decided on 2026-12-04 (you answered each as a multiple-choice question). Each is recorded in full format with `/decision-document` in step 0, together with the rewrite of D-019.

**P1. Where the tenant comes from before there's a login. Decided: option 1, as recommended.**
1. **An `ITenantContext` (current `CompanyId`) in Application, registered per request.** Milestone 3's tests set it directly; milestone 5 fills it from the token, and nothing else changes. The query filters and the write check (P2) read it.
2. Pass `companyId` explicitly to every query and repository method.

*Recommendation: option 1.* It's the standard EF Core multi-tenancy shape, so the filters are applied once in the model instead of in every query, and a forgotten `Where` can't leak data. Option 2 is easy to get wrong in one place.
*Edge case:* no tenant set (a background job, a bug): reads return nothing, never "all tenants". Writes aren't blocked by the filters (D-043).

**P2. The second isolation layer (the `grade-me` baseline's concern). Decided: option 3, query filters only** (your choice, not the recommendation): we avoid scope creep in this milestone, and a stronger solution (the `SaveChanges` write check, or row-level security) can come in a later version of the product, after the MVP. Until then a write to another tenant's `CompanyId` is blocked only by the code setting it from `ITenantContext`; the `TenantIsolation` tests cover reads, and updates or deletes through a filtered query.
1. **Global query filters for reads, plus a `SaveChanges` check for writes:** a new tenant-owned row gets the current `CompanyId` stamped, and saving a row whose `CompanyId` differs from the current tenant throws. `IgnoreQueryFilters()` is banned in `src/` by the rules and checked by review.
2. SQL Server row-level security with `SESSION_CONTEXT`, so even raw SQL is filtered.
3. Query filters only.

*Recommendation: option 1.* Filters don't cover inserts or updates; the `SaveChanges` check closes that in about 30 lines and is easy to explain and test. Row-level security is the stronger production answer, but it costs a session-context interceptor, a security policy per table and harder debugging, which isn't worth it before the deadline; it goes in the production chapter.
*Limitation:* raw SQL bypasses both layers; the code uses none.

**P3. How migrations are applied. Decided: option 2, the app migrates at startup in every environment** (your choice). Known limitations: the app's database login needs schema (DDL) rights, a schema change isn't a separate reviewed deployment step, and during a rolling deploy old instances run against the new schema; all go in the production chapter. (Instances starting together don't race: EF Core 9+ locks the database while migrating. This said "race" until the close review, re-run 1 #4.)
1. **Development and tests apply them automatically** (`Database.Migrate()` at startup in the Development environment, and in the test fixture). Production uses an idempotent SQL script generated from the migrations, run by the deployment, never by the app.
2. The app migrates at startup in every environment.
3. Never automatic: `dotnet ef database update` locally, documented in the README.

*Recommendation: option 1.* A reviewer runs `docker compose up` and the API, and `/health` turns `Healthy` with no extra step. Production keeps schema changes as a reviewed, separate deployment step, and several app instances never race to migrate. Option 3 adds a step the reviewer can miss; option 2 is the production anti-pattern.
*Needs:* the `dotnet-ef` tool as a local tool (`dotnet-tools.json` at the repo root), so `dotnet tool restore` gets the right version.

**P4. Where an audit entry's time comes from.** (D-031 now allows the server clock outside records.) **Decided: option 2, the server clock** (your choice), through an injected `TimeProvider`. The audit time can differ from the shift's provider time by the length of the request; the shift row stays the payroll record.
1. **A clock action's audit entry uses the same provider instant as the shift change it records.** Any later non-clock audit entry (none exists yet) uses the server clock through `TimeProvider`.
2. Every audit entry uses the server clock.

*Recommendation: option 1.* The audit row then says exactly what the shift row says, so a payroll dispute never has to explain two different times for one action. It costs nothing: the instant is already in hand.

**P5. Changing a company's time zone (D-017 notes). Decided: option 1, as recommended.**
1. **The zone is set when the company is created and can't be changed** (no update path in the domain). A change would be a production feature with its own migration of history.
2. Snapshot the zone on every shift, so a later change doesn't move old shifts to another local day.

*Recommendation: option 1.* Nothing in the brief changes a zone, and option 1 keeps one source of truth. The instants are UTC either way, so durations are never affected, only which local day a shift is shown on.

**P6. A time-zone alias in a provider's answer (review #7). Decided: leave as is** (your choice, a third option): a company created with an alias gets `503` on every clock action, and its failures can flip `/health`. Recorded as a known limitation.
1. **Accept the echoed zone if it equals the requested id, or resolves to a zone with the same rules** (`TimeZoneInfo.HasSameRules`), so `Europe/Kiev` and `Europe/Kyiv` both pass. The offset check (D-038) still runs.
2. Accept only canonical IANA ids when a company is created.

*Recommendation: option 1.* .NET has no reliable way to canonicalise an IANA id, so option 2 would need our own alias list. Option 1 fixes it where it fails and also stops one tenant's alias from flipping `/health`.

**P7. Where the provider's raw answer is stored. Decided: option 2, in the audit entry only** (your choice). The shift keeps `ClockInSource` and `ClockOutSource` (the provider id, as in `DATA.md`); the raw answer goes into the audit entry's `After` JSON.
1. **On the shift:** `ClockInSource`, `ClockInRawAnswer`, `ClockOutSource`, `ClockOutRawAnswer` (`nvarchar(max)`; the answer is under 1 KB).
2. Only in the audit entry's `After` JSON.

*Recommendation: option 1.* The proof of each time sits next to the time it proves, so a dispute needs one row, and the audit entry stays about who changed what.

**P8. Primary keys. Decided: option 3, `int` identity** (your choice). Ids are guessable, so isolation rests on the query filters, never on an id being secret.
1. **`Guid` version 7 (`Guid.CreateVersion7()`), generated in the code.** Time-ordered, so SQL Server's clustered index doesn't fragment, and an id never reveals another tenant's row count.
2. Random `Guid` (version 4).
3. `int` identity.

*Recommendation: option 1.* Option 2 fragments the clustered index; option 3 makes ids guessable across tenants and needs a database round trip to know an id.

## Steps

Each step ends with a commit once its verification passes.

| # | Step | Output |
|---|------|--------|
| 0 | Record the decisions | Full-format entries for the agreed proposals and the rewrite of D-019, with `/decision-document` |
| 1 | Milestone 2 carry-over | `PooledConnectionLifetime` on the time.now handler; `TimeNowBaseUrl` validated; unexpected exception types logged at Error with the innermost type recorded; the non-caller-cancellation test; `ITimeProviderClient` docs; D-037's outage arithmetic; plan 02's header |
| 2 | Domain entities | `Company`, `Employee`, `Shift`, `ShiftAuditEntry` in Domain with their invariants: a valid IANA zone, a UTC instant, a clock-out after the clock-in, no second clock-out on a closed shift. Unit tests |
| 3 | Tenant context and EF model | `ITenantContext` (P1); entity configurations for every table, constraint and index in `DATA.md` (`int` identity keys, P8); global query filters (P2); a converter that reads every `DateTime` as UTC |
| 4 | First migration | The `InitialSchema` migration; `dotnet-ef` as a local tool (`dotnet-tools.json`) for creating migrations; the app migrates at startup (P3), so the fixture gets the schema through the app; `/health` is `Healthy` locally |
| 5 | Database tests | `Schema`: the filtered unique index refuses a second open shift, the check constraint refuses a clock-out before clock-in, the email is unique per company only, a stale `rowversion` fails, times read back with `Kind=Utc`. `TenantIsolation`: company A can't read B's employees, shifts or audit entries, can't load B's row to update or delete it, and a missing tenant reads nothing |
| 6 | Docs | `DATA.md` final (status, `int` keys, the raw answer in the audit entry, the audit time from the server clock, the zone rule), `ARCHITECTURE.md` (tenant context, isolation by query filters, migrations at startup), README (`/health` is `Healthy` locally, migrations), `CLAUDE.md` (commands, categories, status), `backend-standards` (`IgnoreQueryFilters()` is never used in `src/`) |
| 7 | Close the milestone | `/complete-milestone` passes, then `milestone-3` is merged into `main` after your approval |

## Verification

Performance tests are out of scope (D-001).

| # | What is checked | How | Why this method |
|---|-----------------|-----|-----------------|
| 0 | Every agreed decision and the D-019 rewrite are in full format | **Agent test:** each entry has the skill's nine fields. **Manual review:** you approve the entries | Decisions are yours **Result (2026-12-04): passed.** `/decision-document` wrote D-042 to D-049 (P1–P8) and rewrote D-019 in full (its brief entry removed); a script checked all nine fields. The consistency check found three contradictions (D-017 twice, `security-standards`), fixed with your approval. You corrected P2's deferral to "after the MVP", not milestone 7 |
| 1 | Each carry-over item is fixed | **Unit tests:** a bad base URL stops startup; a non-caller cancellation is a provider failure. **Agent review:** the doc and log changes | Each is a small, testable behaviour **Result (2026-12-04): passed.** `PooledConnectionLifetime` (2 min) on the time.now handler; `TimeNowBaseUrl` must be absolute and end with `/` (2 tests); a failure's innermost type is recorded for `/health` and the log (test: a duplicate key shows `ArgumentException`), and a failure that isn't an outage shape logs at Error; a non-caller `TaskCanceledException` fails over (test); `ITimeProviderClient` docs; D-037's hanging-outage arithmetic (about 6 actions, relies on 0.5) with a code comment; plan 02's header. Build clean, full suite 64/64 |
| 2 | The entities refuse invalid state | **Unit tests** on each invariant | Pure logic, no database needed **Result (2026-12-04): passed.** `Company`, `Employee`, `Shift` and `ShiftAuditEntry` in Domain, with `ITenantOwned` (the `CompanyId` the filters use). 15 unit tests: an unknown zone and a non-UTC time are refused, the zone has no public setter (D-046), the email is stored lower-case, a shift can't close twice or before its clock-in, an audit entry needs an after state. `TimeZones` moved from Application to Domain so a company validates its own zone. Full unit suite 79/79 |
| 3 | The model matches `DATA.md` | **Agent review** of the generated migration against `DATA.md`'s constraint table; the build is clean | The migration is the readable form of the model **Result (2026-12-04): build clean, 82/82; the review against `DATA.md` is done on the migration in step 4.** `ITenantContext` in Application, `TenantContext` (scoped, set once per request) in Infrastructure. One configuration per table with every `DATA.md` constraint and index, `Restrict` deletes (shifts are never hard-deleted). Query filters on the four tables, `Companies` included (a tenant sees only itself), and a startup check that every `ITenantOwned` entity has a filter. A `UtcDateTimeConverter` on every `DateTime`. A design-time factory so `dotnet ef` needs no secrets |
| 4 | The schema is created the way P3 says | **Integration tests** run on the migrated database; **agent test:** a fresh local database, the API started, `/health` returns `Healthy` | Proves the reviewer's path works end to end **Result (2026-12-04): passed.** `InitialSchema` reviewed against `DATA.md`: four tables, `int` identity keys (D-049), the unique `(CompanyId, Email)`, the filtered unique open-shift index, the clock-out check constraint, the payroll index, `rowversion`, `Restrict` deletes, and no SQL default on any record time. `dotnet-ef` 10.0.15 is a local tool; `Microsoft.EntityFrameworkCore.Design` is a private asset of Infrastructure; `.editorconfig` marks the migrations as generated code (CA1861 fired on them). `Program.cs` migrates before serving (D-044); the fixtures dropped `EnsureCreated`, and the old "Unhealthy when unreachable" test became "the app doesn't start when the database is unreachable", as D-044's edge case says. Full suite 82/82. Locally the API migrated the fresh `TimeClock` database and `/health` returned `200 Healthy`, but only with `127.0.0.1` in the connection string (correction 1) |
| 5 | The database enforces the invariants, and tenants can't see or change each other's data | **Integration tests** against a real SQL Server (Testcontainers), `Schema` and `TenantIsolation` | Constraints and filters only exist in a real SQL Server; an in-memory provider would prove nothing **Result (2026-12-04): passed.** 5 `Schema` tests: a second open shift fails with SQL error 2601, a clock-out equal to the clock-in fails the check constraint (547) even through raw SQL, an email is unique per company only (case-insensitively, since it's stored lower-case), a stale `rowversion` gives `DbUpdateConcurrencyException`, times read back with `Kind=Utc`. 4 `TenantIsolation` tests: A reads only its own companies, employees, shifts and audit entries; B's rows aren't found by id (`FindAsync` included); `ExecuteUpdate` and `ExecuteDelete` on B's rows affect 0 rows and B's data is unchanged; with no tenant nothing is read. Checked that they bite: with the shift filter broken on purpose, 3 of the 4 failed. Full suite 91/91 |
| 6 | The docs describe what was built | **Agent review:** `DATA.md`, `ARCHITECTURE.md`, the README and `CLAUDE.md` against the code and migration. **Manual review:** you review the doc changes before the step is committed | Docs drifting was every earlier review's top finding; the docs are graded, so you check them **Result (2026-12-04): passed.** `DATA.md` rewritten to match the migration (status built, `int` keys, the raw answer in the audit entry, server-clock audit and creation times, the fixed zone, the insert limitation); `ARCHITECTURE.md` (tenant context, filters on every table, the D-043 limitation, migrations at startup); README (status, `127.0.0.1` with the reason, startup migration, adding a migration, the new categories); `CLAUDE.md` (status, commands, categories); `backend-standards` (no `IgnoreQueryFilters()` or raw SQL on tenant tables, `int` keys, UTC reads). A search found no stale statement. You reviewed and approved the changes |
| 7 | The milestone is complete | `/complete-milestone`, including `code-review` on the model you choose | The standard gate **Result (2026-12-04): passed on the first run.** `code-review` (Opus): no important findings, 6 minor and 5 nits. With your choice (A): the wording fixes #2, #3, #4, #7, #10 and #11 applied; #1 and #6, #8, #9 deferred to milestone 4, #5 to milestone 5. Challenged fields of D-019 and D-042 to D-049 updated. 91/91. You approved the merge |

## Risks

- **Identity in milestone 5.** ASP.NET Core Identity brings its own user table. *Mitigation:* `Employee` stays our entity; milestone 5 links an Identity user to it (or decides against Identity), so this milestone's schema doesn't depend on that choice.
- **Global query filters depend on `ITenantContext` being set, and writes aren't checked (P2).** *Mitigation:* the "no tenant" tests in step 5; milestone 5 sets it from the token in one place; the write layer is deferred, not forgotten.
- **Migrations against the Testcontainers database slow the suite.** *Mitigation:* one container per test run (already the case), migrated once by the fixture.
- **Time.** About two days remain for milestones 3–8. *Mitigation:* no endpoints here; the entities stay minimal (no fields beyond `DATA.md`).

## Done criteria

- [x] Every proposal is decided.
- [x] Each agreed decision, and the rewrite of D-019, are in `DECISIONS.md` in full format, and you approved them.
- [x] Every item deferred to milestone 3 is done or re-deferred with a reason.
- [x] The `InitialSchema` migration creates every table, constraint and index in `DATA.md`; locally `/health` is `Healthy`.
- [x] `TenantIsolation` and `Schema` tests pass on a real SQL Server, locally and in CI.
- [x] Each verification above has passed, or is recorded as deferred with a reason.
- [x] `/complete-milestone` passes, and `milestone-3` is merged into `main` after your approval.

## Deferred to later milestones

| Finding | Moves to | What to do there |
|---------|----------|------------------|
| A write layer for tenant isolation: a `SaveChanges` check that stamps and verifies `CompanyId`, or SQL Server row-level security (P2) | After the MVP (a later version); listed in the milestone 8 production chapter | Deferred to avoid scope creep; add cross-tenant insert tests with it |
| Composite foreign keys, so a shift can't point at another company's employee and an audit entry can't point at another company's shift: `(CompanyId, EmployeeId)` → `Employee(CompanyId, Id)`, and the same for `ShiftId` | After the MVP (a later version); listed in the milestone 8 production chapter | Raised by Claude in step 6, deferred by you with the write check (D-043) to avoid scope creep; needs a migration and a `Schema` test |
| A zone alias gets `503` and can flip `/health` (P6) | Milestone 8, production chapter | Known limitation; fix by comparing zone rules, or by canonical ids at company creation |
| Migrations run by the app in every environment (P3) | Milestone 8, production chapter | Production should run an idempotent script in deployment with a separate, privileged login, so the app's login needs no DDL rights |
| A new shift and its audit entry need two saves (`int` keys, no navigation), so a crash between them leaves a shift with no audit and loses the provider's raw answer (review #1) | Milestone 4, Clock in/out API | Save both atomically: an explicit transaction, or a navigation so EF saves them in one `SaveChanges`; test it |
| Login can't find an employee before the tenant is known: `Employees` is filtered, `IgnoreQueryFilters()` is banned, and an email is unique per company only (review #5) | Milestone 5, Auth | Decide: login names the company, or a narrow, reviewed exception to the rule |
| No test that a database lost after startup makes `/health` `Unhealthy` (review #6) | Milestone 4, Clock in/out API | Take the test database offline after startup and expect `503` |
| No test for the startup check that every tenant-owned entity has a query filter (review #8) | Milestone 4, Clock in/out API | A model with an unfiltered `ITenantOwned` entity must throw |
| The duplicate-email test accepts any `DbUpdateException` (review #9) | Milestone 4, Clock in/out API | Assert SQL error 2601 like the open-shift test |
| Every item deferred to milestones 4–8 by plans 00, 01 and 02 | As listed there | Unchanged by this plan |

## Claude corrections

| # | What Claude got wrong | How it was caught and fixed |
|---|----------------------|-----------------------------|
| 2 | D-044's first wording said instances starting together "can race" to migrate; EF Core 9+ locks the database while migrating, so they queue. The real costs (a runtime login with DDL rights, rolling deploys) weren't recorded. Several texts also still said the isolation tests prove "read or write" (plan goal, P1, the `test` skill), and D-043 omitted the single-id foreign keys gap | Found by the `code-review` agent (Opus) at the close. Fixed with your approval: D-044, D-043, `DATA.md`, `ARCHITECTURE.md`, the plan and the `test` skill |
| 1 | The README (milestone 1) tells people to set the connection string with `Server=localhost,1433`, but `docker-compose.yml` publishes SQL Server on `127.0.0.1` only. Where `localhost` resolves to IPv6 first, the connection times out. Milestone 1's expected `503` ("no database until milestone 3") hid it | Found in step 4, when the API couldn't reach the local database to migrate it. Verified with `127.0.0.1` in an environment variable: the migration ran and `/health` was `Healthy`. The README is fixed in step 6 (`127.0.0.1,1433`); your local user-secret still says `localhost` and needs the same change |
