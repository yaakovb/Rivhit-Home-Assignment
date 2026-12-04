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
- **D-014, Forgotten clock-outs are flagged:** A shift left open past a threshold is flagged for the company admin (`CompanyAdmin`). The threshold is decided in the plan.
- **D-015, Corrections out of scope for now:** Admin corrections, including an API to fix a forgotten clock-out, are out of scope. A stretch goal if time allows, otherwise a known limitation.
- **D-016, Single button, two endpoints:** The UI shows one button driven by `GET /api/shifts/current`. The backend keeps separate clock-in and clock-out endpoints, so a double click returns `409` instead of clocking in and then straight back out.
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

## D-011: The time zone belongs to the company

- **Date:** 2026-12-02 (rewritten in full on 2026-12-04, milestone 2)
- **Context:** The brief asks for the time from an external API in `Europe/Zurich`, the first customer's zone. Hard-coding Zurich would make a second customer in another country a code change, in a product sold as multi-tenant SaaS.
- **Options considered:**
  1. Store the zone on the company (`Company.TimeZone`, an IANA name) and pass it to `ITimeSource`.
  2. Hard-code `Europe/Zurich` in configuration.
  3. A zone per employee or per site.
- **Decision:** Option 1. `ITimeSource.GetCurrentTimeAsync(zone)` takes the zone as a parameter; nothing in the code names Zurich.
- **Why:** A customer in London is then a data change, not a code change, and the brief's requirement (query the provider for the customer's zone) holds for every customer. A zone per site is more than any customer needs today.
- **Consequences:** Every time request carries the company's zone. An unknown IANA name is rejected as a caller error before any network call, so it can't be mistaken for a provider outage. Tests cover `Europe/London` as well as `Europe/Zurich`.
- **Edge cases:** Changing a company's zone after shifts exist would change how old shifts are displayed; it must be blocked or snapshotted when the company entity is built (milestone 3, D-017's challenge). Zone rules change over time; .NET's time zone data is updated with the runtime.
- **Not doing / limitations:** No zone per site or per employee. A company with sites in several zones is a production-chapter item (D-018).
- **Challenged:** 2026-12-04, code-review (Opus) at the milestone 2 close: keep with notes. Accept only canonical IANA ids when a company is created (milestone 3).

## D-012: One external time provider (time.now), failover-ready

- **Date:** 2026-12-02 (originally "two providers"; changed and rewritten in full on 2026-12-04, milestone 2, P1)
- **Context:** Clock times may come only from an external time API. The original decision was a primary and a failover provider. In milestone 2 a research subagent tested seven providers live (`documentation/TIME_PROVIDERS.md`): only time.now and timeapi.io work without a key, worldtimeapi.org was unreachable, and the providers with clear commercial terms need an account and, past a free tier, a payment line.
- **Options considered:**
  1. time.now primary, timeapi.io (v1) failover: no keys, but timeapi.io's terms are unverified and it returned 502 on 2 of 23 calls.
  2. time.now primary, ipgeolocation.io failover: clear terms, but needs an account and key.
  3. timeapi.io primary, time.now failover.
  4. time.now only, with the code failover-ready.
- **Decision:** Option 4, the user's choice. time.now is the only provider. The providers are an ordered list in configuration, and the `ITimeSource` walks it, so a second provider is one client plus a config entry.
- **Why:** The user didn't want the assignment to open an account or payment line with any provider, and the only free alternative has unverified terms and visible 502s. time.now answers with the UTC instant, the offset and the zone, allows commercial use (with a credit link), needs no key, and had no failures in the test sample. Keeping the code failover-ready keeps the original design one config change away.
- **Consequences:** When time.now is down, every clock action is rejected (D-013) until it's back. The failover path is still built and tested, with two stub providers. The README credits time.now, as its terms require.
- **Edge cases:** A wrong answer (bad zone, bad offset, garbage) counts as a provider failure, like an outage (D-038). A 429 counts as a transient failure (D-037).
- **Not doing / limitations:** No second provider in the assignment. Production needs one with clear terms and an SLA (production chapter; candidates in `TIME_PROVIDERS.md`). time.now states no SLA, no rate limit and no legal entity.
- **Challenged:** 2026-12-04, code-review (Opus) at the milestone 2 close: keep with notes. A single free provider is the weakest point; the production chapter must state it.

## D-013: Reject the clock action when no time is available

- **Date:** 2026-12-02 (rewritten in full on 2026-12-04, milestone 2)
- **Context:** The brief allows clock times only from the external API. Something has to happen when the provider can't answer.
- **Options considered:**
  1. Reject the action (`503`) with a clear message; the employee tries again.
  2. Fall back to the server clock and flag the record.
  3. Queue the action and stamp it when the provider is back.
- **Decision:** Option 1. `ITimeSource` throws `TimeSourceUnavailableException` when every configured provider fails; milestone 4 maps it to `503`.
- **Why:** Option 2 breaks the brief's hard constraint, and a flagged record is still a server-clock record in payroll. Option 3 stamps a later time than the employee pressed, which is wrong for payroll and invisible to them.
- **Consequences:** With one provider (D-012), a time.now outage stops clocking. The UI tells the user to try again. `/health` shows `Degraded` while it lasts (D-039).
- **Edge cases:** A slow provider is cut off by the time budget (D-037) and counts as unavailable. A failure in the middle of a clock-out leaves the shift open, which the forgotten-clock-out flag (D-014) surfaces if it isn't retried.
- **Not doing / limitations:** No offline mode and no manual time entry; admin corrections are out of scope (D-015).
- **Challenged:** 2026-12-04, code-review (Opus) at the milestone 2 close: keep.

## D-017: Every instant is UTC; local time is derived when presenting

- **Date:** 2026-12-02 (rewritten in full on 2026-12-04, milestone 2)
- **Context:** Payroll needs durations and the local calendar day; DST makes local wall-clock time ambiguous (the repeated October hour) or missing (the skipped March hour).
- **Options considered:**
  1. Store and send UTC only (`datetime2`, columns named `...Utc`); derive local time from the instant and `Company.TimeZone`.
  2. Store a `datetimeoffset` plus a separate UTC column (the earlier design).
  3. Store local time.
- **Decision:** Option 1. The provider's answer is converted to a UTC instant at the edge, in the provider client, and only that instant travels further.
- **Why:** One representation, no offset to keep consistent, and durations are plain subtraction of instants. Local time is always derivable, so storing it adds a second truth that can disagree.
- **Consequences:** The provider client accepts only answers with an explicit offset or UTC field, never a bare local time. The raw answer is kept for the audit (stored with the record in milestone 3), without time.now's `client_ip` field.
- **Edge cases:** The repeated October hour: 02:30+02:00 and 02:30+01:00 are different instants, and tests prove both convert correctly (milestone 2, `Dst`). Reading from the database must set `DateTimeKind.Utc` (milestone 3).
- **Not doing / limitations:** No offset stored. A company zone change must be blocked or snapshotted (milestone 3).
- **Challenged:** 2026-12-03, devil's advocate, keep with notes: use a provider answer with an offset (the repeated October hour is ambiguous), set `Kind=Utc` on read, block or snapshot company zone changes, log the provider's raw answer. 2026-12-04, code-review (Opus) at the milestone 2 close: keep. The DST tests cover the repeated and skipped hours in two zones.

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

## D-031: The time rule is enforced by code review, not by tooling

- **Date:** 2026-12-03, revised twice on 2026-12-04
- **Context:** The brief: clock-in and clock-out **records** must take their time from an external API, never "the browser clock or the server's local clock for the record". The first version of this decision misread that as a ban on all server-clock use and enforced it with a banned-API analyzer over every non-test project and a CI search for SQL clock functions (plan 02, Claude correction 1). The first revision replaced it with a type guarantee (an `internal` `TimeReading` constructor); the milestone 2 re-review showed that guarantee didn't hold inside Application, and the user decided against enforcing the rule in code at all. The server clock is allowed, and expected, for everything that isn't a record time: logs, health, token expiry, audit timestamps.
- **Options considered:**
  1. Code review only: the rule is written in `CLAUDE.md` and `backend-standards`, and `code-review` and `complete-mvp` check it.
  2. A type guarantee: move `TimeReading` to Domain with an `internal` constructor, so only Infrastructure and the tests can create one, plus tests.
  3. A banned-API analyzer (everywhere, or scoped to Domain) and a CI search for SQL clock functions (the first version).
- **Decision:** Option 1, the user's choice.
- **Why:** The original enforcement was decided under a false premise (that the server clock is banned everywhere). The type guarantee of the first revision was chosen because it looked easy and quick; the re-review showed it wasn't (it needs `TimeReading` moved to Domain and more plumbing), so it no longer pays for itself before the deadline. With the rule narrowed to one value written in one place, the review that already runs at every milestone close, plus the final `complete-mvp` check, is enough.
- **Consequences:** No analyzer, `BannedSymbols.txt`, CI search or `InternalsVisibleTo`; `TimeReading` stays a public record in Application. Code outside the record path uses the server clock normally (`TimeProvider` injected, so tests can fake it). The milestone 4 clock tests check the behaviour as usual (`TimeSourceFailure`: a failing provider gives `503`).
- **Edge cases:** Audit and `CreatedAt` columns may use the server clock or a SQL default; they're never used for payroll. A record's time is never edited from a client-supplied value (corrections are out of scope, D-015).
- **Not doing / limitations:** Nothing mechanical stops code from giving a record the server's time; a review that misses it would let it through. That's the accepted trade-off.
- **Challenged:** 2026-12-03, code-review (Opus) at the milestone 1 close: keep with notes on the first version. 2026-12-04, code-review (Opus) at the milestone 2 close and its re-run: the type guarantee of the first revision didn't hold inside Application (re-run finding #1); the user then chose review only. 2026-12-04, code-review (Opus) run 4: consistent with the code.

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
- **Context:** Six projects need the same target framework, nullable setting and warnings as errors, and the same package versions.
- **Options considered:**
  1. `Directory.Build.props` and `Directory.Packages.props` at the repo root.
  2. Settings and versions repeated in each `.csproj`.
- **Decision:** Option 1.
- **Why:** One place to change a setting or a version. No project can quietly drop warnings as errors: it's enforced in `Directory.Build.targets`, which is imported after the project file, so a `.csproj` can't override them (added at the milestone 1 close, after the code review showed a `NoWarn` in a `.csproj` could).
- **Consequences:** Project files stay short. Adding a package means adding its version to `Directory.Packages.props`.
- **Edge cases:** The test projects (names ending in `Tests`) get their own settings (`IsTestProject`, `CA1707` off for test names). An `.editorconfig` can still lower a diagnostic's severity; the review checks for that.
- **Not doing / limitations:** No per-project version overrides unless there's a stated reason.
- **Challenged:** 2026-12-03, code-review (Opus) at the milestone 1 close: keep with notes. A `.csproj` could override the props, so the enforcement moved to `Directory.Build.targets` (done). 2026-12-04: the time-rule analyzer was removed (D-031 revision).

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
- **Not doing / limitations:** No frontend linting for the time rule; the rule and code review cover it.
- **Challenged:** 2026-12-03, code-review (Opus) at the milestone 1 close: keep.

## D-037: One retry on a transient failure, within a 4-second budget

- **Date:** 2026-12-04
- **Context:** With one provider (D-012), failover can't act as the retry any more, so a single dropped request would reject a clock-in. Milestone 0's review also found that "limited retry" had been dropped from `ARCHITECTURE.md` without a decision.
- **Options considered:**
  1. One retry on a transient failure, then the next provider (today: "time unavailable"); 2 s per attempt, 4 s in total; a circuit breaker per provider. With `Microsoft.Extensions.Http.Resilience`.
  2. No retry: one attempt, then "time unavailable".
  3. Hand-written timeout and try/catch, no circuit breaker.
- **Decision:** Option 1.
- **Why:** One retry absorbs a network blip, and the budget still bounds the wait for an employee standing at the clock. The circuit breaker stops every request paying the timeouts during an outage. The package is the standard for `HttpClient`, and with a second provider it gives "retry once, then fail over" with no code change.
- **Consequences:** One package. Its internals use the system `TimeProvider` for timeouts, which is fine: that isn't a record time (D-031).
- **Edge cases:** Transient means a network error, a 5xx, a 429 or a timeout. A wrong answer (D-038) is not retried. Retries count toward the circuit breaker, so it needs 10 attempts in 30 s, half of them failing, before it opens: with one provider an open circuit means a `503` for everyone, so two network blips must not open it. The cost: an outage that returns errors opens the circuit after about 5 clock actions (two failed attempts each); one where requests hang takes about 10, each waiting the full 4 s, because the total limit cancels the retry and the breaker doesn't count that. With fewer actions than that in 30 s, the circuit never opens and each action simply waits its 4 s. The options are checked at startup against the package's own rules (total timeout above the attempt timeout, attempt timeout at most 15 s). The retried answer is at most about 2 s later than the first attempt would have been, within the network-delay limitation below.
- **Not doing / limitations:** The recorded time is when the provider answered, up to the budget after the button press. No compensation for network latency. The time limit doesn't cover a slow response body (D-041).
- **Challenged:** 2026-12-04, code-review (Opus) at the milestone 2 close: keep with changes. Less sensitive breaker with one provider and a stricter options check (done); the slow-body gap is accepted in D-041. Re-run 4, 2026-12-04: keep; the hanging-outage arithmetic (about 6 actions, relies on a 0.5 ratio) is deferred to milestone 3.

## D-038: Each provider answer is checked on its own

- **Date:** 2026-12-04
- **Context:** A provider can answer with a wrong zone, a missing offset or garbage. Milestone 0's review asked for a plausibility bound and a decision on skew between providers.
- **Options considered:**
  1. Check each answer on its own: it parses, its zone equals the requested zone, it carries an explicit offset or UTC field, and that offset is the one the IANA rules give for that zone at that instant.
  2. Also ask a second provider and reject on disagreement.
  3. Compare against the server clock.
- **Decision:** Option 1.
- **Why:** The offset check catches the dangerous case (a wrong zone or wrong DST offset) without a second call. Option 2 needs a second provider (D-012) and doubles latency. Option 3 treats the server clock as the reference, though the brief distrusts it for records, and needs a tolerance to tune; it is a reasonable production addition (log a warning on a large drift) but adds nothing to the record's correctness.
- **Consequences:** Any failed check is a provider failure: the next provider is tried, and with none left the action is rejected (D-013). So is anything else that goes wrong inside a provider call (an unreadable body, a duplicate JSON key, the pipeline's own rejections); only the caller's own cancellation propagates.
- **Edge cases:** Skew between two answers can make a clock-out's time not later than its clock-in's; the database check `ClockOutUtc > ClockInUtc` rejects it, and milestone 4 decides the response.
- **Not doing / limitations:** An answer that is wrong by minutes but self-consistent isn't detected. The offset check uses the server's own time-zone data: if a country changes its DST rules at short notice and the provider updates before our runtime does, every clock action in that zone is rejected until the runtime is updated.
- **Challenged:** 2026-12-04, code-review (Opus) at the milestone 2 close: keep with notes. A server-clock skew warning is now possible (not a record time); the check relies on the server's own time-zone data (added under limitations).

## D-039: `/health` reports a time-provider outage as `Degraded`

- **Date:** 2026-12-04
- **Context:** Milestone 1 deferred a time-provider check in `/health`. The question is what a provider outage means for the API's health.
- **Options considered:**
  1. `Degraded` (HTTP 200), from the last call's result (an open circuit shows as a failed call), without calling the provider on each probe.
  2. `Unhealthy` (503) when no provider answers.
  3. A live provider call on every probe.
- **Decision:** Option 1. The database stays the only cause of `Unhealthy`.
- **Why:** During an outage, clocking is rejected by design (D-013) but everything else still works, so a load balancer must not pull the instance. `Degraded` makes the outage visible to monitoring. Option 3 spends the provider's quota on probes.
- **Consequences:** `/health` shows provider state only after at least one call; before any call it reports `Healthy`, so "never called" and "last call succeeded" look the same.
- **Edge cases:** The circuit breaker's open state reports `Degraded` until a call succeeds again.
- **Not doing / limitations:** No separate readiness and liveness endpoints.
- **Challenged:** 2026-12-04, code-review (Opus) at the milestone 2 close: keep. Wording fixed: an open circuit shows as a failed call.

## D-040: Tests never call the time provider

- **Date:** 2026-12-04
- **Context:** The failure modes that matter (timeouts, garbage, a wrong zone, the DST hours) can't be produced on demand by a real provider, and a provider outage must not turn CI red.
- **Options considered:**
  1. Stub `HttpMessageHandler`s replaying recorded real answers, plus an opt-in live smoke test run locally.
  2. Stubs only; no test ever calls the provider.
  3. A stub HTTP server (WireMock.Net).
  4. Call the real provider in CI.
- **Decision:** Option 2, the user's choice.
- **Why:** Every test is deterministic and offline, and the provider's quota is never spent by tests. A stub handler needs no extra package.
- **Consequences:** The tests run the real parsing and resilience pipeline against fixed answers, including edited copies for the failure and DST cases.
- **Edge cases:** The recorded answers come from the research (`TIME_PROVIDERS.md`) and the live spot-checks of 2026-12-03.
- **Not doing / limitations:** Nothing in the test suite notices if time.now changes its format. In production, strict parsing turns that into a provider failure (`503` on clocking, `Degraded` on `/health`), never a wrong time.
- **Challenged:** 2026-12-04, code-review (Opus) at the milestone 2 close: keep. An opt-in live test outside CI stays optional.

## D-041: The time limit doesn't cover a slow response body

- **Date:** 2026-12-04
- **Context:** The milestone 2 review found that the D-037 limits (2 s per attempt, 4 s in total) cover the request up to the response headers. `HttpClient` reads the body after the resilience handler returns, so only `HttpClient.Timeout` (default 100 s) bounds it.
- **Options considered:**
  1. Accept it as a known limitation.
  2. Set `HttpClient.Timeout` just above the total limit, or wrap the whole call in a linked cancellation with the total limit, and add a stalled-body test.
- **Decision:** Option 1, the user's choice.
- **Why:** It needs a provider that sends its headers quickly and then stalls the body of a response under 1 KB. That's an esoteric failure, unlikely from a CDN-fronted JSON API, and not worth the time before the deadline.
- **Consequences:** In that case a clock action can wait up to 100 s before it fails, and the failure isn't counted by the retry or the circuit breaker.
- **Edge cases:** A provider that never sends headers is still bounded by the 4 s limit (tested).
- **Not doing / limitations:** Option 2 is a production-chapter item: a one-line fix plus a test.
- **Challenged:** 2026-12-04, code-review (Opus) run 4: consistent with the code.
