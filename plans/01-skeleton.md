# Plan Milestone 01: Skeleton

- **Milestone:** 1, "Skeleton" (`documentation/PROJECT.md`: solution structure, Docker SQL Server, EF Core, health check, CI build)
- **Branch:** `milestone-1`, from `main` after the milestone 0 review fixes were merged
- **Status:** steps 0–8 done (steps 0–1 in a cloud session, 2–8 on your machine, 2026-12-03). Step 9: `/complete-milestone` passed with the review's minor findings fixed. **Done:** merged into `main` with your approval (`1f637a3`)
- **Date:** 2026-12-03

## Goal

A solution that builds, runs against SQL Server and is tested on every push, with no product features yet. After this milestone, milestones 2–4 only add code: the projects, the database connection, the test harness against a real SQL Server and CI already exist. It also builds the time rule into the compiler, so `DateTime.UtcNow` in a clock path fails the build instead of waiting for a review to catch it.

The `grade-me` baseline (2 of 5) said the process is strong and the product is missing, with three days left. So this plan is lean: no step here exists only for the process, and the workflow fixes deferred from milestone 0 are grouped into one step.

## Scope

**In scope**
- Solution structure from `ARCHITECTURE.md`: `TimeClock.Api`, `.Application`, `.Domain`, `.Infrastructure`, `tests/TimeClock.UnitTests`, `tests/TimeClock.IntegrationTests`.
- Shared build settings: target framework, nullable, warnings as errors, central package versions.
- The banned-API analyzer for the time rule, plus a CI check for SQL clock functions.
- SQL Server for local development in Docker (`docker-compose.yml`), with the SA password outside the repo.
- EF Core: an empty `TimeClockDbContext` in Infrastructure, registered in the API. No entities and no migration yet, so nothing creates the `TimeClock` database: `/health` is `Unhealthy` locally until milestone 3's first migration (see correction 5).
- `/health`, including a database check.
- One integration test that starts the API against a real SQL Server (Testcontainers) and checks `/health`.
- CI (D-027): a GitHub Actions workflow that builds and tests on every push and pull request.
- `CLAUDE.md` commands section (D-023) and a short README with local run instructions, including the database.
- Every item deferred to milestone 1 by `plans/00-setup.md` (see "Items deferred to this milestone").

**Out of scope**
- Entities, migrations and tenant isolation (milestone 3).
- `ITimeSource` and the time providers (milestone 2). The health check for the time API is added there.
- Endpoints other than `/health` (milestone 4), auth (milestone 5).
- The React app (milestone 6). Only the rule paths for `web/**` are prepared now (P8).
- Serilog, `ProblemDetails` and the error-handling middleware (milestone 7).

## Items deferred to this milestone

From the "Deferred to later milestones" table in `plans/00-setup.md`. Each is in scope here, or re-deferred with a reason.

| Item | Where in this plan |
|------|--------------------|
| CI build and test (D-027) | Step 7 |
| Banned-clock list incomplete, not enforced at build time | P2, steps 1 and 3 |
| Rule paths for `web/**`, `docker-compose*.yml`, `launchSettings.json` | P8, step 1 |
| `/test` checks "SQL Server running" instead of Docker | Step 1 |
| `/test` fails while required test categories are missing | Exception below |
| D-020's trigger has fired: move the test categories to `documentation/` | Re-deferred (P7): you decided to keep the list in the `test` skill for milestone 1 and revisit it in a later milestone. See "Deferred to later milestones" |
| Agents run tests but are told never to create a file | Step 1 |
| Isolated `appsettings*.json` rule-loading check | Verification 5a |
| `CLAUDE.md` commands (D-023) | Step 8 |
| Verification 4b: a real `/decision-document` run | Step 0: the first decision from this plan is recorded with the skill |

**Exception for `/test` in milestone 1:** all five required categories (`TenantIsolation`, `TimeSourceFailure`, `Dst`, `DoubleClock`, `Concurrency`) are expected to be missing. They arrive in milestones 2–4. A "not ready" verdict caused only by missing required categories doesn't block this milestone's commits or its close. Only missing required categories are excused: every test outside them, such as the `Health` tests, must still pass, and a failing or skipped test blocks.

## Decisions

Written as proposals with a recommendation, then decided by you on 2026-12-03. Each **agreed** decision that adds something new is recorded in full format with `/decision-document` (D-030 onwards) in step 0, before the code it shapes. P7 keeps an existing decision (D-020), so it gets no new entry; only D-020's "Challenged" line is updated. **Recorded (step 0):** P1 is D-030, P2 D-031, P3 D-032, P4 D-033, P5 D-034, P6 D-035, P8 D-036.

**P1. .NET version (agreed).** **Decided: .NET 10, as recommended.**
1. .NET 10 (LTS, supported until November 2028).
2. .NET 8 (LTS). Its support ended in November 2026, so a new product would start on an unsupported runtime.
3. .NET 9 (STS). Also out of support since November 2026.

*Recommendation: .NET 10.* It's the only supported version today. A `global.json` pins the SDK feature band, so CI and your machine build with the same SDK.

**P2. Enforcing the time rule at build time (agreed).** **Decided: option 1, as recommended.**
1. `Microsoft.CodeAnalysis.BannedApiAnalyzers` in every `src/` project, with a `BannedSymbols.txt` (`DateTime.Now`, `DateTime.UtcNow`, `DateTime.Today`, `DateTimeOffset.Now`, `DateTimeOffset.UtcNow`, `TimeProvider.System`, `TimeProvider.GetUtcNow()`, `TimeProvider.GetLocalNow()`), and warnings as errors. Plus a CI step that fails if `src/` contains a SQL clock function (`SYSUTCDATETIME`, `GETUTCDATE`, `GETDATE`, `SYSDATETIME`, `SYSDATETIMEOFFSET`, `CURRENT_TIMESTAMP`), because the analyzer can't see SQL in migrations or `HasDefaultValueSql`.
2. Analyzer only, with no SQL check.
3. No tooling. Rely on the rule and on `code-review` (the current state).

*Recommendation: option 1.* The time rule is the brief's hard constraint, and a build error is a stronger answer in the interview than "the reviewer checks it". The cost is one package, one text file and a `grep` step.
*Edge cases:* the test projects aren't covered, because tests build fixed instants and never write a real clock record. Where `src/` legitimately needs the current time for something that isn't a clock record (for example JWT expiry in milestone 5), that's an explicit `#pragma` with a comment, decided in that milestone, never a quiet exception. Framework code (ASP.NET Core, EF Core) isn't analyzed, which is expected.
*Limitation:* the analyzer catches direct calls, not reflection or a time passed in from outside. The review still checks those.

**P3. Database for integration tests (agreed).** **Decided: Testcontainers, as recommended.**
1. Testcontainers (`Testcontainers.MsSql`): each test run starts its own SQL Server container, the same way locally and in CI.
2. A shared SQL Server: `docker-compose` locally and a service container in CI.
3. SQLite or the EF in-memory provider.

*Recommendation: Testcontainers*, as `ARCHITECTURE.md` already proposes. One setup for local and CI, no state left between runs, and nothing to start by hand. Option 3 is rejected: it doesn't enforce filtered unique indexes, `rowversion` or SQL Server's behaviour under concurrency, which are exactly what the `Concurrency` and `DoubleClock` tests must prove.
*Cost:* Docker must be running, and the SQL Server image (about 1.5 GB) is pulled on the first run. SQL Server images are x64 only, so on an Apple Silicon Mac they run under emulation, more slowly.

**P4. API style (agreed).** **Decided: Minimal APIs, as recommended.**
1. Minimal APIs, grouped per feature (`MapGroup("/api/shifts")`).
2. MVC controllers.

*Recommendation: Minimal APIs.* The API is small (about six endpoints), less code is easier to explain and change live, and it's the current default for new ASP.NET Core APIs. Controllers would only pay off with many endpoints sharing filters. Both keep endpoints thin, as `backend-standards` requires.

**P5. Test libraries (agreed).** **Decided: option 3, xUnit v3 with Shouldly** (against the recommendation). Shouldly gives clearer failure messages for one extra, free package; the xUnit traits the `test` skill relies on are unchanged.
1. xUnit v3 with its built-in `Assert`.
2. xUnit v3 with FluentAssertions. Version 8 needs a paid licence for commercial use, which a product sold as SaaS is.
3. xUnit v3 with Shouldly.
4. NUnit or MSTest.

*Recommendation: option 1.* The `test` skill already relies on xUnit traits (`[Trait("Category", …)]`), and the built-in asserts are enough for this size. One dependency fewer to explain.

**P6. Build settings and package versions (agreed).** **Decided: option 1, as recommended.**
1. `Directory.Build.props` (target framework, `Nullable`, `ImplicitUsings`, `TreatWarningsAsErrors`, the analyzer from P2) and `Directory.Packages.props` (central package versions), at the repo root.
2. Settings repeated in each `.csproj`.

*Recommendation: option 1.* Six projects share the same settings. One place to change a version, and no project can quietly drop the analyzer or warnings as errors.

**P7. Where the required test categories live (agreed: unchanged).** **Decided: option 2, keep the list in the `test` skill for milestone 1** (against the recommendation), and revisit it in a later milestone. D-020 stays; its "Challenged" line is updated to say the move was considered and postponed. The drift risk is accepted for now and re-deferred.
1. Move the list from the `test` skill to `documentation/TESTING.md`. The skill, `code-review` and `complete-mvp` point to it.
2. Keep it in the skill (D-020 as it is).

*Recommendation: option 1.* D-020's own trigger has fired: the list is now referenced from the skill, `code-review`, `complete-mvp` and plan 00 (fifth closing review). Milestones 2–4 are about to write the tests, so this is the last cheap moment to move it. D-020 is rewritten in full format with the new decision.

**P8. Rules for the frontend and config files (agreed).** **Decided: option 1, as recommended**, after a plain-language explanation (you said frontend isn't your area; the rule mainly restates the time rule for the browser).
1. A new short `.claude/rules/frontend-standards.md`, scoped to `web/**`: no browser clock in any request, no timestamp sent to the API, display in the company's zone (D-018), token storage. Add `docker-compose*.yml`, `**/launchSettings.json` and `.env.example` to `security-standards`' `paths:`.
2. Only extend the `paths:` of the two existing rules to cover `web/**` as well.

*Recommendation: option 1.* `backend-standards` is about C# (async, EF Core, `ProblemDetails`), so loading it for React files would mostly add noise, and the browser-clock ban has no home in it today. The new rule is about ten lines.

**Not a decision (follows from the docs):** the `ARCHITECTURE.md` layout, `/health` as the health endpoint, an empty `DbContext` until milestone 3, and a `.slnx` solution file (the .NET 10 default).

## Steps

One commit per step at least, following the git standard. Each commit builds and its tests pass (from step 2 on, when there's something to build).

| # | Step | Output |
|---|------|--------|
| 0 | Record the decisions | Full-format entries in `DECISIONS.md` for P1–P6 and P8 (D-030 onwards), written with `/decision-document`. D-020's "Challenged" line updated for P7 |
| 1 | Workflow fixes deferred from milestone 0 | Banned-clock list completed (`DateTime.Today`, `TimeProvider.System`, SQL clock functions) in `backend-standards`, `CLAUDE.md`, `code-review` and `complete-mvp`. `/test` checks that Docker is running. Both agents allow build output and test artefacts. Frontend rule and rule paths (P8). One commit per item group |
| 2 | Solution scaffold | `global.json`, `Directory.Build.props`, `Directory.Packages.props`, `TimeClock.slnx`, the four `src/` projects with references as in `ARCHITECTURE.md` (Api → Application, Infrastructure; Infrastructure → Application; Application → Domain), the two test projects. `dotnet build` passes with no warnings |
| 3 | Time-rule analyzer | `BannedApiAnalyzers` and `BannedSymbols.txt` wired through `Directory.Build.props` for `src/` only (P2) |
| 4 | Local SQL Server | `docker-compose.yml` with SQL Server 2022, the SA password read from a git-ignored `.env`, a committed `.env.example`. The API's connection string comes from user-secrets or an environment variable, never from `appsettings*.json` |
| 5 | EF Core and health check | `TimeClockDbContext` (empty) in Infrastructure, registered in the API. `/health` runs a database check: `Healthy` when the `TimeClock` database answers, `Unhealthy` (`503`) when it can't be reached or doesn't exist. Locally it stays `Unhealthy` until milestone 3 creates the database (correction 5) |
| 6 | Integration test harness | A `WebApplicationFactory` fixture over a Testcontainers SQL Server (P3). Tests: `/health` is `Healthy` against a real SQL Server, with the fixture creating an empty `TimeClock` database (`EnsureCreated`, no schema; milestone 3 switches it to the migrations); `Unhealthy` with a connection string pointing nowhere. Both tagged `[Trait("Category", "Health")]` |
| 7 | CI | `.github/workflows/ci.yml`: on push and pull request, set up .NET from `global.json`, restore, build (warnings as errors), test (Docker is available on GitHub's Ubuntu runners), and the SQL clock check from P2 |
| 8 | Docs | `CLAUDE.md`: commands section (build, run, test, start the database) and status. A short `README.md`: prerequisites, start the database, set the connection string, run, test. `ARCHITECTURE.md` and `PROJECT.md` updated where the build differs from the proposal |
| 9 | Close the milestone | `/complete-milestone` passes, then `milestone-1` is merged into `main` after your approval |

## Verification

Performance tests are out of scope (D-001).

**Who runs the checks:** every check below is run by an agent, not by you. The local agent (Claude Code on your machine) runs builds, Docker, tests, pushes and `gh`; a subagent runs the searches and diff review in #1. You keep manual review only where the decision or judgment is yours: approving each decision entry (#0), choosing the agent model and approving the merge (#9), and, optionally, reading the README for clarity in milestone 8.

| # | What is checked | How | Why this method |
|---|-----------------|-----|-----------------|
| 0 | Every agreed decision has a full-format entry, and `/decision-document` produces the standard format (verification 4b from milestone 0) | **Agent test:** the local agent runs `/decision-document` for each entry and checks it against the format in the skill. **Manual review:** you read and approve each entry | The skill has never been run for real. A decision is yours to approve. **Result (2026-12-03): agent test passed.** `/decision-document` was run for P1–P6 and P8, giving D-030 to D-036; a script checked that each entry has the skill's nine fields in order. D-020's "Challenged" line was updated for P7. This also closes milestone 0's verification 4b. **Manual review (2026-12-03): you approved D-030 to D-036.** |
| 1 | The workflow fixes are complete and consistent | **Agent test:** a subagent searches the repo for each banned name; every list (`backend-standards`, `CLAUDE.md`, `code-review`, `complete-mvp`) has the same entries. **Agent review:** the same subagent reviews the diff for gaps and wording | Inconsistent lists were the main finding of milestone 0's reviews. A search proves consistency; the wording is a judgment call. **Result (2026-12-03): passed with findings, all fixed.** The subagent found all 11 entries in all four lists and no other incomplete list. It raised 3 minor findings (`code-review` didn't check `frontend-standards`; two docs said the analyzer and CI check already enforce the rule; the frontend rule set token storage before milestone 5 decides it) and 5 nits (double "or", the `.yaml` compose glob, rule text stating future files as facts, a sentence fragment, `.sql` not in `backend-standards`' paths). The last nit needs no change, because SQL clock functions in migrations live in `.cs` files; the other seven were fixed |
| 2 | The solution builds cleanly with the intended structure | **Agent test:** the local agent runs `dotnet build` with no warnings, and `dotnet list reference` per project matches the dependency direction in step 2 (Domain references nothing) | The build is the check. The reference list proves the layering, which the compiler doesn't. **Result (2026-12-03): passed.** With SDK 10.0.404 (pinned in `global.json`, `latestPatch`), `dotnet build TimeClock.slnx` gave 0 warnings and 0 errors, with warnings as errors and `latest-recommended` analysis on. `dotnet list reference`: Domain → nothing; Application → Domain; Infrastructure → Application; Api → Application, Infrastructure. The test references, which the step didn't specify, are UnitTests → Domain, Application and IntegrationTests → Api. `git status` shows no `bin/` or `obj/` |
| 3 | The analyzer blocks the server clock in `src/` and doesn't touch the tests | **Agent test:** the local agent adds `DateTime.UtcNow` to a `src/` file: the build fails with `RS0030`. Add each other banned symbol in turn: same result. Add one to a test project: the build passes. Revert, not committed. CI (step 7) then builds with the same settings | A deliberate violation is the only way to prove the analyzer is active, not just installed. **Result (2026-12-03): passed.** `BannedApiAnalyzers` 5.6.0 is scoped by path: a project gets it when its folder is under the repo's own `src/`, so a clone inside some other `src` folder doesn't pull in the tests. Each of the 6 symbols, planted in turn in Domain, failed the build with `RS0030` and the message from `BannedSymbols.txt`. `DateTime.UtcNow` in Api (Web SDK) failed the same way. `DateTime.UtcNow` in UnitTests built with 0 warnings and 0 errors. The scope property is `True` for all four `src/` projects and `False` for both test projects. The probe files were deleted, and none were committed. The CI half of this check runs in step 7 |
| 4 | The database runs locally without a secret in the repo | **Agent test:** the local agent runs `docker compose up -d` with a `.env` copied from `.env.example`; the container becomes healthy. `git check-ignore .env` names the rule; `git grep` finds no password | Proves both that it works and that the secret stays out of git. **Result (2026-12-03): passed.** The agent started Docker Desktop (engine 29.3.1). `.env` was copied from `.env.example` and given a random password. `docker compose up -d` ran SQL Server 2022 as `timeclock-sqlserver`, which became `healthy` (the healthcheck runs `sqlcmd SELECT 1` inside the container) on port 1433. `git check-ignore -v .env` → `.gitignore:15:.env`. With everything staged, `git grep --cached` found the password 0 times and no `Password=` value. The staged files were only `docker-compose.yml`, `.env.example` and the Api `.csproj`. The API's connection string (`ConnectionStrings:TimeClock`) is in user-secrets (`UserSecretsId` in the Api project), not in `appsettings*.json` or `launchSettings.json` |
| 5a | The security rule loads for `appsettings*.json` on its own (deferred check 3 from milestone 0) | **Agent test:** the local agent starts a headless session (`claude -p`) that reads only `src/TimeClock.Api/appsettings.json`, then checks that session's transcript: `security-standards` loads, `backend-standards` doesn't | Rule loading can only be checked in a real session. This isolates the case milestone 0 couldn't. **Result (2026-12-03): passed.** The `claude` CLI isn't on the PATH, so the agent used the one bundled with the VS Code extension (2.1.334): `claude -p` with only the `Read` tool, told to read `src/TimeClock.Api/appsettings.json` and nothing else. Session `a132c980` made exactly one `Read` call, on that file. Its transcript holds the contents of `security-standards.md` and no mention of `backend-standards` or `frontend-standards`. This closes milestone 0's deferred check 3 |
| 5b | `/health` reflects the database | **Integration test** (step 6), run by the local agent | Needs a real SQL Server to mean anything. **Smoke check (2026-12-03), not the verification itself:** the agent ran the API against the local container: `/health` returned `Unhealthy` `503` both with SQL Server up (no `TimeClock` database yet) and stopped. The first result led to correction 5. The `Healthy` case is proven in step 6 **Result (2026-12-03): passed** through verification 6: `Healthy` (200) with the database, `Unhealthy` (503) when it's unreachable |
| 6 | The test harness uses a real SQL Server | **Integration tests:** the local agent runs `dotnet test`, and the two `/health` tests pass. **Agent test:** `docker ps` during the run shows the Testcontainers SQL Server. `/test` reports 2/2 passed, `Health` with 2 tests, the 5 required categories missing, and the verdict "not ready (missing categories)", which doesn't block under the milestone 1 exception | This harness is what milestones 2–4 build their tenant, concurrency and double-clock tests on **Result (2026-12-03): passed.** `dotnet test` ran both `Health` tests green against a Testcontainers SQL Server (`mssql/server:2022-latest`, seen in `docker ps` during the run and gone after it). `/test` reported 2/2 passed, `Health` with 2 tests, the 5 required categories missing, verdict "not ready (missing categories)", which doesn't block under the exception. Three changes were needed along the way. (1) The .NET 10 SDK no longer runs xUnit v3 through VSTest, so `global.json` opts into Microsoft.Testing.Platform, and the two VSTest packages (`Microsoft.NET.Test.Sdk`, `xunit.runner.visualstudio`) were dropped. (2) The new runner fails a project with zero tests (exit code 8), so `UnitTests` ignores exit code 8 until milestone 2 adds its first test. (3) CA1707 (no underscores in names) is off for test projects only, so test names can read as sentences. The test host runs in the `Testing` environment, so a developer's user-secrets never reach a test run |
| 7 | CI catches failures | **Agent test:** the local agent pushes and checks the runs with `gh run list` / `gh run view`. The first push runs green, and the CI log shows the same 2 `Health` tests run and pass, as on every push. Then, on a throwaway branch: a failing test turns it red, and a `GETUTCDATE()` in `src/` turns it red. The branch is deleted | A CI that has never failed hasn't been shown to check anything **Result (2026-12-03): passed.** The SQL clock grep was first tried locally: no match on clean `src/`, a match on a planted `GETUTCDATE()`. Run 47193897334 on `milestone-1` (commit `ce68dca`) was green on every step, and its log shows the 2 tests passing (UnitTests with zero tests, IntegrationTests with the 2 `Health` tests). On the throwaway branch `ci-red-check`: run 47194193512 with a failing unit test went red at the Test step (`DeliberateFailureTests.cs:6`). Run 47194512935 with `GETUTCDATE()` in `src/TimeClock.Infrastructure/Probe.cs` went red at the SQL clock step, which named the file and line, and skipped the build and tests. The branch was deleted locally and on GitHub. Actions used: `checkout@v7`, `setup-dotnet@v6` (SDK from `global.json`) |
| 8 | The docs let someone run the project from scratch | **Agent test:** the local agent makes a clean clone and follows the README step by step, running only what it says: database up, API on `/health` returns `Unhealthy` (`503`) as the README says it will until milestone 3, tests pass. Your read of the README for clarity is optional, in milestone 8 | The brief grades local run instructions, including database setup **Result (2026-12-03): passed.** The agent cloned `milestone-1` (`05394e7`) from GitHub into a temporary folder and ran only what the README says. It copied `.env` and set a password, and `docker compose up -d` made the container `healthy`. It set the user secret, then ran `dotnet run`: `/health` returned `Unhealthy` 503, as the README says. `dotnet test` passed 2/2, and `--filter-trait "Category=Health"` passed 2/2. `.env` stayed untracked. Your own database had to be stopped first, because `docker-compose.yml` fixes the container name and port 1433, so two clones can't run their databases side by side. That's acceptable for one developer, so it's left as it is. Afterwards the clone and its volume were removed, your database restarted, and your user secret restored. The documented filter was also checked: `Category=Health` selects the 2 tests, and an unknown category selects none |
| 9 | The milestone is complete | `/complete-milestone` checklist, including a `code-review` agent run on the branch. You choose the agent's model and approve the merge | The standard gate for every milestone **Result (2026-12-03): passed, ready to merge.** `code-review` on Opus (your choice) found no important issues, 6 minor and 4 nits. Every check passed. You approved fixing the minor ones before the merge: `TimeProvider.GetUtcNow`/`GetLocalNow` banned (#1); enforcement moved to `Directory.Build.targets` and the analyzer made to fail closed, covering every project except tests, with the CI SQL search widened the same way (#2, #3, which changes D-031's scope with your approval); SQL Server bound to `127.0.0.1` (#4); `PROJECT.md` (#5); this Status line and the ticks (#6); the README port (#8); the `GetDate()` false positive in D-031's limitations (#9). #7 and #10 are deferred below. The review's verdicts are in the D-030 to D-036 Challenged lines. Each fix was tested by planting the violation: `NoWarn` and `TreatWarningsAsErrors=false` in a `.csproj`, a new project in `tools/`, an injected `TimeProvider`, and the LAN address on 1433. Note on drift: verifications 3 and 7 above describe the original `src/`-only scope |

## Risks

- **Time.** Three days left and seven milestones to go. *Mitigation:* nothing in this milestone is product logic; it should take a few hours. If it runs long, step 8's README stays minimal and is finished in milestone 8.
- **Where the code is built.** The cloud session this plan was written in has no .NET SDK, no running Docker, and its network blocks the .NET download. **Decided (2026-12-03): you build and test locally**, on your machine with the .NET 10 SDK and Docker, and CI is the shared check. The cloud environment is left as it is. From step 2 on, every verification that needs a build, SQL Server or Docker is run on your machine or in CI.
- **SQL Server image.** Large, slow to pull, and emulated on Apple Silicon. *Mitigation:* pull it once before the first test run; CI runs on x64. If it's too slow locally, the integration tests still run in CI.
- **The analyzer gets in the way later.** Milestone 5 (JWT expiry) or 7 (logging) may need the current time for something that isn't a clock record. *Mitigation:* an explicit `#pragma` with a comment, decided in that milestone (P2 edge cases).
- **Scope creep from the deferred items.** Ten small workflow items could eat the milestone. *Mitigation:* they're grouped into step 1, and none of them adds a new tool.

## Done criteria

- [x] Every proposal is decided (2026-12-03).
- [x] Each agreed decision has a full-format entry in `DECISIONS.md` (D-030 to D-036), and D-020's "Challenged" line is updated. You approved the entries on 2026-12-03.
- [x] Every item deferred to milestone 1 is done or re-deferred with a reason.
- [x] The solution builds with no warnings, and the analyzer is proven to block the server clock.
- [x] `/health` integration tests pass against a real SQL Server, locally and in CI.
- [x] CI is green on `milestone-1`, and has been shown to fail on a broken test and on a SQL clock function.
- [x] `CLAUDE.md` has the commands, and the README runs the project from a clean clone.
- [x] Each verification above has passed, or is recorded as deferred with a reason.
- [x] `/complete-milestone` passes, and `milestone-1` is merged into `main` after your approval.

## Deferred to later milestones

| Finding | Moves to | What to do there |
|---------|----------|------------------|
| Health check for the time providers | Milestone 2, Time source | Add it to `/health` once `ITimeSource` exists. Decide whether a provider being down makes the API unhealthy or only degraded |
| Current time for non-record uses (JWT expiry, rate limiting) | Closed in milestone 2 | Moot: the analyzer was removed (plan 02, Claude correction 1; D-031 revised). Non-record code uses the server clock through an injected `TimeProvider` |
| Frontend in CI | Milestone 6, Frontend | Add the `web/` build and tests to the CI workflow |
| Move the required test categories to `documentation/` (D-020, P7) | A later milestone, at the latest milestone 8 | You kept the list in the `test` skill for milestone 1. Revisit when milestones 2–4 add the tests; until then the copies in `code-review`, `complete-mvp` and plan 00 can drift |
| How migrations are applied (locally, in tests, in production), and switching the test fixture from `EnsureCreated` to the migrations | Milestone 3, Domain + data | The first migration creates the `TimeClock` database; until then `/health` is `Unhealthy` locally (correction 5) |
| Remove `--ignore-exit-code 8` from `TimeClock.UnitTests.csproj` | Milestone 2, Time source | Added in step 6 because a run with zero tests fails; the first unit test makes it unnecessary |
| `/test` filter syntax | Milestone 2, Time source | The skill says to pass a filter but not how. With Microsoft.Testing.Platform, xUnit filters with `--filter-trait "Category=<name>"`, not VSTest's `--filter`. Minor fix to the skill |
| Pin the SQL Server image to a CU tag in `docker-compose.yml` and the Testcontainers fixture (review #7, D-032) | Milestone 4, Clock in/out API | A floating `2022-latest` could change locking behaviour under the `Concurrency` tests with no commit. Each `Concurrency`/`DoubleClock` test class uses its own database |
| Check that auth and the tenant are attached to the `MapGroup` (D-033 critique) | Milestone 4, Clock in/out API | D-033's edge case relies on it |
| Pin GitHub Actions by commit SHA (review #10) | Milestone 7, Hardening | Major tags can move; `permissions: contents: read` limits the risk until then |
| Every item deferred to milestones 2–8 by `plans/00-setup.md` | As listed there | Unchanged by this plan |

## Claude corrections

| # | What Claude got wrong | How it was caught and fixed |
|---|----------------------|-----------------------------|
| 1 | Started planning milestone 1 from `main` without finding the handover. Reported "no `milestone-1` branch, milestone 1 is next" without noticing the unmerged `milestone-0-review-fixes` branch, which held the milestone 0 review fixes and `.claude/handover.md` | The user said there should be a handover from the other agent. Claude stopped and reverted (deleted its local branch, nothing pushed), read the handover, merged the review fixes at the user's request, and wrote this plan from the handover |
| 2 | The milestone 1 exception for `/test` excused a "not ready" verdict without saying that tests outside the required categories must still pass. The `/health` tests had no category, so the expected `/test` output wasn't defined, and verification 7 didn't say CI runs the tests | The user specified it: the `/health` tests are tagged `Health`, verification 6 states the exact `/test` result, verification 7 checks CI runs the same tests, and the exception excuses only missing required categories (commit `741a412`) |
| 3 | Wrote most verifications as manual tests for the user (builds, Docker, the rule-loading session, CI, the README run), although an agent can run all of them. That would have spent the user's time on checks that need no judgment | The user moved every check to agents and kept manual review only for their own judgments: approving decisions, choosing agent models, approving the merge (commit `f32cc64`) |
| 4 | Step 1's first version had wording gaps: `code-review` wasn't told to check the new frontend rule, two docs claimed build-time enforcement before it exists, the frontend rule settled token storage ahead of milestone 5, and a few sentences were awkward or stated future files as facts | Caught by the verification 1 subagent, not while writing. Fixed in one follow-up commit |
| 5 | The plan required `/health` to be `Healthy` in milestone 1 while also ruling out any migration, so nothing ever created the `TimeClock` database. EF's database check connects to that database, so `/health` could only return `503` | Found in step 5 when the live smoke check returned `503` with SQL Server up. The user pointed out that `503` is the correct answer for an API with no database, so the expectation was wrong, not the check. Chose option 1: no migration in milestone 1; the step 6 fixture creates an empty database; locally `/health` stays `Unhealthy` until milestone 3; steps 5, 6, 8 and verifications 5b and 8 updated |
| 6 | The SQL clock list (written in milestone 0 and completed in step 1) missed `SYSDATETIMEOFFSET()`. The CI pattern's word boundaries mean `SYSDATETIME` doesn't match it, so it slipped past the check | Claude noticed it while writing the CI step and raised it to the user, who chose to add it. It's now in all seven copies (`CLAUDE.md`, `backend-standards`, `code-review`, `complete-mvp`, `ci.yml`, D-031, P2). Tested locally: the new pattern catches a planted `SYSDATETIMEOFFSET()`, and the old one didn't |
| 7 | Steps 3, 4 and 8 left gaps that only the closing review caught. The banned list missed `TimeProvider.GetUtcNow`/`GetLocalNow`, so an injected `TimeProvider` could read the server clock. The analyzer settings sat in `Directory.Build.props`, where a `.csproj` could override them, while D-035 claimed it couldn't. The analyzer's `src/`-only scope failed open for new projects. SQL Server was published on every network interface. Step 8 didn't update `PROJECT.md`, and the plan's Status line went stale | Found by the `code-review` agent (Opus) at the milestone 1 close. Claude confirmed #2 and #5 before reporting. With your approval, all were fixed before the merge, each tested by planting the violation (see verification 9) |
| 8 | P2 and steps 3 and 7 rest on a misreading of the brief: "not the server's clock **for the record**" was taken as a ban on all server-clock use, so the analyzer and the CI SQL search banned it everywhere outside the tests | The user caught it in milestone 2. Fixed there: see plan 02, Claude correction 1, and the revised D-031 |
