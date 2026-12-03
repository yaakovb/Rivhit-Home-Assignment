# Decisions

The main decisions made in this project: the alternatives we considered, why we chose what we chose, edge cases, what we chose not to do, and known limitations.

A **decision** is a real choice between alternatives that shapes the product or how we work. A **correction** fixes something Claude got wrong or missed, and it's logged in the plan's "Claude corrections" section instead. A change to the core docs or a plan usually signals a decision, and a change only in code usually signals a correction, but that's a hint, not a rule.

---

## Recorded briefly (setup phase and milestone 0)

These are short on purpose, so that milestone 0's time goes into the product. Each is rewritten in the full format in the milestone that builds it, and the process decisions in milestone 8 (D-026). New decisions from milestone 1 on are written in the full format straight away.

- **D-002, AI setup structure:** We work with Claude Code through rules, skills and agents, all described in `documentation/AI_DEVELOPMENT_GUIDE.md`, which replaced the earlier `SKILLS.md`. Skills for running the app locally and for migrations are dropped for now.
- **D-003, Where rules live:** General rules (`plan-standard`, `git-standard`) go in `CLAUDE.md`. Code-specific rules (`backend-standards`, `security-standards`) go in `.claude/rules/`, each scoped to matching file paths.
- **D-004, `CLAUDE.md` over `AGENTS.md`:** The brief names `CLAUDE.md`, and it's the file Claude Code reads first. `AGENTS.md` only matters if other AI tools are used, and they aren't.
- **D-005, Workflow:** Each milestone goes plan → identify decisions → record → build/test/commit → `complete-milestone`, whose `code-review` run also critiques the decisions. Before submission: `complete-mvp` → `grade-me`, repeated until no red flags are left. The devil's advocate was a workflow step until milestone 0 (D-026). Its full output was never kept, only a one-line memo in the decision's "Challenged" field.
- **D-006, Decision vs. correction:** A decision is a choice between alternatives and goes in this file. A correction fixes something Claude got wrong or missed, and goes in the plan's "Claude corrections" section. Where the change lands (docs or plan vs. code) is a hint, not a rule. We judge by substance.
- **D-007, Verification for every step:** Each plan step states what is checked and how: unit tests, integration tests, agent review, manual review or a manual test.
- **D-008, Git standard:** One logical change per commit, one branch per milestone, docs updated in the same commit as the code they describe, and a `Co-Authored-By: Claude` trailer on AI-assisted commits.
- **D-009, Roles belong to the architecture:** The role model is defined in `ARCHITECTURE.md`, not in the security standard. The standard only requires that every endpoint checks authorization on the server.
- **D-010, Private repo:** The repo stays private and is shared with the reviewer only after the `grade-me` loop is done.
- **D-011, Time zone per company:** The time zone is stored on the company (`Company.TimeZone`), not hard-coded. The interface is `ITimeSource`, not tied to Zurich. The first customer uses `Europe/Zurich`, and a customer in London would be a data change, not a code change.
- **D-012, Two time providers:** A primary and a failover. If a call to one fails, we switch to the other. The exact providers are chosen during development.
- **D-013, Reject when no time is available:** If both providers fail, the clock action is rejected (`503`). We never fall back to the server clock.
- **D-014, Forgotten clock-outs are flagged:** A shift left open past a threshold is flagged for the company admin (`CompanyAdmin`). The threshold is decided in the plan.
- **D-015, Corrections out of scope for now:** Admin corrections, including an API to fix a forgotten clock-out, are out of scope. A stretch goal if time allows, otherwise a known limitation.
- **D-016, Single button, two endpoints:** The UI shows one button driven by `GET /api/shifts/current`. The backend keeps separate clock-in and clock-out endpoints, so a double click returns `409` instead of clocking in and then straight back out.
- **D-017, UTC only:** Every instant is stored (`datetime2`, columns named `...Utc`) and sent over the API as UTC. No offset is stored or sent, because local time is derived when presenting, from the instant plus `Company.TimeZone`. This replaces the earlier design, which stored a `datetimeoffset` plus a separate UTC column. *Challenged 2026-12-03, keep with notes: use a provider answer with an offset (the repeated October hour is ambiguous), set `Kind=Utc` on read, block or snapshot company zone changes, log the provider's raw answer.*
- **D-018, Display time zone comes from the company:** The UI shows times in the company's time zone, returned by the API, and formats them with the browser's locale. The browser's own time zone is never used, for display or for records, so the employee and the company admin see the same times. A company with sites in several time zones would need the zone moved to a site. That's a production-chapter item.
- **D-019, Update the shift row, with an audit trail (not append-only):** Clock-out updates the existing `Shift` row, protected by `rowversion`, and every change to a shift writes a `ShiftAuditEntry` with before and after values. Shifts are never hard-deleted. We rejected append-only clock events: they guarantee history can't be rewritten, but every report would have to pair clock-in and clock-out events, which is harder to query and to explain.
- **D-021, No type suffixes in tool names:** Rules, skills and agents are named without `-rule`, `-skill` or `-agent`, because the folder already says what each is (`/devil-advocate`, `code-review`, `backend-standards.md`).
- **D-022, Agents are read-only by instruction, not enforcement:** Both agents can use Read, Grep, Glob and Bash. Bash can't be narrowed to specific commands in an agent's tool list, so read-only is stated in the instructions only. Rejected: no Bash, project deny rules (they also block the main session), and a per-agent allowlist hook (an extra script). Known limitation.
- **D-023, What `CLAUDE.md` holds:** A short project summary, the time rule, the workflow, the plan and git standards, and a map of the repo. Build, run and test commands are added in milestone 1, when the solution exists.
- **D-024, Plan file names and titles:** Plans are `plans/NN-short-name.md` with no milestone prefix, titled `Plan Milestone NN: <name>`.
- **D-025, The user picks each agent run's model:** Before every agent run, Claude asks whether to use Fable or Opus, and recommends one for `code-review` based on the scope. The agents default to Opus.
- **D-026, Ship the product before polishing the process:** After the `grade-me` baseline (2 of 5: strong process, no code with 2.5 days left), the devil's advocate was dropped as a workflow step. Decisions are still critiqued manually by the user when they're proposed and approved; the `code-review` agent checks them again at each milestone's close, and `/devil-advocate` stays available on request. The full-format rewrites move out of milestone 0: each decision is rewritten in the milestone that builds it, and the process decisions in milestone 8. New decisions are written in the full format from milestone 1 on. Rejected: challenging and rewriting every decision before any code (the original milestone 0 plan).
- **D-027, Workflow enforcement: CI only:** A CI run (GitHub Actions) builds and runs the tests on every push, set up in milestone 1. Everything else in the workflow stays in `CLAUDE.md`, the skills and the checklists. Rejected: hooks and analyzers that force workflow steps, because they cost time before the deadline, and the judgment steps (plans, decisions, reviews) can't be checked by a tool anyway. This doesn't cover code analyzers for the time rule, which are decided in milestone 1.
- **D-028, Milestone vs. MVP:** A *milestone* is a stage of the project (milestone 0, Setup, to milestone 8, Docs & submission). The *MVP* is the product we deliver at the end. `/complete-milestone` closes each milestone and `/complete-mvp` checks the whole product once. Plans are titled `Plan Milestone NN` and branches are named `milestone-N`. Until this decision, the docs and branches called milestones "MVP N", and commits made before it still do.
- **D-029, Minor findings don't block a milestone:** `/complete-milestone` fails a check only on something that matters: a step not done, failing tests, an important review finding, a missing decision entry, or unpushed work. Minor findings and nits are listed in the report and carried into the next milestone's plan, instead of another round of review. Rejected: every finding blocks the gate, which turned milestone 0's close into a loop of ever-smaller wording fixes.

---

## D-001: Performance testing is out of scope

- **Date:** 2026-12-02
- **Context:** The verification options in `plan-standard` included performance tests. The deadline is 6 Dec 2026, and the brief focuses on correct, trustworthy data, multi-tenancy and the external-time constraint, not on throughput.
- **Options considered:**
  1. Load-test the clock endpoints (e.g. with k6 or NBomber).
  2. A single smoke load test.
  3. No performance tests.
- **Decision:** Option 3. Performance tests are out of scope.
- **Why:** For a time clock, the main risk under load is wrong data when requests arrive at the same moment, such as a double clock-in. That's a correctness problem, and the integration tests for concurrent clock events cover it. Throughput and latency numbers wouldn't change any design choice at this stage, and the time is better spent on correctness and documentation.
- **Consequences:** We have no measured throughput or latency. This includes the extra time each clock event takes while it waits for the external time API.
- **Edge cases:** Concurrent clock-ins for the same employee are still tested, as a correctness test in `test`, not as a performance test.
- **Not doing / limitations:** No load tests, benchmarks or capacity numbers. This gap goes in the production chapter.

## D-020: The required test categories stay in the `test` skill for now

- **Date:** 2026-12-03
- **Context:** `.claude/skills/test/SKILL.md` lists the five required test categories (`TenantIsolation`, `TimeSourceFailure`, `Dst`, `DoubleClock`, `Concurrency`). That list is development content: it will change as the product grows, and it arguably belongs in `documentation/` rather than in a tool's instructions.
- **Options considered:**
  1. Keep the list in the skill.
  2. Move it to a document (for example a testing section in `documentation/`) and have the skill point to it.
- **Decision:** Option 1. The categories stay in the `test` skill.
- **Why:** To avoid scope creep in milestone 0. A new testing document is one more file to write, review and keep in sync, before there's any code or test to describe. The list is short and currently has a single reader, the skill.
- **Consequences:** Changing a required category means editing the skill. Anyone looking for the testing strategy in `documentation/` won't find the list there.
- **Edge cases:** If the categories start being referenced elsewhere (a plan, `complete-milestone`, the README), two copies could drift apart. That's the signal to move the list to `documentation/`.
- **Not doing / limitations:** No separate testing document for now. Known limitation: the list probably belongs in `documentation/`, and should move there once it grows or gains a second reader.
- **Challenged:** 2026-12-03, keep with notes: the trigger has fired, because the categories are referenced in `code-review`, `complete-mvp` and plan 00. Move the list to `documentation/` in milestone 1. *Revisited 2026-12-03 (milestone 1 plan, P7):* the user kept the list in the skill for milestone 1 and postponed the move to a later milestone, at the latest milestone 8. The drift risk is accepted until then.

## D-030: Target .NET 10

- **Date:** 2026-12-03
- **Context:** Milestone 1 creates the solution, so a runtime has to be chosen. The product is meant to run in production for paying customers.
- **Options considered:**
  1. .NET 10 (LTS, supported until November 2028).
  2. .NET 8 (LTS, out of support since November 2026).
  3. .NET 9 (STS, out of support since November 2026).
- **Decision:** Option 1, .NET 10. A `global.json` pins the SDK feature band.
- **Why:** It's the only supported version today. Starting a new product on an unsupported runtime would be a production-chapter red flag on day one.
- **Consequences:** Every machine building the code (the user's machine, CI) needs the .NET 10 SDK. We get the current defaults, such as `.slnx` solution files.
- **Edge cases:** A newer SDK patch on a developer machine is allowed by the `global.json` roll-forward, so a patch release doesn't break the build.
- **Not doing / limitations:** No multi-targeting. Libraries that lag behind .NET 10 would have to be replaced, not worked around.
- **Challenged:** 2026-12-03, code-review (Opus) at the milestone 1 close: keep.

## D-031: Enforce the time rule at build time with a banned-API analyzer and a CI SQL check

- **Date:** 2026-12-03
- **Context:** The brief's hard constraint is that clock records never use the server's clock. Until now it was enforced only by the rules and the `code-review` agent. D-027 left code analyzers for the time rule open for milestone 1.
- **Options considered:**
  1. `Microsoft.CodeAnalysis.BannedApiAnalyzers` in every `src/` project with warnings as errors, plus a CI step that fails on SQL clock functions in `src/`.
  2. The analyzer only.
  3. No tooling: the rule and `code-review` only.
- **Decision:** Option 1. `BannedSymbols.txt` bans `DateTime.Now`, `DateTime.UtcNow`, `DateTime.Today`, `DateTimeOffset.Now`, `DateTimeOffset.UtcNow`, `TimeProvider.System`, `TimeProvider.GetUtcNow()` and `TimeProvider.GetLocalNow()`. CI fails if `src/` contains `SYSUTCDATETIME`, `GETUTCDATE`, `GETDATE`, `SYSDATETIME`, `SYSDATETIMEOFFSET` or `CURRENT_TIMESTAMP`.
- **Why:** A build error can't be missed or argued with, unlike a review comment. The analyzer can't see SQL in migrations or `HasDefaultValueSql`, so a simple `grep` covers that gap. The cost is one package, one text file and one CI step.
- **Consequences:** Any non-test code that needs the current time must go through `ITimeSource` or an explicit, commented `#pragma`. The rule is now checked on every build, locally and in CI. Scope widened at the milestone 1 close (code review): the analyzer applies to every project except the test projects, so a new project anywhere fails closed, and the CI search covers every `.cs` and `.sql` file outside `tests/`. It's wired in `Directory.Build.targets`, so a project file can't remove it with `NoWarn`.
- **Edge cases:** Test projects aren't covered, because tests build fixed instants and never write a real clock record. A non-record need for the current time (JWT expiry, rate limiting) is decided in the milestone that needs it, as an explicit `#pragma`. Framework code isn't analyzed.
- **Not doing / limitations:** The analyzer catches direct calls only, not reflection or a time passed in from outside; the review still covers those. The SQL check is a text search, so it can be fooled by unusual formatting, and its case-insensitive whole-word match also flags a C# name such as `GetDate()` (a false positive; rename it). An `.editorconfig` severity or `[SuppressMessage]` can still silence RS0030; the review and `complete-mvp` search for those.
- **Challenged:** 2026-12-03, code-review (Opus) at the milestone 1 close: keep with notes. Ban `TimeProvider.GetUtcNow` and `GetLocalNow` (done); make the analyzer's scope fail closed (done: every project except tests); treat any RS0030 suppression as a review finding (done); the grep can flag C# names like `GetDate()` (noted under limitations).

## D-032: Integration tests run against SQL Server in Testcontainers

- **Date:** 2026-12-03
- **Context:** The tests that matter most (tenant isolation, double clock-in, concurrency) depend on SQL Server's own behaviour, so they need a real database. `ARCHITECTURE.md` proposed Testcontainers.
- **Options considered:**
  1. Testcontainers (`Testcontainers.MsSql`): each run starts its own SQL Server container.
  2. A shared SQL Server: `docker-compose` locally, a service container in CI.
  3. SQLite or the EF Core in-memory provider.
- **Decision:** Option 1, Testcontainers.
- **Why:** The same setup works locally and in CI, with nothing to start by hand and no state left between runs. Option 3 doesn't enforce filtered unique indexes, `rowversion` or SQL Server's concurrency behaviour, which are exactly what the tests must prove.
- **Consequences:** Docker must be running wherever the tests run. GitHub's Ubuntu runners have it. The first run pulls the SQL Server image (about 1.5 GB).
- **Edge cases:** If Docker isn't running, `/test` reports an environment problem, not test failures. SQL Server images are x64 only, so on Apple Silicon they run under emulation, more slowly.
- **Not doing / limitations:** No in-memory test database, even for speed. Integration tests are slower than unit tests; logic that doesn't need the database is tested with unit tests.
- **Challenged:** 2026-12-03, code-review (Opus) at the milestone 1 close: keep with notes. Pin the SQL Server image tag before milestone 4; the `Concurrency` and `DoubleClock` tests each use their own database.

## D-033: Minimal APIs, grouped per feature

- **Date:** 2026-12-03
- **Context:** The skeleton sets the style every endpoint will follow. The API is small, and it must be easy to explain and change live in the interview.
- **Options considered:**
  1. Minimal APIs, grouped per feature (`MapGroup("/api/shifts")`).
  2. MVC controllers.
- **Decision:** Option 1, Minimal APIs.
- **Why:** About six endpoints, so less ceremony means less code to read and change. It's the current default for new ASP.NET Core APIs. Controllers mainly pay off with many endpoints that share filters.
- **Consequences:** Endpoints are thin functions that call application services, as `backend-standards` requires. Validation and authorization are attached per group or per endpoint.
- **Edge cases:** Shared behaviour (authorization, rate limiting, the tenant) is attached to the route group, so a new endpoint in the group can't miss it.
- **Not doing / limitations:** No controllers or MVC filters. If the API grew a lot, endpoint files would need a clear per-feature structure to stay readable.
- **Challenged:** 2026-12-03, code-review (Opus) at the milestone 1 close: keep. Check in milestone 4 that auth and the tenant are attached to the `MapGroup`.

## D-034: xUnit v3 with Shouldly for tests

- **Date:** 2026-12-03
- **Context:** The test projects need a framework and an assertion style. The `test` skill already relies on xUnit traits (`[Trait("Category", …)]`) for the required test categories.
- **Options considered:**
  1. xUnit v3 with its built-in `Assert`.
  2. xUnit v3 with FluentAssertions (version 8 needs a paid licence for commercial use).
  3. xUnit v3 with Shouldly.
  4. NUnit or MSTest.
- **Decision:** Option 3, xUnit v3 with Shouldly. Claude recommended option 1; the user chose Shouldly.
- **Why:** Shouldly gives clearer failure messages, which helps when a test fails in CI or live in the interview, for one extra package with a free licence. xUnit keeps the trait convention the `test` skill already uses.
- **Consequences:** One more test dependency. Tests read as `result.ShouldBe(expected)`.
- **Edge cases:** Required categories are still marked with `[Trait("Category", "<name>")]`, unchanged.
- **Not doing / limitations:** No FluentAssertions, because of its commercial licence.
- **Challenged:** 2026-12-03, code-review (Opus) at the milestone 1 close: keep.

## D-035: Shared build settings and central package versions

- **Date:** 2026-12-03
- **Context:** Six projects need the same target framework, nullable setting, warnings as errors and the time-rule analyzer (D-031), and the same package versions.
- **Options considered:**
  1. `Directory.Build.props` and `Directory.Packages.props` at the repo root.
  2. Settings and versions repeated in each `.csproj`.
- **Decision:** Option 1.
- **Why:** One place to change a setting or a version. No project can quietly drop the analyzer or warnings as errors: they're enforced in `Directory.Build.targets`, which is imported after the project file, so a `.csproj` can't override them (added at the milestone 1 close, after the code review showed a `NoWarn` in a `.csproj` could).
- **Consequences:** Project files stay short. Adding a package means adding its version to `Directory.Packages.props`.
- **Edge cases:** The test projects (names ending in `Tests`) are the only ones exempt from the analyzer. An `.editorconfig` can still lower a diagnostic's severity; the review checks for that.
- **Not doing / limitations:** No per-project version overrides unless there's a stated reason.
- **Challenged:** 2026-12-03, code-review (Opus) at the milestone 1 close: keep with notes. A `.csproj` could override the props, so the enforcement moved to `Directory.Build.targets` (done).

## D-036: A frontend rule, and the security rule covering config files

- **Date:** 2026-12-03
- **Context:** Both scoped rules load only for C# and `appsettings*.json`. So nothing reminded Claude of the time rule in the browser, or of secrets in `docker-compose*.yml` and `launchSettings.json` (milestone 0 deferred item).
- **Options considered:**
  1. A new short `.claude/rules/frontend-standards.md` scoped to `web/**`, and add `docker-compose*.yml`, `**/launchSettings.json` and `.env.example` to `security-standards`' paths.
  2. Extend the two existing rules' paths to `web/**` as well.
- **Decision:** Option 1.
- **Why:** `backend-standards` is about C# (async, EF Core, `ProblemDetails`), so loading it for React files would mostly be noise. The browser-clock ban had no home for frontend files. The new rule is about ten lines and mainly restates the time rule for the browser.
- **Consequences:** Three scoped rules instead of two. `CLAUDE.md` and `AI_DEVELOPMENT_GUIDE.md` list the new rule.
- **Edge cases:** The frontend rule covers display too: times are shown in the company's zone (D-018), never the browser's.
- **Not doing / limitations:** No frontend linting for the time rule; the browser has no analyzer equivalent in this milestone.
- **Challenged:** 2026-12-03, code-review (Opus) at the milestone 1 close: keep.
