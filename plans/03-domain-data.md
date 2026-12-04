# Plan Milestone 03: Domain + data

- **Milestone:** 3, "Domain + data" (`documentation/PROJECT.md`: tenants, employees, shifts, audit log; migrations; tenant isolation)
- **Branch:** `milestone-3`, from `main` after milestone 2 was merged (`b2e92b3`)
- **Status:** proposals P1–P8 waiting for your decisions; no step started
- **Date:** 2026-12-04

## Goal

The data the brief's payroll depends on, stored so it can't be wrong or leak. After this milestone the database has companies, employees, shifts and the shift audit trail, created by an EF Core migration, with the invariants in the database itself: at most one open shift per employee, no clock-out before clock-in, one email per company. Every tenant-owned row carries its `CompanyId`, and integration tests against a real SQL Server prove that company A can't read or write company B's data.

There are still no endpoints and no login: milestone 4 adds clock in and out on top of this model, and milestone 5 fills the tenant from the token. Here the tenant comes from a small `ITenantContext` that the tests set (P1).

## Scope

**In scope**
- Domain entities with their invariants: `Company` (name, IANA time zone), `Employee` (email, name, role, active flag), `Shift` (clock-in and clock-out instant, the provider and its raw answer for each, `rowversion`), `ShiftAuditEntry` (action, actor, before and after, time).
- `ITenantContext` and tenant isolation in two layers: EF Core global query filters on reads, and a write check (P2).
- The EF Core model: tables, keys, the constraints and indexes in `DATA.md`, and every `DateTime` read back as UTC (`Kind=Utc`, D-017 notes).
- The first migration, and how migrations are applied locally, in tests and in production (P3). The test fixture switches from `EnsureCreated` to the migrations.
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
| Tenant isolation relies only on EF global query filters: decide a second layer, and cover cross-tenant writes in `TenantIsolation` | Plan 00 | P2, steps 3 and 5 |
| Full-format rewrite of D-019 (D-026) | Plan 00 | Step 0 |
| Where `ShiftAuditEntry.AtUtc` comes from | Plan 00 | P4 |
| `/test` fails while required categories are missing | Plan 00 | "Exception for `/test`" below |
| How migrations are applied; switch the fixture from `EnsureCreated` to the migrations | Plan 01 | P3, step 4 |
| Store the provider id and raw answer with each record | Plan 02 | P7, steps 2–3 |
| `FailoverTimeSource` holds one typed `HttpClient` forever, so its handler never rotates (review #3) | Plan 02 | Step 1 |
| A valid IANA alias fails the exact zone-echo check, and one tenant's failures flip `/health` (review #7) | Plan 02 | P6, step 1 |
| D-037's hanging-outage arithmetic (about 6 actions, relies on a 0.5 ratio) (run 4 #1) | Plan 02 | Step 1 |
| No test for a non-caller `OperationCanceledException` counting as a provider failure (run 4 #2) | Plan 02 | Step 1 |
| `TimeNowBaseUrl` isn't validated (run 4 #3) | Plan 02 | Step 1 |
| A code bug and an outage both log at Warning; `/health` records only the outer type (run 4 #4) | Plan 02 | Step 1 |
| `ITimeProviderClient`'s `<exception>` docs read as an allowlist (run 4 #5) | Plan 02 | Step 1 |
| Plan 02's header quotes PROJECT.md's old two-provider row (run 4 #6) | Plan 02 | Step 1 |

**Exception for `/test` in milestone 3:** `DoubleClock` and `Concurrency` (milestone 4) are expected to be missing. `TenantIsolation`, `TimeSourceFailure` and `Dst` must be present. A "not ready" verdict caused only by those two missing categories doesn't block; any failing or skipped test does.

## Decisions

Proposals with a recommendation. **Nothing is agreed until you decide.** Each agreed decision is recorded in full format with `/decision-document` in step 0, together with the rewrite of D-019.

**P1. Where the tenant comes from before there's a login.**
1. **An `ITenantContext` (current `CompanyId`) in Application, registered per request.** Milestone 3's tests set it directly; milestone 5 fills it from the token, and nothing else changes. The query filters and the write check (P2) read it.
2. Pass `companyId` explicitly to every query and repository method.

*Recommendation: option 1.* It's the standard EF Core multi-tenancy shape, so the filters are applied once in the model instead of in every query, and a forgotten `Where` can't leak data. Option 2 is easy to get wrong in one place.
*Edge case:* no tenant set (a background job, a bug): reads return nothing and writes are refused, never "all tenants".

**P2. The second isolation layer (the `grade-me` baseline's concern).**
1. **Global query filters for reads, plus a `SaveChanges` check for writes:** a new tenant-owned row gets the current `CompanyId` stamped, and saving a row whose `CompanyId` differs from the current tenant throws. `IgnoreQueryFilters()` is banned in `src/` by the rules and checked by review.
2. SQL Server row-level security with `SESSION_CONTEXT`, so even raw SQL is filtered.
3. Query filters only.

*Recommendation: option 1.* Filters don't cover inserts or updates; the `SaveChanges` check closes that in about 30 lines and is easy to explain and test. Row-level security is the stronger production answer, but it costs a session-context interceptor, a security policy per table and harder debugging, which isn't worth it before the deadline; it goes in the production chapter.
*Limitation:* raw SQL bypasses both layers; the code uses none.

**P3. How migrations are applied.**
1. **Development and tests apply them automatically** (`Database.Migrate()` at startup in the Development environment, and in the test fixture). Production uses an idempotent SQL script generated from the migrations, run by the deployment, never by the app.
2. The app migrates at startup in every environment.
3. Never automatic: `dotnet ef database update` locally, documented in the README.

*Recommendation: option 1.* A reviewer runs `docker compose up` and the API, and `/health` turns `Healthy` with no extra step. Production keeps schema changes as a reviewed, separate deployment step, and several app instances never race to migrate. Option 3 adds a step the reviewer can miss; option 2 is the production anti-pattern.
*Needs:* the `dotnet-ef` tool as a local tool (`.config/dotnet-tools.json`), so `dotnet tool restore` gets the right version.

**P4. Where an audit entry's time comes from.** (D-031 now allows the server clock outside records.)
1. **A clock action's audit entry uses the same provider instant as the shift change it records.** Any later non-clock audit entry (none exists yet) uses the server clock through `TimeProvider`.
2. Every audit entry uses the server clock.

*Recommendation: option 1.* The audit row then says exactly what the shift row says, so a payroll dispute never has to explain two different times for one action. It costs nothing: the instant is already in hand.

**P5. Changing a company's time zone (D-017 notes).**
1. **The zone is set when the company is created and can't be changed** (no update path in the domain). A change would be a production feature with its own migration of history.
2. Snapshot the zone on every shift, so a later change doesn't move old shifts to another local day.

*Recommendation: option 1.* Nothing in the brief changes a zone, and option 1 keeps one source of truth. The instants are UTC either way, so durations are never affected, only which local day a shift is shown on.

**P6. A time-zone alias in a provider's answer (review #7).**
1. **Accept the echoed zone if it equals the requested id, or resolves to a zone with the same rules** (`TimeZoneInfo.HasSameRules`), so `Europe/Kiev` and `Europe/Kyiv` both pass. The offset check (D-038) still runs.
2. Accept only canonical IANA ids when a company is created.

*Recommendation: option 1.* .NET has no reliable way to canonicalise an IANA id, so option 2 would need our own alias list. Option 1 fixes it where it fails and also stops one tenant's alias from flipping `/health`.

**P7. Where the provider's raw answer is stored.**
1. **On the shift:** `ClockInSource`, `ClockInRawAnswer`, `ClockOutSource`, `ClockOutRawAnswer` (`nvarchar(max)`; the answer is under 1 KB).
2. Only in the audit entry's `After` JSON.

*Recommendation: option 1.* The proof of each time sits next to the time it proves, so a dispute needs one row, and the audit entry stays about who changed what.

**P8. Primary keys.**
1. **`Guid` version 7 (`Guid.CreateVersion7()`), generated in the code.** Time-ordered, so SQL Server's clustered index doesn't fragment, and an id never reveals another tenant's row count.
2. Random `Guid` (version 4).
3. `int` identity.

*Recommendation: option 1.* Option 2 fragments the clustered index; option 3 makes ids guessable across tenants and needs a database round trip to know an id.

## Steps

Each step ends with a commit once its verification passes.

| # | Step | Output |
|---|------|--------|
| 0 | Record the decisions | Full-format entries for the agreed proposals and the rewrite of D-019, with `/decision-document` |
| 1 | Milestone 2 carry-over | `PooledConnectionLifetime` on the time.now handler; the zone-alias check (P6) with tests; `TimeNowBaseUrl` validated; unexpected exception types logged at Error with the innermost type recorded; the non-caller-cancellation test; `ITimeProviderClient` docs; D-037's outage arithmetic; plan 02's header |
| 2 | Domain entities | `Company`, `Employee`, `Shift`, `ShiftAuditEntry` in Domain with their invariants: a valid IANA zone, a UTC instant, a clock-out after the clock-in, no second clock-out on a closed shift. Unit tests |
| 3 | Tenant context and EF model | `ITenantContext` (P1); entity configurations for every table, constraint and index in `DATA.md`; global query filters; the `SaveChanges` tenant check (P2); a converter that reads every `DateTime` as UTC |
| 4 | First migration | The `InitialSchema` migration; `dotnet-ef` as a local tool; Development migrates at startup and the fixture migrates (P3); `/health` is `Healthy` locally |
| 5 | Database tests | `Schema`: the filtered unique index refuses a second open shift, the check constraint refuses a clock-out before clock-in, the email is unique per company only, a stale `rowversion` fails, times read back with `Kind=Utc`. `TenantIsolation`: company A can't read B's employees or shifts, can't insert a row for B, can't update or delete B's row, and a missing tenant reads nothing and writes nothing |
| 6 | Docs | `DATA.md` final (status, the raw-answer columns, the audit time, the zone rule), `ARCHITECTURE.md` (tenant context, the two isolation layers), README (`/health` is `Healthy` locally, migrations), `CLAUDE.md` (commands, categories, status), `backend-standards` (`IgnoreQueryFilters()` is never used in `src/`) |
| 7 | Close the milestone | `/complete-milestone` passes, then `milestone-3` is merged into `main` after your approval |

## Verification

Performance tests are out of scope (D-001).

| # | What is checked | How | Why this method |
|---|-----------------|-----|-----------------|
| 0 | Every agreed decision and the D-019 rewrite are in full format | **Agent test:** each entry has the skill's nine fields. **Manual review:** you approve the entries | Decisions are yours |
| 1 | Each carry-over item is fixed | **Unit tests:** an alias answer passes and a different zone still fails; a bad base URL stops startup; a non-caller cancellation is a provider failure. **Agent review:** the doc and log changes | Each is a small, testable behaviour |
| 2 | The entities refuse invalid state | **Unit tests** on each invariant | Pure logic, no database needed |
| 3 | The model matches `DATA.md` | **Agent review** of the generated migration against `DATA.md`'s constraint table; the build is clean | The migration is the readable form of the model |
| 4 | The schema is created the way P3 says | **Integration tests** run on the migrated database; **agent test:** a fresh local database, the API started, `/health` returns `Healthy` | Proves the reviewer's path works end to end |
| 5 | The database enforces the invariants, and tenants can't see or change each other's data | **Integration tests** against a real SQL Server (Testcontainers), `Schema` and `TenantIsolation` | Constraints and filters only exist in a real SQL Server; an in-memory provider would prove nothing |
| 6 | The docs describe what was built | **Agent review:** `DATA.md`, `ARCHITECTURE.md`, the README and `CLAUDE.md` against the code and migration | Docs drifting was every earlier review's top finding |
| 7 | The milestone is complete | `/complete-milestone`, including `code-review` on the model you choose | The standard gate |

## Risks

- **Identity in milestone 5.** ASP.NET Core Identity brings its own user table. *Mitigation:* `Employee` stays our entity; milestone 5 links an Identity user to it (or decides against Identity), so this milestone's schema doesn't depend on that choice.
- **Global query filters and the `SaveChanges` check depend on `ITenantContext` being set.** *Mitigation:* the "no tenant" tests in step 5; milestone 5 sets it from the token in one place.
- **Migrations against the Testcontainers database slow the suite.** *Mitigation:* one container per test run (already the case), migrated once by the fixture.
- **Time.** About two days remain for milestones 3–8. *Mitigation:* no endpoints here; the entities stay minimal (no fields beyond `DATA.md`).

## Done criteria

- [ ] Every proposal is decided.
- [ ] Each agreed decision, and the rewrite of D-019, are in `DECISIONS.md` in full format, and you approved them.
- [ ] Every item deferred to milestone 3 is done or re-deferred with a reason.
- [ ] The `InitialSchema` migration creates every table, constraint and index in `DATA.md`; locally `/health` is `Healthy`.
- [ ] `TenantIsolation` and `Schema` tests pass on a real SQL Server, locally and in CI.
- [ ] Each verification above has passed, or is recorded as deferred with a reason.
- [ ] `/complete-milestone` passes, and `milestone-3` is merged into `main` after your approval.

## Deferred to later milestones

| Finding | Moves to | What to do there |
|---------|----------|------------------|
| Row-level security as a third isolation layer (P2) | Milestone 8, production chapter | Covers raw SQL; not needed while the code uses none |
| Every item deferred to milestones 4–8 by plans 00, 01 and 02 | As listed there | Unchanged by this plan |

## Claude corrections

| # | What Claude got wrong | How it was caught and fixed |
|---|----------------------|-----------------------------|
