# Decisions

The main decisions made in this project: the alternatives we considered, why we chose what we chose, edge cases, what we chose not to do, and known limitations.

A **decision** is a real choice between alternatives that shapes the product or how we work. A **correction** fixes something Claude got wrong or missed, and it's logged in the plan's "Claude corrections" section instead. A change to the core docs or a plan usually signals a decision, and a change only in code usually signals a correction, but that's a hint, not a rule.

## Index

Start with the time rule and tenancy: [D-012](#d-012-one-external-time-provider-timenow-failover-ready), [D-013](#d-013-reject-the-clock-action-when-no-time-is-available), [D-031](#d-031-the-time-rule-is-enforced-by-code-review-not-by-tooling), [D-043](#d-043-tenant-isolation-by-ef-core-query-filters-only-for-now), [D-065](#d-065-a-correction-is-an-audited-admin-statement-the-one-exception-to-the-time-rule).

- **Time rule and time source:** [D-011](#d-011-the-time-zone-belongs-to-the-company), [D-012](#d-012-one-external-time-provider-timenow-failover-ready), [D-013](#d-013-reject-the-clock-action-when-no-time-is-available), [D-017](#d-017-every-instant-is-utc-local-time-is-derived-when-presenting), [D-018](#d-018-times-are-shown-in-the-companys-time-zone-never-the-browsers), [D-031](#d-031-the-time-rule-is-enforced-by-code-review-not-by-tooling), [D-037](#d-037-one-retry-on-a-transient-failure-within-a-4-second-budget), [D-038](#d-038-each-provider-answer-is-checked-on-its-own), [D-039](#d-039-health-reports-a-time-provider-outage-as-degraded), [D-040](#d-040-tests-never-call-the-time-provider), [D-041](#d-041-the-time-limit-doesnt-cover-a-slow-response-body), [D-045](#d-045-audit-entries-take-their-time-from-the-server-clock), [D-046](#d-046-a-companys-time-zone-is-fixed-when-the-company-is-created), [D-047](#d-047-a-time-zone-alias-in-the-providers-answer-stays-a-provider-failure), [D-048](#d-048-the-providers-raw-answer-is-kept-in-the-audit-entry), [D-051](#d-051-a-provider-time-that-isnt-after-the-last-recorded-one-gets-503), [D-065](#d-065-a-correction-is-an-audited-admin-statement-the-one-exception-to-the-time-rule)
- **Clocking and shifts:** [D-014](#d-014-an-open-shift-is-flagged-as-a-forgotten-clock-out-after-12-hours), [D-015](#d-015-forgotten-clock-outs-are-corrected-by-an-admin-built-in-milestone-5), [D-016](#d-016-one-button-in-the-ui-two-endpoints-and-409-on-a-double-click), [D-019](#d-019-clock-out-updates-the-shift-row-with-an-audit-trail-not-append-only), [D-052](#d-052-a-deactivated-employee-gets-403-on-every-shift-endpoint), [D-053](#d-053-the-shift-history-is-paged), [D-054](#d-054-current-returns-200-with-the-clock-state-even-when-not-clocked-in), [D-069](#d-069-an-employees-month-shifts-and-total-time-computed-on-the-server-in-the-companys-zone), [D-075](#d-075-durations-are-whole-seconds-truncated-and-a-months-total-is-the-sum-of-its-rows)
- **Tenancy and data:** [D-042](#d-042-the-tenant-comes-from-an-itenantcontext), [D-043](#d-043-tenant-isolation-by-ef-core-query-filters-only-for-now), [D-044](#d-044-the-app-applies-migrations-at-startup-in-every-environment), [D-049](#d-049-int-identity-primary-keys), [D-055](#d-055-application-uses-ef-core-directly-through-itimeclockdbcontext)
- **Login and security:** [D-050](#d-050-until-login-exists-test-only-headers-name-the-caller), [D-056](#d-056-the-clock-api-cant-be-tried-by-hand-until-login-exists), [D-057](#d-057-our-own-password-hash-and-jwt-without-aspnet-core-identity), [D-058](#d-058-email-is-unique-across-all-companies-login-is-email-and-password), [D-059](#d-059-one-jwt-valid-about-8-hours-no-refresh-token), [D-060](#d-060-the-browser-keeps-the-token-in-memory-only), [D-063](#d-063-passwords-of-at-least-10-characters-one-answer-for-every-failed-login), [D-064](#d-064-the-stand-in-headers-are-removed-tests-use-real-tokens), [D-072](#d-072-rate-limiting-with-the-built-in-limiter-login-per-email-with-a-per-address-ceiling-the-clock-endpoints-per-employee), [D-074](#d-074-https-redirection-and-hsts-outside-development-and-testing-cors-from-a-configured-allow-list)
- **Roles and administration:** [D-009](#d-009-the-role-model-belongs-to-the-architecture-not-to-the-security-standard), [D-061](#d-061-a-development-only-seed-creates-the-first-company-and-users), [D-062](#d-062-the-admin-endpoints-shifts-overdue-shifts-employees-and-corrections), [D-071](#d-071-an-admin-can-reactivate-a-deactivated-employee)
- **UI:** [D-066](#d-066-the-ui-is-vite-react-and-typescript-with-react-as-the-only-runtime-library), [D-067](#d-067-in-development-the-vite-dev-server-proxies-api-to-the-api), [D-068](#d-068-the-admin-ui-shows-the-overdue-list-and-the-employees-corrections-stay-api-only), [D-070](#d-070-frontend-tests-with-vitest-and-react-testing-library-and-a-web-job-in-ci), [D-079](#d-079-no-correction-form-in-the-ui-the-forgotten-clock-outs-correction-stays-an-api)
- **Stack, tests and operations:** [D-001](#d-001-performance-testing-is-out-of-scope), [D-020](#d-020-the-required-test-categories-live-in-documentationtestingmd), [D-030](#d-030-target-net-10), [D-032](#d-032-integration-tests-run-against-sql-server-in-testcontainers), [D-033](#d-033-minimal-apis-grouped-per-feature), [D-034](#d-034-xunit-v3-with-shouldly-for-tests), [D-035](#d-035-shared-build-settings-and-central-package-versions), [D-036](#d-036-a-frontend-rule-and-the-security-rule-covering-config-files), [D-073](#d-073-structured-logging-with-serilog-enriched-with-the-tenant-the-employee-and-the-correlation-id)
- **Process and Claude Code:** [D-002](#d-002-claude-code-works-through-rules-skills-and-agents-described-in-one-guide), [D-003](#d-003-general-rules-live-in-claudemd-code-rules-in-clauderules-scoped-by-path), [D-004](#d-004-claudemd-not-agentsmd), [D-005](#d-005-each-milestone-runs-plan-decisions-build-and-a-gated-close-the-submission-runs-two-final-gates), [D-006](#d-006-a-decision-goes-in-decisionsmd-a-correction-in-the-plan-judged-by-substance), [D-007](#d-007-every-plan-step-states-how-it-is-verified-and-the-result-is-recorded), [D-008](#d-008-one-logical-change-per-commit-one-branch-per-milestone-docs-with-their-code), [D-010](#d-010-the-repo-stays-private-until-the-final-gates-pass), [D-021](#d-021-tool-names-carry-no-type-suffix), [D-022](#d-022-the-agents-are-read-only-by-instruction-not-by-enforcement), [D-023](#d-023-what-claudemd-holds), [D-024](#d-024-plan-files-are-plansnn-short-namemd-titled-plan-milestone-nn-name), [D-025](#d-025-the-user-picks-each-agent-runs-model), [D-026](#d-026-ship-the-product-before-polishing-the-process), [D-027](#d-027-the-workflow-is-enforced-by-ci-only), [D-028](#d-028-milestone-is-a-stage-of-the-work-the-mvp-is-the-product), [D-029](#d-029-minor-findings-dont-block-a-milestones-close), [D-076](#d-076-the-production-chapter-is-its-own-file-documentationproductionmd), [D-077](#d-077-the-process-decisions-are-rewritten-in-full-keeping-their-ids), [D-078](#d-078-the-notes-on-working-with-claude-code-are-one-page-documentationclaude_code_notesmd), [D-080](#d-080-the-final-gates-run-after-milestone-8-closes-and-the-grade-me-loop-ends-when-no-red-flag-is-left)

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
- **Challenged:** Not challenged; it held through every close, and the concurrency risk it names is covered by the `Concurrency` tests. Field added in milestone 8.

## D-002: Claude Code works through rules, skills and agents, described in one guide

- **Date:** 2026-12-02
- **Context:** The brief asks for the project to be built with Claude Code and for its work artifacts. We needed a structure that keeps Claude's behaviour consistent across sessions and that a reader can follow.
- **Options considered:**
  1. Rules (always or scope-loaded), skills (invoked workflows) and agents (independent reviewers), all described in `documentation/AI_DEVELOPMENT_GUIDE.md`.
  2. One long `CLAUDE.md` holding every instruction.
  3. A `SKILLS.md` list with ad hoc prompts.
- **Decision:** Option 1. The guide replaced an earlier `SKILLS.md`.
- **Why:** Each kind loads only when it is needed, the reviews run in their own context, and one guide explains how they fit together.
- **Consequences:** Rules in `CLAUDE.md` and `.claude/rules/`, five skills in `.claude/skills/`, two agents in `.claude/agents/`; the guide links to each file.
- **Edge cases:** A rule needed only for some files is scoped by path (D-003), so it doesn't load for unrelated work.
- **Not doing / limitations:** No skills for running the app or adding migrations: the commands in `CLAUDE.md` cover them.
- **Challenged:** Not challenged; recorded in milestone 0 and rewritten in full in milestone 8 (D-077).

## D-003: General rules live in `CLAUDE.md`, code rules in `.claude/rules/` scoped by path

- **Date:** 2026-12-02
- **Context:** Some rules apply to all work (plans, git, the time rule), others only to code of one kind. Loading every rule everywhere wastes context and blurs which rule applies.
- **Options considered:**
  1. General rules in `CLAUDE.md`; code rules in `.claude/rules/`, each with a `paths:` header.
  2. Everything in `CLAUDE.md`.
  3. Everything in `.claude/rules/`, unscoped.
- **Decision:** Option 1.
- **Why:** `CLAUDE.md` is read in every session, so the rules that always apply belong there; a scoped rule loads only when Claude touches matching files.
- **Consequences:** `plan-standard` and `git-standard` are sections of `CLAUDE.md`; `backend-standards`, `security-standards` and `frontend-standards` (added in milestone 1, D-036) are scoped files.
- **Edge cases:** A change that touches both kinds of file loads both rules; they don't contradict each other, and `code-review` checks against both.
- **Not doing / limitations:** A scoped rule loads only when a matching file is read or edited; a question about the code without opening a file doesn't load it.
- **Challenged:** Not challenged; recorded in milestone 0 and rewritten in full in milestone 8 (D-077).

## D-004: `CLAUDE.md`, not `AGENTS.md`

- **Date:** 2026-12-02
- **Context:** Project instructions for AI tools can live in `CLAUDE.md` or the tool-neutral `AGENTS.md`.
- **Options considered:**
  1. `CLAUDE.md` only.
  2. `AGENTS.md`, with `CLAUDE.md` pointing to it.
  3. Both, kept in sync.
- **Decision:** Option 1.
- **Why:** The brief names `CLAUDE.md`, Claude Code reads it first, and no other AI tool is used.
- **Consequences:** One instruction file at the repo root.
- **Edge cases:** None in this project; another tool would need its own file or a pointer.
- **Not doing / limitations:** No `AGENTS.md`; adding another AI tool would mean adding one.
- **Challenged:** Not challenged; recorded in milestone 0 and rewritten in full in milestone 8 (D-077).

## D-005: Each milestone runs plan, decisions, build and a gated close; the submission runs two final gates

- **Date:** 2026-12-02
- **Context:** The brief grades the work plans and how we worked with Claude Code, and the product must be trustworthy enough to pay people from. The work needed a repeatable shape that leaves a record.
- **Options considered:**
  1. Per milestone: plan → identify decisions → record them → build, test and commit per step → `/complete-milestone` with a `code-review` agent; before submission, `/complete-mvp` and the `grade-me` loop.
  2. The same with a devil's advocate challenge of every decision before building.
  3. Build first, document at the end.
- **Decision:** Option 2 at first; changed to option 1 in milestone 0 (D-026).
- **Why:** Each milestone leaves a plan, its decisions and a reviewed close; the user critiques each decision when approving it, and `code-review` critiques it again at the close, which caught real issues (for example D-072's login partition). The full devil's advocate step cost more than it found before any code existed.
- **Consequences:** Nine plans, each with its verification results, Claude corrections and deferred items; the decisions built in milestones 1 to 7 carry a Challenged line from a close's review. `/devil-advocate` stays available on request. The final gates' order and the loop's end are D-080.
- **Edge cases:** A failed close is fixed and the whole skill runs again; a close that passes with comments isn't re-run (D-029).
- **Not doing / limitations:** No tool enforces the order (D-027); it is kept by the skills and by the user's approvals.
- **Challenged:** Not challenged; recorded in milestone 0 and rewritten in full in milestone 8 (D-077).

## D-006: A decision goes in `DECISIONS.md`, a correction in the plan, judged by substance

- **Date:** 2026-12-02
- **Context:** The brief asks both for the decisions and for where Claude had to be corrected. Without a rule, the same change could land in either place.
- **Options considered:**
  1. A decision is a real choice between alternatives that shapes the product or the way we work; a correction fixes something Claude got wrong or missed. Where the change lands is a hint, not the rule.
  2. Classify by where the change lands: docs and plans are decisions, code is a correction.
- **Decision:** Option 1.
- **Why:** Option 2 misfiles both ways: adding a forgotten step to a plan is a correction, and choosing a rate-limit partition in code is a decision.
- **Consequences:** Each plan has a "Claude corrections" table, filled as mistakes happen; `documentation/CLAUDE_CODE_NOTES.md` reads across them (D-078). Changes the user asks for aren't logged as corrections.
- **Edge cases:** A review finding that changes a decision (D-072 at milestone 7's close) is a decision change, recorded in the entry; a review finding that fixes Claude's code is logged with the review's fixes.
- **Not doing / limitations:** The judgement is Claude's, checked by the user; no tool classifies changes.
- **Challenged:** Not challenged; recorded in milestone 0 and rewritten in full in milestone 8 (D-077).

## D-007: Every plan step states how it is verified, and the result is recorded

- **Date:** 2026-12-02
- **Context:** "Done" needs evidence that matches the risk of the step: a test for logic, a review for docs.
- **Options considered:**
  1. Each step names what is checked, how (unit test, integration test against SQL Server, agent review, manual review or test) and why that method fits, and its result is recorded in the plan.
  2. Tests only, with no written verification.
- **Decision:** Option 1.
- **Why:** It makes each step's evidence visible to a reader and to the close's checklist, and it covers work tests can't check, such as docs.
- **Consequences:** Every plan has a Verification table with results. Tests that must be able to fail get a bite check: the fix is undone and the test must fail. Where a planned check couldn't run as planned, the plan says why (for example milestone 7's month tests).
- **Edge cases:** A check that can't be done gets "deferred with a reason", never a silent pass.
- **Not doing / limitations:** No performance tests (D-001).
- **Challenged:** Not challenged; recorded in milestone 0 and rewritten in full in milestone 8 (D-077).

## D-008: One logical change per commit, one branch per milestone, docs with their code

- **Date:** 2026-12-02
- **Context:** The brief grades the commit history and asks for many meaningful commits.
- **Options considered:**
  1. One logical change per commit, each building and passing tests; one branch per milestone (`milestone-N`), merged after the close passes and the user approves; docs updated in the same commit as the code they describe; a `Co-Authored-By: Claude` trailer on AI-assisted commits.
  2. Trunk-based commits without branches.
  3. Squash each milestone into one commit.
- **Decision:** Option 1.
- **Why:** The history reads as a record of the work, each milestone's merge marks its close, and docs can't drift from the code they describe.
- **Consequences:** Commit subjects of at most 72 characters with a body when the why isn't obvious; CI runs on every push (D-027). History isn't rewritten once pushed.
- **Edge cases:** A commit made by mistake stays in the history and is corrected by a later commit, not by a force-push.
- **Not doing / limitations:** No pull requests: the private repo has one author, and the close's checklist is the review gate.
- **Challenged:** Not challenged; recorded in milestone 0 and rewritten in full in milestone 8 (D-077).

## D-009: The role model belongs to the architecture, not to the security standard

- **Date:** 2026-12-02
- **Context:** The roles (Employee, CompanyAdmin) could be defined in the security rule or in `ARCHITECTURE.md`.
- **Options considered:**
  1. Define the roles in `ARCHITECTURE.md`; the security standard only requires that every endpoint checks authorization on the server.
  2. Define the roles in `security-standards`.
- **Decision:** Option 1.
- **Why:** Roles are a product design that changes with features; the standard states a rule that doesn't change.
- **Consequences:** `ARCHITECTURE.md` holds the roles (D-062); `security-standards` points to it; `code-review` checks every endpoint against both.
- **Edge cases:** A new role is an architecture change and a decision, not a standards edit.
- **Not doing / limitations:** No platform-operator role in the MVP; onboarding a company is in the production chapter.
- **Challenged:** Not challenged; recorded in milestone 0 and rewritten in full in milestone 8 (D-077).

## D-010: The repo stays private until the final gates pass

- **Date:** 2026-12-02
- **Context:** The brief asks for a GitHub link with access granted to the reviewer. A half-finished repo seen early would be graded as it stood.
- **Options considered:**
  1. Keep the repo private and grant the reviewer access only after `/complete-mvp` and the `grade-me` loop pass.
  2. Public from the start.
- **Decision:** Option 1.
- **Why:** The reviewer sees the finished submission, with its full history.
- **Consequences:** Sharing is the last step and the user's action (D-080).
- **Edge cases:** CI runs on the private repo as on a public one.
- **Not doing / limitations:** No outside feedback before submission, other than the `grade-me` agent.
- **Challenged:** Not challenged; recorded in milestone 0 and rewritten in full in milestone 8 (D-077).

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
- **Not doing / limitations:** No offline mode and no manual time entry by employees. Since milestone 5 a company admin can close a forgotten open shift at a stated time, the one audited exception (D-015, D-065); a provider outage is never a reason to use it.
- **Challenged:** 2026-12-04, code-review (Opus) at the milestone 2 close: keep.

## D-014: An open shift is flagged as a forgotten clock-out after 12 hours

- **Date:** 2026-12-02 (rewritten in full on 2026-12-04, milestone 4)
- **Context:** An employee who forgets to clock out leaves a shift open. Payroll must not silently count it, and the company admin needs to see it. The threshold was left to the milestone that builds it.
- **Options considered:**
  1. Open longer than 12 hours, one global setting (`Shifts:OverdueAfter`).
  2. Open longer than 16 hours.
  3. A threshold per company.
- **Decision:** Option 1.
- **Why:** Swiss law caps a working day, with overtime, at about 12.5 hours of work, so 12 hours of open shift almost certainly means a forgotten clock-out, while a long real shift isn't flagged. One setting is enough for the first customer.
- **Consequences:** Every shift response carries `isOverdue`, computed from the clock-in and the server clock (a display flag, not a record time, D-031). Milestone 5's admin view lists the overdue shifts.
- **Edge cases:** The flag is computed when read, never stored, so changing the setting changes it at once. A shift that's closed is never overdue, however long it was.
- **Not doing / limitations:** No notification (email or push); the admin has to look. A per-company threshold is a production-chapter item.
- **Challenged:** 2026-12-04, code-review (Opus) at the milestone 4 close: keep; a computed, never-stored flag is right.

## D-015: Forgotten clock-outs are corrected by an admin, built in milestone 5

- **Date:** 2026-12-02 (rewritten in full on 2026-12-04, milestone 4; decision changed on 2026-12-04, milestone 5 plan P6)
- **Context:** A forgotten clock-out leaves a wrong or open shift. Fixing it needs an admin action with an audit entry, and the admin role arrives in milestone 5. Milestone 4 kept it out of scope (option 1 below); at milestone 4's close `code-review` recommended committing to it, because with D-052 some shifts could never be closed.
- **Options considered:**
  1. Out of scope: the shift stays open and flagged (D-014); revisit when closing the MVP.
  2. A minimal admin endpoint to close a shift at a given time, with a `Corrected` audit entry, built with roles in milestone 5.
- **Decision:** Option 2, the user's choice in the milestone 5 plan (P6). How the stated time fits the time rule is D-065.
- **Why:** Payroll is calculated from these shifts, and an open or late-closed shift is a wrong paycheck. The admin role exists in milestone 5, so the endpoint costs little more than the other admin endpoints.
- **Consequences:** `POST /api/admin/shifts/{id}/close` closes an open shift of the admin's company at a stated time with a required reason, and writes a `Corrected` audit entry. The `isOverdue` flag (D-014) shows the admin which shifts need it.
- **Edge cases:** A deactivated employee's open shift (D-052) can now be closed by the admin. Until the admin closes it, an employee with a forgotten open shift still gets `409` on the next clock-in, and clocking out closes it with a late time.
- **Not doing / limitations:** Only open shifts can be corrected; a closed shift's times are never edited (D-065). If time runs short in milestone 5, this endpoint is cut back to milestone 8 and option 1's limitation returns.
- **Challenged:** 2026-12-04, code-review (Opus) at the milestone 4 close: keep with notes, commit to the correction API in milestone 5; with D-052 it leaves shifts that can't be closed. The user kept it as is then, and chose the correction API in the milestone 5 plan.

## D-016: One button in the UI, two endpoints, and `409` on a double click

- **Date:** 2026-12-02 (rewritten in full on 2026-12-04, milestone 4)
- **Context:** The UI shows a single clock button. A double click, or two devices, must never turn into a clock-in followed by an immediate clock-out. `ARCHITECTURE.md` also mentioned an `Idempotency-Key` header, which plan 00 asked to reconcile with this.
- **Options considered:**
  1. Two explicit endpoints (`clock-in`, `clock-out`) plus `GET /api/shifts/current`; a repeat gets `409` with the current state; no idempotency key.
  2. The same endpoints with an `Idempotency-Key` header: a repeat with the same key replays the first response, keys kept for 24 hours.
  3. One toggle endpoint.
- **Decision:** Option 1.
- **Why:** The two endpoints already make a double click harmless: a second clock-in can't open a second shift (the database's filtered unique index), and it never becomes a clock-out. A replay store adds a table, a cleanup job and its own race. A toggle turns a double click into in-then-out.
- **Consequences:** The button calls the endpoint matching what it displayed; on `409` the UI refreshes from `current`. The `DoubleClock` and `Concurrency` tests prove it.
- **Edge cases:** Two devices clocking in at once: one gets `201`, the other `409`, whichever loses the race at the index. A retry after a lost response gets `409` and the UI shows the shift that was created.
- **Not doing / limitations:** No idempotent replay, so a client that retries can't tell "my request succeeded" from "someone else's did" except by reading `current`. `Idempotency-Key` is a production-chapter item.
- **Challenged:** 2026-12-04, code-review (Opus) at the milestone 4 close: keep; proven by the `DoubleClock` and `Concurrency` tests. Note: a retried clock-out after a lost response gets `409` with `shift: null`.

## D-017: Every instant is UTC; local time is derived when presenting

- **Date:** 2026-12-02 (rewritten in full on 2026-12-04, milestone 2)
- **Context:** Payroll needs durations and the local calendar day; DST makes local wall-clock time ambiguous (the repeated October hour) or missing (the skipped March hour).
- **Options considered:**
  1. Store and send UTC only (`datetime2`, columns named `...Utc`); derive local time from the instant and `Company.TimeZone`.
  2. Store a `datetimeoffset` plus a separate UTC column (the earlier design).
  3. Store local time.
- **Decision:** Option 1. The provider's answer is converted to a UTC instant at the edge, in the provider client, and only that instant travels further.
- **Why:** One representation, no offset to keep consistent, and durations are plain subtraction of instants. Local time is always derivable, so storing it adds a second truth that can disagree.
- **Consequences:** The provider client accepts only answers with an explicit offset or UTC field, never a bare local time. The raw answer is kept for the audit (stored in the audit entry, D-048), without time.now's `client_ip` field.
- **Edge cases:** The repeated October hour: 02:30+02:00 and 02:30+01:00 are different instants, and tests prove both convert correctly (milestone 2, `Dst`). Reading from the database must set `DateTimeKind.Utc` (milestone 3).
- **Not doing / limitations:** No offset stored. The zone is fixed when the company is created (D-046).
- **Challenged:** 2026-12-03, devil's advocate, keep with notes: use a provider answer with an offset (the repeated October hour is ambiguous), set `Kind=Utc` on read, block or snapshot company zone changes, log the provider's raw answer. 2026-12-04, code-review (Opus) at the milestone 2 close: keep. The DST tests cover the repeated and skipped hours in two zones.

## D-018: Times are shown in the company's time zone, never the browser's

- **Date:** 2026-12-02 (rewritten in full on 2026-12-05, milestone 6)
- **Context:** Every instant is stored and sent in UTC (D-017), and each company has an IANA zone (D-011). The UI must show local times, and an employee and their admin must see the same ones, wherever their browsers are.
- **Options considered:**
  1. The company's zone, which the API returns with every response, formatted with the browser's locale.
  2. The browser's own zone.
  3. A zone per employee or per site.
- **Decision:** Option 1.
- **Why:** Payroll and the shift's calendar day follow the company's clock, not where a laptop happens to be. With option 2, a manager travelling or a misconfigured PC would see different times than the employee, which invites disputes. Option 3 needs data the MVP doesn't have.
- **Consequences:** Every time in the UI goes through one formatter that always passes the company's `timeZone` to `Intl.DateTimeFormat`; the browser's zone is never used, for display or for records. Durations come from the API (`durationSeconds`, from the UTC instants), never from formatted local times.
- **Edge cases:** On the October DST night, two local times read alike; the formatter shows the zone's name or offset, as the locale writes it (CET or CEST in en-GB, GMT+1 or GMT+2 in en-US), so they can be told apart. A frontend test runs with the process time zone set elsewhere, so a slip back to the browser's zone fails.
- **Not doing / limitations:** No zone per site or per employee; a company with sites in several zones is a production-chapter item. Turning a local time typed by a person into an instant (a correction form) is deferred with that form (D-068).
- **Challenged:** 2026-12-05, `code-review` at the milestone 6 close (Opus): keep: one formatter, tests in a UTC+14 process that assert it, and the autumn-night test back it.

## D-019: Clock-out updates the shift row, with an audit trail (not append-only)

- **Date:** 2026-12-02 (rewritten in full on 2026-12-04, milestone 3)
- **Context:** A shift has a clock-in and a clock-out. Payroll must be accurate and traceable, so we need to decide how a shift's history is stored.
- **Options considered:**
  1. One `Shift` row per shift: clock-in inserts it, clock-out updates it, protected by `rowversion`; every change writes a `ShiftAuditEntry` with before and after values.
  2. Append-only clock events (a `ClockEvent` row per clock-in or clock-out), with shifts derived by pairing events.
- **Decision:** Option 1.
- **Why:** Reports, the "one open shift" rule (a filtered unique index) and the "clock-out after clock-in" rule (a check constraint) all work on one row, which is easy to query, enforce and explain. The audit trail keeps the history that append-only would give.
- **Consequences:** Every change to a shift goes through code that also writes its audit entry. Shifts are never hard-deleted. `rowversion` turns a concurrent update into a conflict instead of a lost write.
- **Edge cases:** Two clock-outs racing on one shift: one succeeds, the other gets a `rowversion` conflict (milestone 4 maps it to `409`). A forgotten clock-out stays an open row and is flagged (D-014).
- **Not doing / limitations:** The history can be rewritten by anyone with direct database access; append-only storage or a ledger table would prevent that (production chapter).
- **Challenged:** 2026-12-04, code-review (Opus) at the milestone 3 close: keep. Milestone 4 must save a shift and its audit entry atomically (two saves with `int` keys).

## D-020: The required test categories live in `documentation/TESTING.md`

- **Date:** 2026-12-03, revised 2026-12-04 (milestone 4)
- **Context:** The five required test categories (`TenantIsolation`, `TimeSourceFailure`, `Dst`, `DoubleClock`, `Concurrency`) were kept in the `test` skill to avoid scope creep in milestone 0, with copies in `code-review` and `complete-mvp` that can drift. Milestone 4 adds the last two, so the list is final.
- **Options considered:**
  1. Keep the list in the skill.
  2. Move it to `documentation/TESTING.md` and have the skill, `code-review` and `complete-mvp` point to it.
- **Decision:** Option 2 (first decided as option 1 in milestone 0; revised in milestone 4, P7).
- **Why:** One list, where a reader of `documentation/` expects the testing strategy, and no copies to drift.
- **Consequences:** Changing a required category means editing `TESTING.md` only. The tools read it from there.
- **Edge cases:** A category added in a later milestone goes into `TESTING.md` in that milestone's docs step.
- **Not doing / limitations:** No test coverage tool or report; the categories are checked by `/test`.
- **Challenged:** 2026-12-03, keep with notes: the trigger has fired, because the categories are referenced in `code-review`, `complete-mvp` and plan 00. Move the list to `documentation/` in milestone 1. *Revisited 2026-12-03 (milestone 1 plan, P7):* the user kept the list in the skill for milestone 1 and postponed the move. *Revised 2026-12-04 (milestone 4, P7):* moved. 2026-12-04, code-review (Opus) at the milestone 4 close: keep.

## D-021: Tool names carry no type suffix

- **Date:** 2026-12-03
- **Context:** Rules, skills and agents were first named with `-rule`, `-skill` and `-agent` suffixes.
- **Options considered:**
  1. No suffixes: the folder says what each is (`.claude/skills/devil-advocate`, `.claude/agents/code-review.md`, `.claude/rules/backend-standards.md`).
  2. Keep the suffixes.
- **Decision:** Option 1.
- **Why:** The suffix repeats the folder, and short names read better as commands (`/devil-advocate`) and in the docs.
- **Consequences:** Every reference in the docs uses the short names.
- **Edge cases:** `code-review` is both this project's agent and a name Claude Code uses elsewhere; the project's agent is always invoked as an agent, with its model chosen (D-025).
- **Not doing / limitations:** None.
- **Challenged:** Not challenged; recorded in milestone 0 and rewritten in full in milestone 8 (D-077).

## D-022: The agents are read-only by instruction, not by enforcement

- **Date:** 2026-12-03
- **Context:** `code-review` and `grade-me` should only report. Both need Bash to run tests, `git diff` and searches.
- **Options considered:**
  1. Give them Read, Grep, Glob and Bash, and state read-only in their instructions.
  2. No Bash.
  3. Project deny rules for writing commands.
  4. A per-agent allowlist hook.
- **Decision:** Option 1.
- **Why:** Bash can't be narrowed to certain commands in an agent's tool list; without it the agents can't run tests or git. Deny rules would also block the main session, and a hook is an extra script to maintain.
- **Consequences:** Each agent's file says "report only; change nothing".
- **Edge cases:** An agent that wrote anyway would show up as uncommitted changes in `git status`; no skill checks for that after a run.
- **Not doing / limitations:** A known limitation: read-only isn't enforced.
- **Challenged:** Not challenged; recorded in milestone 0 and rewritten in full in milestone 8 (D-077).

## D-023: What `CLAUDE.md` holds

- **Date:** 2026-12-03
- **Context:** `CLAUDE.md` is loaded in every session, so what it holds costs context in every session.
- **Options considered:**
  1. A short project summary and status, the commands, the time rule, the workflow, the plan and git standards, and a map of the repo; details live in `documentation/` and are linked.
  2. Everything, including the architecture and API.
- **Decision:** Option 1. The commands were added in milestone 1, when the solution existed.
- **Why:** It keeps the always-loaded file to what every task needs, and points to the rest.
- **Consequences:** The status line is updated at each milestone; the commands table matches the README.
- **Edge cases:** A rule that applies only to some code goes to a scoped rule (D-003), not here.
- **Not doing / limitations:** None.
- **Challenged:** Not challenged; recorded in milestone 0 and rewritten in full in milestone 8 (D-077).

## D-024: Plan files are `plans/NN-short-name.md`, titled `Plan Milestone NN: <name>`

- **Date:** 2026-12-03
- **Context:** Plans are a graded deliverable and are referenced from other docs; they needed one naming scheme.
- **Options considered:**
  1. `plans/NN-short-name.md`, titled `Plan Milestone NN: <name>`.
  2. A milestone prefix in the file name (`mvp-0-setup.md`).
- **Decision:** Option 1.
- **Why:** The number sorts the files in order, and the title says the milestone in words.
- **Consequences:** Nine plans, `00-setup.md` to `08-docs-submission.md`, each with the sections the plan standard lists.
- **Edge cases:** None.
- **Not doing / limitations:** None.
- **Challenged:** Not challenged; recorded in milestone 0 and rewritten in full in milestone 8 (D-077).

## D-025: The user picks each agent run's model

- **Date:** 2026-12-03
- **Context:** The agents can run on Opus (the default) or on Fable, which is stronger and paid separately.
- **Options considered:**
  1. Before every agent run, Claude asks which model to use, with a recommendation for `code-review` based on the scope; the agents default to Opus.
  2. Always Opus.
  3. Always Fable.
- **Decision:** Option 1.
- **Why:** The cost is the user's to decide, and the scope of a review varies.
- **Consequences:** Every run's model is asked for and passed to the agent. Every run in this project used Opus, by the user's choice; milestone 8's runs were chosen up front.
- **Edge cases:** For milestones 7 and 8 the user chose the model for every run of the milestone in advance, which answered the question before each run.
- **Not doing / limitations:** None.
- **Challenged:** Not challenged; recorded in milestone 0 and rewritten in full in milestone 8 (D-077).

## D-026: Ship the product before polishing the process

- **Date:** 2026-12-03
- **Context:** A `grade-me` baseline at the end of milestone 0 scored the repo 2 of 5: a strong process, but no product code yet. Milestone 0's plan also had every decision challenged by the devil's advocate and rewritten in full before any code.
- **Options considered:**
  1. Drop the devil's advocate as a workflow step; the user critiques each decision when approving it and `code-review` critiques it at each close; rewrite each decision in full in the milestone that builds it, and the process decisions in milestone 8.
  2. Keep milestone 0's plan: challenge and rewrite every decision before any code.
- **Decision:** Option 1.
- **Why:** The product is what is graded first; decisions are better judged against the code that implements them.
- **Consequences:** `/devil-advocate` stays available on request; after this decision it was used once more, on D-060's token storage, at the user's request. New decisions from milestone 1 on were written in full at once; the 18 process decisions were rewritten in milestone 8 (D-077).
- **Edge cases:** A decision whose milestone changed it at the close (D-072) is rewritten then, with the Challenged line saying why.
- **Not doing / limitations:** Decisions get no separate adversarial review before they are built; the close's review is the challenge.
- **Challenged:** Not challenged; recorded in milestone 0 and rewritten in full in milestone 8 (D-077).

## D-027: The workflow is enforced by CI only

- **Date:** 2026-12-03
- **Context:** Workflow steps could be enforced by tools (git hooks, analyzers, Claude Code hooks) or kept by the skills and checklists.
- **Options considered:**
  1. CI (GitHub Actions) builds and runs every test on every push; everything else stays in `CLAUDE.md`, the skills and the checklists.
  2. Hooks and analyzers that force workflow steps.
- **Decision:** Option 1, set up in milestone 1.
- **Why:** Build and tests are mechanical and belong in CI; the judgment steps (plans, decisions, reviews) can't be checked by a tool, and hooks would add scripts to maintain.
- **Consequences:** CI has a backend job and, since milestone 6, a UI job (D-070), with the Actions pinned by commit SHA since milestone 7. The time rule's enforcement was decided separately: code review, not tooling (D-031).
- **Edge cases:** A step skipped by mistake is caught by the close's checklist, not by a tool.
- **Not doing / limitations:** No pre-commit hooks or required status checks on `main`.
- **Challenged:** Not challenged; recorded in milestone 0 and rewritten in full in milestone 8 (D-077).

## D-028: "Milestone" is a stage of the work, "the MVP" is the product

- **Date:** 2026-12-03
- **Context:** The early docs and branches called the stages "MVP 0" to "MVP 8", which mixed up the stages with the product.
- **Options considered:**
  1. A milestone is a stage (milestone 0, Setup, to milestone 8, Docs & submission); the MVP is the product delivered at the end.
  2. Keep "MVP N" for the stages.
- **Decision:** Option 1.
- **Why:** One word for one thing; `/complete-milestone` closes a stage and `/complete-mvp` checks the product once.
- **Consequences:** Plans are titled `Plan Milestone NN`, branches are `milestone-N`.
- **Edge cases:** Commits made before this decision still say "MVP N"; history isn't rewritten (D-008).
- **Not doing / limitations:** None.
- **Challenged:** Not challenged; recorded in milestone 0 and rewritten in full in milestone 8 (D-077).

## D-029: Minor findings don't block a milestone's close

- **Date:** 2026-12-03
- **Context:** Milestone 0's close became a loop of ever-smaller wording fixes, because every finding failed the gate.
- **Options considered:**
  1. `/complete-milestone` fails a check only on something that matters: a step not done, failing tests, an important review finding left open, a missing decision entry, or unpushed work; minor findings and nits are listed and carried into the next plan.
  2. Every finding blocks the gate.
- **Decision:** Option 1.
- **Why:** It keeps the gate about what matters, while nothing found is lost.
- **Consequences:** A failed close is fixed and the whole skill runs again; a close that passes with comments isn't re-run. The user decides which minor findings to fix before the merge; the rest go into the next plan's deferred items.
- **Edge cases:** A minor finding the user chooses to leave is recorded with that choice (for example milestone 7's re-run, finding 1).
- **Not doing / limitations:** A pass with comments merges with known minor issues, each recorded.
- **Challenged:** Not challenged; recorded in milestone 0 and rewritten in full in milestone 8 (D-077).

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
- **Edge cases:** Audit and `CreatedAt` columns may use the server clock or a SQL default; they're never used for payroll. A record's time is never taken from a client-supplied value, with one exception since milestone 5: a company admin's correction of a forgotten clock-out (D-065), bounded (open shifts only, after the clock-in, at least a minute before now (server clock)) and traced (`ClockOutSource = "correction"`, a `Corrected` audit entry with the reason).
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
- **Edge cases:** Transient means a network error, a 5xx, a 429 or a timeout. A wrong answer (D-038) is not retried. Retries count toward the circuit breaker, so it needs 10 attempts in 30 s, half of them failing, before it opens: with one provider an open circuit means a `503` for everyone, so two network blips must not open it. The cost: an outage that returns errors opens the circuit after about 5 clock actions (two failed attempts each). In one where requests hang, each action is one failure (the first attempt times out) and one success (the total limit cancels the retry, which the breaker doesn't count as a failure), so the ratio is exactly 0.5 and the circuit opens after about 6 actions, each waiting the full 4 s. That works only because the ratio is compared with `>=`: raising `FailureRatio` above 0.5 would mean a hanging outage never opens the circuit. The options are checked at startup against the package's own rules (total timeout above the attempt timeout, attempt timeout at most 15 s). The retried answer is at most about 2 s later than the first attempt would have been, within the network-delay limitation below.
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

## D-042: The tenant comes from an `ITenantContext`

- **Date:** 2026-12-04
- **Context:** Milestone 3 builds tenant-owned tables and isolation before milestone 5 adds login, so the current company has to come from somewhere that both stages can share.
- **Options considered:**
  1. An `ITenantContext` (the current `CompanyId`) in Application, registered per request; the tests set it now and milestone 5 fills it from the token.
  2. Pass `companyId` explicitly to every query and method.
- **Decision:** Option 1.
- **Why:** EF Core's global query filters read it once in the model, so a forgotten `Where` can't leak data, and milestone 5 changes only how it's filled.
- **Consequences:** Every tenant-owned entity's filter reads `ITenantContext`; code that writes a tenant-owned row sets its `CompanyId` from it.
- **Edge cases:** No tenant set (a bug, a background job): reads return nothing, never every tenant's rows.
- **Not doing / limitations:** No multi-tenant admin ("see all companies") in the MVP.
- **Challenged:** 2026-12-04, code-review (Opus) at the milestone 3 close: keep. Milestone 5's login needs a path to the employee before the tenant is known.

## D-043: Tenant isolation by EF Core query filters only, for now

- **Date:** 2026-12-04
- **Context:** The `grade-me` baseline flagged that query filters alone don't cover writes: they can be skipped with `IgnoreQueryFilters()` or raw SQL, and they don't apply to inserts.
- **Options considered:**
  1. Query filters plus a `SaveChanges` check that stamps and verifies `CompanyId` on writes.
  2. SQL Server row-level security with `SESSION_CONTEXT`.
  3. Query filters only.
- **Decision:** Option 3, the user's choice.
- **Why:** It avoids scope creep in milestone 3 with about two days left for milestones 3–8. Reads, and updates or deletes through a filtered query, are already isolated; a stronger solution can be added in a later version of the product, after the MVP.
- **Consequences:** `TenantIsolation` tests cover reads and filtered updates and deletes. `IgnoreQueryFilters()` and raw SQL aren't used in `src/`, with two exceptions since milestone 5: the lookup by email across all companies (D-058; for login, before any tenant is known, and for the admin's yes-or-no check that a new email is free) and the Development seed's check whether any company exists (D-061). Code review checks that they stay the only two (D-031's approach).
- **Edge cases:** An insert carrying another company's `CompanyId` isn't blocked by anything but the code that sets it from `ITenantContext`.
- **Not doing / limitations:** The write layer (option 1 or 2) is deferred to a later version after the MVP, and listed in the production chapter. So are composite foreign keys (`(CompanyId, EmployeeId)` → `Employee`, and the same for `ShiftId`): today the schema accepts a shift for company A that points at company B's employee, or an audit entry pointing at B's shift. That fix needs a migration.
- **Challenged:** 2026-12-04, code-review (Opus) at the milestone 3 close: keep. Entry completed: composite foreign keys are deferred too, and they need a schema change. 2026-12-05, milestone 5 plan (P2): one named exception added for the login lookup (D-058).

## D-044: The app applies migrations at startup in every environment

- **Date:** 2026-12-04
- **Context:** Milestone 1 deferred how migrations are applied locally, in tests and in production. Until the first migration, the local `/health` was `Unhealthy` because the database didn't exist.
- **Options considered:**
  1. Automatically in Development and tests; an idempotent SQL script in production.
  2. The app migrates at startup in every environment.
  3. Never automatically: `dotnet ef database update`, documented in the README.
- **Decision:** Option 2, the user's choice.
- **Why:** One code path everywhere: a reviewer starts the database and the API and gets a working schema, and the test fixture gets it by starting the app, with no extra step.
- **Consequences:** `Program.cs` calls `Database.Migrate()` before serving requests. Migrations are created with `dotnet-ef`, pinned as a local tool.
- **Edge cases:** A failing migration stops the app at startup, which is visible at once rather than half-applied later.
- **Not doing / limitations:** The app's database login needs schema (DDL) rights, which breaks least privilege: a compromised app could drop tables. A schema change isn't a separate reviewed deployment step, and during a rolling deploy old instances run against the new schema. (Instances starting together don't race: EF Core 9+ takes a database lock while migrating.) The production chapter replaces this with an idempotent script run by the deployment under a separate login.
- **Challenged:** 2026-12-04, code-review (Opus) at the milestone 3 close: keep. Limitation corrected: EF Core locks migrations, so instances don't race; the real costs are a login with DDL rights and rolling deploys.

## D-045: Audit entries take their time from the server clock

- **Date:** 2026-12-04
- **Context:** Milestone 0's review asked where `ShiftAuditEntry.AtUtc` comes from. Since D-031's revision only record times (clock-in and clock-out) must come from the provider.
- **Options considered:**
  1. A clock action's audit entry uses the same provider instant as the shift change it records.
  2. Every audit entry uses the server clock, through an injected `TimeProvider`.
- **Decision:** Option 2, the user's choice.
- **Why:** The audit entry records when the change was written, which is the server's business; the payroll time is on the shift row. One rule for every audit entry, whatever its action.
- **Consequences:** `AtUtc` comes from `TimeProvider`, so tests can fake it.
- **Edge cases:** An audit entry's time can differ from the shift's provider time by the length of the request (up to the 4 s provider budget plus the database write). The shift row stays the payroll record.
- **Not doing / limitations:** If the server clock drifts, audit times drift with it; payroll is unaffected.
- **Challenged:** 2026-12-04, code-review (Opus) at the milestone 3 close: keep.

## D-046: A company's time zone is fixed when the company is created

- **Date:** 2026-12-04
- **Context:** D-017's challenge noted that changing a company's zone would move old shifts to a different local day.
- **Options considered:**
  1. The zone is set at creation and can't be changed (no update path in the domain).
  2. Snapshot the zone on every shift.
- **Decision:** Option 1.
- **Why:** Nothing in the brief changes a zone, and one source of truth is simpler. Instants are UTC, so durations are never affected either way.
- **Consequences:** `Company.TimeZone` has no setter outside creation, and creation validates it as an IANA id.
- **Edge cases:** A company that really moves would need a new company, or the production feature below.
- **Not doing / limitations:** Changing a zone, with a migration of how history is presented, is a production-chapter item.
- **Challenged:** 2026-12-04, code-review (Opus) at the milestone 3 close: keep.

## D-047: A time-zone alias in the provider's answer stays a provider failure

- **Date:** 2026-12-04
- **Context:** Milestone 2's review found that the zone-echo check (D-038) compares names exactly, so a company created with a valid alias (`Europe/Kiev`) fails if the provider echoes the canonical name (`Europe/Kyiv`), and its failures flip the global `/health`.
- **Options considered:**
  1. Accept an echoed zone with the same rules (`TimeZoneInfo.HasSameRules`).
  2. Accept only canonical IANA ids when a company is created.
  3. Leave it as is.
- **Decision:** Option 3, the user's choice.
- **Why:** The first customer uses `Europe/Zurich`, which isn't an alias, so the case doesn't arise in the MVP.
- **Consequences:** None in the code.
- **Edge cases:** A company created with an alias gets `503` on every clock action, and `/health` can switch between `Healthy` and `Degraded` with that company's calls.
- **Not doing / limitations:** Known limitation for the production chapter; option 1 is the likely fix.
- **Challenged:** 2026-12-04, code-review (Opus) at the milestone 3 close: keep.

## D-048: The provider's raw answer is kept in the audit entry

- **Date:** 2026-12-04
- **Context:** D-017's challenge asked to keep the provider's raw answer for payroll disputes. Milestone 2 deferred where to store it.
- **Options considered:**
  1. On the shift, next to each time (`ClockInRawAnswer`, `ClockOutRawAnswer`).
  2. In the audit entry's `After` JSON only.
  3. The provider id only, no raw answer.
- **Decision:** Option 2, the user's choice. The shift keeps the provider id (`ClockInSource`, `ClockOutSource`).
- **Why:** The shift row stays small and about the shift; the audit entry already holds the after state of each change, so the evidence for a time travels with the change that recorded it.
- **Consequences:** A dispute reads the shift for the times and the matching audit entry for the provider's answer.
- **Edge cases:** The raw answer is re-serialized without `client_ip` (milestone 2), so it isn't byte-identical to what was received.
- **Not doing / limitations:** If audit entries are ever pruned, the raw answers go with them; the 5-year retention (ArGV 1) applies to both.
- **Challenged:** 2026-12-04, code-review (Opus) at the milestone 3 close: keep. The audit row is the only copy of the raw answer, so milestone 4's atomic save matters.

## D-049: `int` identity primary keys

- **Date:** 2026-12-04
- **Context:** Every table needs a primary key type.
- **Options considered:**
  1. `Guid` version 7, generated in the code.
  2. Random `Guid` (version 4).
  3. `int` identity.
- **Decision:** Option 3, the user's choice.
- **Why:** Small, fast, readable in logs and the interview, and the SQL Server default.
- **Consequences:** An id is known only after the insert. `DATA.md` uses `int` keys.
- **Edge cases:** Ids are guessable across tenants, so isolation rests on the query filters (D-043), never on an id being secret; a wrong id returns "not found", not another tenant's row.
- **Not doing / limitations:** Merging data across databases or generating ids offline would need GUIDs.
- **Challenged:** 2026-12-04, code-review (Opus) at the milestone 3 close: keep. Two saves for a new shift and its audit entry (see D-019).

## D-050: Until login exists, test-only headers name the caller

- **Date:** 2026-12-04
- **Context:** The clock endpoints need to know which employee is calling, and login only arrives in milestone 5.
- **Options considered:**
  1. A stand-in authentication scheme, registered only in Development and Testing: the `X-Company-Id` and `X-Employee-Id` headers become the caller's `company_id` and `employee_id` claims, the same two a token will carry, and a middleware sets `ITenantContext` from the company claim.
  2. Swap milestones 4 and 5, building login first.
  3. Build milestones 4 and 5 together.
- **Decision:** Option 1. (First written with one `X-Employee-Id` header; finding that employee's company would need `IgnoreQueryFilters()`, which the backend standards forbid, so the company is named too: plan 04, correction 3.)
- **Why:** The clock logic, its races and its failure modes are the graded core, and this gets them built and tested first. The endpoints already require an authenticated caller, so milestone 5 only swaps the scheme for JWT.
- **Consequences:** The `/api/shifts` group requires an authenticated caller (D-033). Tests and local runs send both headers. The endpoints read the employee from the claims, so milestone 5 replaces only the scheme.
- **Edge cases:** Missing, malformed or non-positive ids get `401`, and so does an employee id that isn't in the named company (the shift service finds no such employee through the tenant filter). Outside Development and Testing the scheme isn't registered: a placeholder scheme authenticates nobody, so every shift request gets `401`, and a test proves the headers are ignored in Production.
- **Not doing / limitations:** A header that names any employee would be a hole in production; that's why it's never registered there, and milestone 5 removes it.
- **Challenged:** 2026-12-04, code-review (Opus) at the milestone 4 close: keep; the remaining risk is a host deployed with `ASPNETCORE_ENVIRONMENT=Development`, removed with the scheme in milestone 5. **Replaced** in milestone 5 by D-064: the scheme is removed from every environment.

## D-051: A provider time that isn't after the last recorded one gets `503`

- **Date:** 2026-12-04
- **Context:** Skew between provider answers, or a clock action in the same instant, can give a time not after the last one recorded: a clock-out not after its clock-in (plan 02, P3), or a clock-in not after the previous clock-out, which would overlap the two shifts and count those seconds twice (added at the milestone 4 close, review finding #1). The database's check constraint refuses only the first.
- **Options considered:**
  1. Reject with `503` ("the time source returned an inconsistent time, try again"), write nothing.
  2. Reject with `409`.
  3. Ask the provider once more, then reject.
- **Decision:** Option 1.
- **Why:** It's a time-source problem, not a state conflict, and the employee's right action is the same as for an outage: try again. A second call costs latency for a case that should almost never happen with one provider.
- **Consequences:** The clock service checks before saving, on clock-out against the clock-in and on clock-in against the employee's last clock-out, and returns the same `503` problem type as an outage, with its own detail text.
- **Edge cases:** The check constraint stays as the last guard for the clock-out side if the service check is ever bypassed. A clock-in 1 ms after the last clock-out is accepted.
- **Not doing / limitations:** No automatic retry. The schema doesn't prevent overlapping shifts (that would need a trigger or an exclusion check SQL Server lacks); only the service does. The clock-in check trusts the last recorded clock-out completely: if a provider once answers hours ahead with a correct zone and offset (not detected, D-038) and that clock-out is stored, the employee's next clock-ins get `503` until real time passes it, and retrying can't help while there is no correction API (D-015). A warning when a provider time drifts far from the server clock is deferred to milestone 7.
- **Challenged:** 2026-12-04, code-review (Opus) at the milestone 4 close: keep with notes, extend to clock-in versus the last clock-out; the user extended it. 2026-12-04, re-run of the close: keep with notes, a wrong-but-consistent stored clock-out blocks later clock-ins; recorded as a limitation (user's choice).

## D-052: A deactivated employee gets `403` on every shift endpoint

- **Date:** 2026-12-04
- **Context:** An employee can be deactivated while a shift is open (`DATA.md` edge cases).
- **Options considered:**
  1. No clock-in (`403`), but clock-out of an open shift allowed.
  2. Neither (`403` for both).
- **Decision:** Option 2, the user's choice, which the user extended to reading too: a deactivated employee always gets `403`.
- **Why:** A deactivated employee shouldn't act in the system at all; the open shift is the admin's to resolve.
- **Consequences:** Every `/api/shifts` endpoint (clock-in, clock-out, `current`, the history) returns `403` for a deactivated employee: they are deactivated, so they don't use the system. An open shift stays open and is flagged as overdue after 12 hours (D-014).
- **Edge cases:** Such a shift is closed by the admin's correction (D-015, D-065, from milestone 5). Before milestone 5 it couldn't be closed in the system; the flag made it visible.
- **Not doing / limitations:** No automatic close on deactivation.
- **Challenged:** 2026-12-04, code-review (Opus) at the milestone 4 close: keep with notes, or allow clock-out; an open shift of a deactivated employee can't be closed in the system. The user kept it as is; it stays a known limitation with D-015. 2026-12-05: the limitation is lifted by the correction API (D-015, D-065) in milestone 5.

## D-053: The shift history is paged

- **Date:** 2026-12-04
- **Context:** `GET /api/shifts` returns the caller's own shifts. An employee has one or two shifts a day, about 500 a year, so an unbounded list grows forever.
- **Options considered:**
  1. A date range in the company's zone (default the current month, at most 62 days).
  2. `page` and `pageSize`, newest first, with the total count.
  3. A date range plus paging.
  4. No limit.
- **Decision:** Option 2, the user's choice: `page` from 1, `pageSize` default 50 and at most 100, ordered by clock-in descending (then id), returning `items`, `page`, `pageSize` and `totalCount`.
- **Why:** A generic, bounded list that's simple to build, test and explain; the UI shows recent shifts first.
- **Consequences:** Each request reads at most 100 rows through the `CompanyId, EmployeeId, ClockInUtc` index. A payroll period's total isn't a single call; that belongs to the admin reports.
- **Edge cases:** A page past the end returns an empty `items` with the real `totalCount`. `page` < 1 or `pageSize` outside 1–100 gets `400`. A shift clocked in while paging can shift items between pages (offset paging).
- **Not doing / limitations:** No date filter and no keyset paging; both are production-chapter items if histories grow.
- **Challenged:** 2026-12-04, code-review (Opus) at the milestone 4 close: keep with notes, guard the page overflow; fixed (`page` capped).

## D-054: `current` returns `200` with the clock state, even when not clocked in

- **Date:** 2026-12-04
- **Context:** The UI's single button (D-016) reads `GET /api/shifts/current`. Something must be returned when the employee has no open shift.
- **Options considered:**
  1. `200 { "isClockedIn": false, "shift": null }`, and `isClockedIn: true` with the shift when clocked in.
  2. `204 No Content` when there's no open shift.
  3. `404 Not Found`.
- **Decision:** Option 1.
- **Why:** Not being clocked in is a normal state, not an error; one response shape keeps the client simple, and `404` would show up as failures in logs and look like a missing route.
- **Consequences:** The shift in the body carries the clock-in time in UTC and `isOverdue` (D-014). The `409` responses of D-016 carry the same state body.
- **Edge cases:** A deactivated employee gets `403` here too, like on every shift endpoint (D-052).
- **Not doing / limitations:** None.
- **Challenged:** 2026-12-04, code-review (Opus) at the milestone 4 close: keep.

## D-055: Application uses EF Core directly, through `ITimeClockDbContext`

- **Date:** 2026-12-04
- **Context:** The clock use cases (milestone 4) need the database, and the Application project had no EF Core reference; only Infrastructure did.
- **Options considered:**
  1. `ClockService` in Application with a small store interface (load, save shift and audit) implemented in Infrastructure.
  2. Application references EF Core and uses the database through an `ITimeClockDbContext` interface that `TimeClockDbContext` implements.
  3. `ClockService` in Infrastructure, next to the `DbContext`.
- **Decision:** Option 2, the user's choice.
- **Why:** Fewer types and no hand-written repository: the service writes its queries in LINQ, and the use cases stay in Application, as `ARCHITECTURE.md` says.
- **Consequences:** Application depends on `Microsoft.EntityFrameworkCore` (not on SQL Server). The rules are tested through the real SQL Server (integration tests); the pure parts, such as the overdue flag and the audit JSON, by unit tests. The tenant query filters apply to every query the service makes, because it uses the same context.
- **Edge cases:** A unique-index violation is detected without SQL Server types: after a failed save the service re-reads the open shift and returns `409` if one exists.
- **Not doing / limitations:** No in-memory or SQLite provider for unit tests; it wouldn't enforce the filtered unique index or `rowversion`, so it would prove little.
- **Challenged:** 2026-12-04, code-review (Opus) at the milestone 4 close: keep; the re-read after a failed save is simple and explainable.

## D-056: The clock API can't be tried by hand until login exists

- **Date:** 2026-12-04
- **Context:** The local database starts empty, with no company or employee, and there's no login or admin screen before milestone 5, so nobody can call `/api/shifts` locally.
- **Options considered:**
  1. A Development-only seed at startup: a demo company (`Europe/Zurich`) with an employee and an admin.
  2. A SQL insert script in the README.
  3. No local try yet: the README lists the endpoints and points to the integration tests.
- **Decision:** Option 3, the user's choice.
- **Why:** No code or script that only bridges the gap to milestone 5; the endpoints are proven over HTTP against a real SQL Server by the integration tests.
- **Consequences:** The README says so and links the flow and the tests. Milestone 5 decides how the first company and users are created.
- **Edge cases:** None.
- **Not doing / limitations:** A reviewer can't call the endpoints with `curl` between milestones 4 and 5.
- **Challenged:** 2026-12-04, code-review (Opus) at the milestone 4 close: keep; `grade-me` may flag it until milestone 5. **Replaced** in milestone 5 by D-061: a Development-only seed and the README's local try.

## D-057: Our own password hash and JWT, without ASP.NET Core Identity

- **Date:** 2026-12-04
- **Context:** Milestone 5 adds login. `ARCHITECTURE.md` proposed ASP.NET Core Identity with JWT, and plan 00 asked how `Employee` would link to an Identity user.
- **Options considered:**
  1. A password hash column on `Employee`, hashed with `PasswordHasher<T>` (PBKDF2), and our own login endpoint issuing a JWT.
  2. ASP.NET Core Identity's tables, linked to `Employee`, plus our own JWT.
  3. Identity's built-in API endpoints (`MapIdentityApi`), which issue Identity's own bearer tokens.
  4. An external identity provider (Entra ID, Auth0).
- **Decision:** Option 1.
- **Why:** It uses Identity's password hasher, the security-sensitive part, without its store. Identity's user names are unique across the database and add about seven unused tables. Option 1 is one column and one service, easy to explain and change live. Option 4 needs an outside service and can't run from a clean clone.
- **Consequences:** `Employee` holds `PasswordHash`. A token service signs JWTs with the `company_id`, `employee_id` and role claims. There's no Identity migration.
- **Edge cases:** An employee created without a password can't log in until one is set (the admin sets it on creation, D-062).
- **Not doing / limitations:** No lockout, password reset, security stamps or two-factor login, which Identity would bring. With option 4, they are production-chapter items.
- **Challenged:** 2026-12-05, `code-review` at the milestone 5 close (Opus, three runs): keep. Proposed in the milestone 5 plan (P1) and approved by the user.

## D-058: Email is unique across all companies; login is email and password

- **Date:** 2026-12-04
- **Context:** Login must find the employee before the tenant is known. `Employees` is filtered by company, `IgnoreQueryFilters()` was banned (D-043), and email was unique per company only (plans 00 and 03).
- **Options considered:**
  1. Login names the company with a code, then finds the employee through the normal filtered query.
  2. Email unique across all companies; login looks the employee up by email through one reviewed exception to the filter rule.
  3. Look up the email across companies and ask the user to pick one.
- **Decision:** Option 2, the user's choice (Claude recommended option 1).
- **Why:** Logging in with only email and password is simpler for employees, and a person working for two customer companies is rare for a time clock.
- **Consequences:** The unique index moves from `(CompanyId, Email)` to `Email`. The login service has one of the two `IgnoreQueryFilters()` calls in `src/` (the other is the Development seed's, D-061): one lookup by email, also used by the admin's create to learn whether an address is taken (D-062), named in `backend-standards` and D-043, counted by a search, and checked by `code-review`.
- **Edge cases:** Creating an employee with an email already used in another company fails (`409`), which tells that admin the email exists somewhere. The migration fails if a database already holds the same email twice; local and CI databases hold none.
- **Not doing / limitations:** One person can't belong to two companies; a person-to-company membership table would lift it (production chapter). The filter rule has two exceptions: this lookup and the Development seed's (D-061).
- **Challenged:** 2026-12-05, `code-review` at the milestone 5 close (Opus, three runs): keep with notes: weaker than the company code; the email lookup bypass and the email-existence answer to admins are stated limitations. Proposed in the milestone 5 plan (P2) and decided by the user.

## D-059: One JWT valid about 8 hours, no refresh token

- **Date:** 2026-12-04
- **Context:** The token's lifetime and how it's renewed decide how long a stolen token is useful and how often users log in.
- **Options considered:**
  1. One access token, signed with HS256, valid for a setting (default 8 hours); log in again when it expires.
  2. A 15-minute access token plus a rotated refresh token stored in the database.
  3. Cookie authentication.
- **Decision:** Option 1.
- **Why:** The smallest safe option. Deactivation already takes effect at once, because every shift request checks `IsActive` (D-052). Option 2 is the production answer; option 3 needs CSRF protection.
- **Consequences:** The signing key comes only from user-secrets or an environment variable, must be at least 32 bytes, and the app refuses to start without it. Expiry is checked against the server clock (allowed: not a record time).
- **Edge cases:** A role carried in the token stays valid until the token expires. The admin endpoints trust the token's role and don't re-check it in the database (the user's choice, 2026-12-05). Today no endpoint changes roles (D-062), so a role can't change mid-token.
- **Not doing / limitations:** No revocation, refresh tokens, key vault or key rotation (production chapter). Once roles can change, a demoted admin keeps admin rights until the token expires; adding role changes must add a database re-check or revocation.
- **Challenged:** 2026-12-05, `code-review` at the milestone 5 close (Opus, three runs): keep. Proposed in the milestone 5 plan (P3) and approved by the user.

## D-060: The browser keeps the token in memory only

- **Date:** 2026-12-04
- **Context:** The UI in milestone 6 must hold the token somewhere; `frontend-standards` left the choice to milestone 5.
- **Options considered:**
  1. In memory only.
  2. `sessionStorage`.
  3. An HttpOnly cookie (needs cookie authentication).
- **Decision:** Option 1.
- **Why:** No script on the page can read it from storage, and it's what the frontend rule already said.
- **Consequences:** Reloading the page means logging in again. `frontend-standards` states it as a rule.
- **Edge cases:** Two tabs each need their own login.
- **Not doing / limitations:** If reloads become annoying in milestone 6, moving to `sessionStorage` is a small change and a new decision.
- **Challenged:** 2026-12-05, challenged manually (`/devil-advocate`, at the user's request): keep with notes; 2026-12-05, `code-review` at the milestone 5 close (Opus, three runs): keep. Proposed in the milestone 5 plan (P4) and approved by the user.

## D-061: A Development-only seed creates the first company and users

- **Date:** 2026-12-04
- **Context:** The local database starts empty, and D-056 left the API impossible to try by hand until milestone 5 decided how the first company and users are created.
- **Options considered:**
  1. A Development-only seed at startup: a demo company (`Europe/Zurich`) with one `CompanyAdmin` and one `Employee`, password from configuration.
  2. A one-off setup endpoint protected by a setup key.
  3. A SQL script in the README.
- **Decision:** Option 1.
- **Why:** The README's local try becomes two commands, and the seed never runs outside Development. Option 2 is a second auth path to secure; option 3 needs hand-hashed passwords.
- **Consequences:** On an empty database in Development, the seed creates the demo data. The password comes from `DevSeed:Password` (user-secrets); without it the seed is skipped with a log line. Replaces D-056. With no tenant set the filters hide every company, so "is the database empty" needs `IgnoreQueryFilters()`: the user chose, on 2026-12-05, to allow it as a second named exception (Development only, an existence check that reads no row) over learning "already seeded" from the demo admin's login, which would have seeded a database holding other companies. `backend-standards` and D-043 name both exceptions.
- **Edge cases:** A database that already has a company isn't seeded again. A test proves Production and Testing create nothing.
- **Not doing / limitations:** Onboarding a real customer company is a platform-operator task, listed in the production chapter.
- **Challenged:** 2026-12-05, `code-review` at the milestone 5 close (Opus, three runs): keep. Proposed in the milestone 5 plan (P5) and approved by the user.

## D-062: The admin endpoints: shifts, overdue shifts, employees and corrections

- **Date:** 2026-12-04
- **Context:** `ARCHITECTURE.md` gives `CompanyAdmin` "manages employees, views all shifts", and D-014 promised a list of forgotten clock-outs in milestone 5.
- **Options considered:**
  1. The company's shifts (`GET /api/admin/shifts`, paged, optional `employeeId`).
  2. Forgotten clock-outs (`GET /api/admin/shifts/overdue`).
  3. Employees: create with an initial password, list, deactivate.
  4. The forgotten clock-out correction (D-015).
- **Decision:** All four, the user's choice (Claude recommended 1–3).
- **Why:** Together they're the admin role as the architecture describes it, and the correction closes the payroll gap D-015 and D-052 left open.
- **Consequences:** An `/api/admin` group behind the `CompanyAdmin` policy, tenant-isolated by the same query filters. An `Employee` gets `403` on each.
- **Edge cases:** Creating an email that exists in any company gets `409` (D-058); it's checked before the insert through the login's email lookup, so a taken address normally never becomes a logged database error (two simultaneous creates of the same new address can still log one, a known limitation). An admin may deactivate themselves (the user's choice, 2026-12-05), but the company's last active admin can't be deactivated, by anyone (`409`; the user's choice at the milestone 5 close, 2026-12-05, after the review found the lock-out).
- **Not doing / limitations:** No role changes, reactivation (added in milestone 6, D-071) or editing an employee's name or email. Two admins deactivating each other at the same moment can both pass the last-admin check (no lock), leaving none; restoring an admin is a platform-operator task (production chapter). If time runs short, employee management is cut first, then the correction (back to milestone 8).
- **Challenged:** 2026-12-05, `code-review` at the milestone 5 close (Opus, three runs): keep with notes: the last-admin rule added at the close; the unlocked race is deferred. Proposed in the milestone 5 plan (P6) and decided by the user.

## D-063: Passwords of at least 10 characters, one answer for every failed login

- **Date:** 2026-12-04
- **Context:** Login needs password rules and a policy for failures.
- **Options considered:**
  1. Minimum length 10, no complexity rules; every failed login gets the same `401`; no lockout, login rate-limited in milestone 7.
  2. The same, plus a lockout after 5 failures.
- **Decision:** Option 1.
- **Why:** Length matters more than complexity rules (current NIST guidance). One answer doesn't reveal which emails exist or who is deactivated. A per-account lockout lets anyone lock a known employee out.
- **Consequences:** A wrong password, an unknown email and a deactivated employee all get the same `401` body.
- **Edge cases:** An unknown email answers faster than a wrong password, because no password is hashed. No dummy hash is added, to avoid scope creep (the user's choice, 2026-12-05).
- **Not doing / limitations:** No lockout or rate limit in milestone 5; until milestone 7, password guessing is limited only by the hash's cost. Response timing can reveal whether an email has an account (user enumeration); login rate limiting in milestone 7 makes it slower to exploit, and equal-time answers are a production-chapter item.
- **Challenged:** 2026-12-05, `code-review` at the milestone 5 close (Opus, three runs): keep with notes: login timing reveals which emails have accounts until rate limiting in milestone 7. Proposed in the milestone 5 plan (P7) and approved by the user.

## D-064: The stand-in headers are removed; tests use real tokens

- **Date:** 2026-12-04
- **Context:** Milestone 4's stand-in scheme (D-050) let headers name the caller in Development and Testing, with the risk of a host deployed as Development.
- **Options considered:**
  1. Remove it everywhere; tests mint real tokens with the same token service and a test key.
  2. Keep it for the Testing environment only.
- **Decision:** Option 1.
- **Why:** It closes D-050's remaining risk, and tests run through the same authentication path as production.
- **Consequences:** `StandInAuthenticationHandler` and `NoLoginYetAuthenticationHandler` are deleted; JWT bearer runs in every environment. The tests' `ApiClient` gets a token instead of sending headers. Replaces D-050.
- **Edge cases:** The old headers are ignored in every environment, proven by a test.
- **Not doing / limitations:** None beyond D-059's.
- **Challenged:** 2026-12-05, `code-review` at the milestone 5 close (Opus, three runs): keep. Proposed in the milestone 5 plan (P8) and approved by the user.

## D-065: A correction is an audited admin statement, the one exception to the time rule

- **Date:** 2026-12-05
- **Context:** The time rule says clock-in and clock-out times come only from `ITimeSource`. The correction (D-015) closes a forgotten clock-out at a time only a person knows.
- **Options considered:**
  1. An audited admin statement: the admin gives `clockOutUtc` and a required reason; only open shifts; the time must be after the clock-in and not in the future.
  2. The same, plus editing a closed shift's times.
  3. No stated time: close at the provider's current time, flagged as corrected.
- **Decision:** Option 1.
- **Why:** Payroll needs the real end of the shift. The audit entry makes it traceable, and the source column tells a corrected time from a provider time. Option 2 is a wider power to misuse; option 3 records a time everyone knows is wrong.
- **Consequences:** The shift gets `ClockOutSource = "correction"` and a `Corrected` audit entry with the admin, the reason, and the before and after values. `CLAUDE.md` and `backend-standards` name this as the one exception to the time rule.
- **Edge cases:** Any open shift can be closed, not only an overdue one: the admin can end a shift that is still running at an earlier time, always audited with a reason (stated plainly at the milestone 5 close, the user's choice, 2026-12-05). The stated time must be at least a minute before the server's now, a check and not a record time; the margin (added at the close, the user's choice) keeps a correction "to now" behind the provider's time, so the employee's next clock-in isn't refused by D-051 when the server clock runs ahead. Another company's shift gets `404` through the tenant filter.
- **Not doing / limitations:** A closed shift is never edited, so a clock-out made late by the employee (instead of the admin) stays late. Clock-in times can't be corrected.
- **Challenged:** 2026-12-05, `code-review` at the milestone 5 close (Opus, three runs): keep with notes: any open shift can be closed, with a one-minute margin before now, both added at the close. Proposed in the milestone 5 plan (P9) and approved by the user.

## D-066: The UI is Vite, React and TypeScript, with React as the only runtime library

- **Date:** 2026-12-05
- **Context:** Milestone 6 adds the brief's mandatory React UI. The brief puts the focus on the backend, so the UI should be small, easy to read and easy to change live in the interview.
- **Options considered:**
  1. Vite, React and TypeScript, with React as the only runtime library: no router, no data-fetching or state library, no component kit; plain CSS and `fetch` behind one small typed client.
  2. The same, plus React Router and TanStack Query.
  3. Vite and React in plain JavaScript.
  4. Next.js.
- **Decision:** Option 1 (the user's choice, as recommended).
- **Why:** `ARCHITECTURE.md` already names Vite. TypeScript catches mistakes in the API's shapes at build time for little cost. A handful of screens don't need a router or a cache: a view switch by role and `useState` are easy to read. Next.js brings server rendering the app doesn't use.
- **Consequences:** `web/` holds a Vite project with strict TypeScript, Oxlint (the linter Vite's template now ships) and Vitest. Screens have no URL of their own; a reload returns to the login anyway (D-060).
- **Edge cases:** A slow or failed request shows its state on the screen that made it; no request is retried by the client, so a clock action is never sent twice (D-016).
- **Not doing / limitations:** No deep links, no request caching, no design system. Adding a router later is a contained change.
- **Challenged:** 2026-12-05, `code-review` at the milestone 6 close (Opus): keep: small and easy to explain live; the Oxlint drift is recorded.

## D-067: In development, the Vite dev server proxies `/api` to the API

- **Date:** 2026-12-05
- **Context:** The UI runs on the Vite dev server and the API on its own port. A browser calling another origin needs CORS, which `security-standards` wants as a strict allow-list and milestone 7 already plans.
- **Options considered:**
  1. The Vite dev server proxies `/api` to `http://localhost:5168`: one origin in the browser, no CORS.
  2. CORS on the API for the dev server's origin.
  3. The API serves the built UI from `wwwroot`.
- **Decision:** Option 1 (the user's choice, as recommended).
- **Why:** No backend change in this milestone, and CORS stays with milestone 7's hardening. Option 3 is the production shape, but it's a hosting decision with a slower edit loop.
- **Consequences:** Running the UI locally takes two terminals: `dotnet run` for the API and `npm run dev` for the UI. The UI calls relative `/api/...` paths, so the same code works behind any future reverse proxy.
- **Edge cases:** If the API isn't running, the proxy answers with an error, which the UI shows as "the server can't be reached" rather than as a login failure.
- **Not doing / limitations:** How the built UI is hosted in production (a CDN, or the API serving it) is a production-chapter item.
- **Challenged:** 2026-12-05, `code-review` at the milestone 6 close (Opus): keep with notes: any 5xx without a problem body reads as "unreachable", right for the dev proxy but to revisit behind a production reverse proxy.

## D-068: The admin UI shows the overdue list and the employees; corrections stay API-only

- **Date:** 2026-12-05
- **Context:** Milestone 5 built the admin endpoints (D-062). The UI has to pick which of them become screens.
- **Options considered:**
  1. The overdue list, the company's shifts and the employees; the correction API-only.
  2. Option 1 plus a correction form, which turns a local time in the company's zone into UTC.
  3. Only the overdue list and the employees.
- **Decision:** Option 1, then revised by the user after the plan draft: no company-shifts screen ("it doesn't have any value"). The admin sees the overdue list and the employees (list, create, deactivate), and clicks an employee to open a window with their shifts and total time for a chosen month (D-069). The correction stays API-only.
- **Why:** A list of every shift in the company answers no question an admin asks; one employee's month does, because it's what payroll needs. The correction form is the one screen that would turn a typed local time into an instant, the DST trap the brief warns about, and the browser has no built-in zone-to-UTC conversion.
- **Consequences:** `GET /api/admin/shifts` stays in the API without a screen. The overdue screen says that a forgotten clock-out is closed through the API, as the README shows.
- **Edge cases:** An `Employee` never sees the admin screens, but hiding them isn't the check: the server's `CompanyAdmin` policy is (D-062).
- **Not doing / limitations:** An admin can't close a forgotten clock-out without `curl`. The form, with the doubled October hour and the missing March hour, is deferred to milestone 8. Milestone 8 decided against the form (D-079).
- **Challenged:** 2026-12-05, `code-review` at the milestone 6 close (Opus): keep with notes: state the decision as what was built (overdue list, employees, the month window), since option 1's company-shifts screen was dropped.

## D-069: An employee's month: shifts and total time, computed on the server in the company's zone

- **Date:** 2026-12-05
- **Context:** The revised D-068 gives the admin a window per employee with their shifts and total time for a month picked from a drop-down of the months they worked. Which shift belongs to which month depends on the company's zone, and the total is payroll data.
- **Options considered:**
  1. A new endpoint, `GET /api/admin/employees/{id}/shifts?month=YYYY-MM`, returning the month's shifts, the total in seconds and the months to choose from.
  2. The UI pages through `GET /api/admin/shifts?employeeId=` and groups by month in the browser.
  - The month of a shift: (a) the month of its clock-in in the company's zone; (b) split at local midnight between months.
  - The months offered: (a) from the month of the first shift to the current month; (b) from a new hire date on `Employee`.
- **Decision:** Option 1, with the month of the clock-in (a) and the months from the first shift (a), all the user's choices, as recommended.
- **Why:** Bucketing by month in a zone and summing durations is payroll logic; it belongs on the server, tested against SQL Server, and the frontend standards forbid it in the browser. One shift in one month is easy to explain and check. The first shift gives the range without a schema change.
- **Consequences:** `AdminService` gains the month query: it turns the month's local start and end in the company's zone into UTC instants and selects shifts whose clock-in lies between them. The total is the sum of the closed shifts' durations from their UTC instants (D-017). The month defaults to the current one in the company's zone; the list isn't paged.
- **Edge cases:** A shift clocked in at 00:30 local on the 1st belongs to the new month even though its UTC instant is in the previous one; a month with a DST change totals the true durations; an open shift is listed but not counted; an employee with no shifts offers only the current month; a deactivated employee keeps their months; another company's employee is `404`; a malformed month, or one outside the range, is `400`.
- **Not doing / limitations:** A night shift across the month's last midnight counts entirely in the month it started, not split. No hire date, so months before the first shift aren't offered. No overtime or pay rules.
- **Challenged:** 2026-12-05, `code-review` at the milestone 6 close (Opus): keep with notes: test the skipped and doubled midnight (done at the close), put the rule in DATA.md (done), consider summing exact durations before truncating.

## D-070: Frontend tests with Vitest and React Testing Library, and a `web` job in CI

- **Date:** 2026-12-05
- **Context:** The UI has rules that touch the brief: it must never send a time, must show the company's zone, and must handle `409` and `503` as D-016 and D-013 say. Plan 01 deferred the `web/` build to CI in this milestone.
- **Options considered:**
  1. Vitest and React Testing Library on that behaviour, with `fetch` stubbed, and a CI `web` job that installs, type-checks, tests and builds.
  2. Option 1 plus Playwright end-to-end tests against the real API.
  3. No frontend tests; CI only builds `web/`.
- **Decision:** Option 1 (the user's choice, as recommended).
- **Why:** It proves the frontend rules in seconds. The backend's integration tests already prove the API end to end against SQL Server; Playwright would need the API, a database and a browser in CI, for little the integration tests don't already prove.
- **Consequences:** Tests check that clock requests carry no body or time, a `409` refreshes the state, a `503` asks to try again, times show in the company's zone with the process zone set elsewhere, a `401` returns to login, and an `Employee` sees no admin screen. The CI workflow gets a separate `web` job on Node 24.
- **Edge cases:** The zone test sets `TZ` to a zone far from Zurich, so a formatter that falls back to the browser's zone fails it.
- **Not doing / limitations:** No browser-level end-to-end tests and no visual checks; how the UI looks is reviewed by the user by hand.
- **Challenged:** 2026-12-05, `code-review` at the milestone 6 close (Opus): keep with notes: the logout test couldn't fail on what its title claims (fixed at the close).

## D-071: An admin can reactivate a deactivated employee

- **Date:** 2026-12-05
- **Context:** D-062 gave the admin deactivation only, so a mistaken deactivation, or an employee who returns, needed a new account with a new email, splitting their shift history in two. The user asked for a reactivate button while trying the UI.
- **Options considered:**
  1. `POST /api/admin/employees/{id}/reactivate`, the mirror of deactivate, with a button in the employee list.
  2. Keep deactivation final; a returning employee gets a new account.
- **Decision:** Option 1, the user's request.
- **Why:** The same person keeps one account and one history, so their months and totals stay together (D-069). It's the smallest change: one domain method, one endpoint, one button.
- **Consequences:** The employee can log in and clock again, with the same role and password. The endpoint is behind `CompanyAdmin` and the tenant filter, like deactivate. Reactivating takes no confirmation in the UI, since it's harmless to undo; deactivating keeps its confirmation.
- **Edge cases:** Reactivating an active employee is a no-op `200`; another company's employee is `404` and stays deactivated; a deactivated admin can't reactivate themselves (every admin call is refused, D-052), so another active admin must do it, and the last active admin can't be deactivated in the first place (D-062). An open shift left from before the deactivation is still open and flagged when overdue, and the employee can now clock it out themselves, which records it as ending at the provider's current time, possibly days later, with no way to correct it afterwards (D-065). The admin should close it with a correction before reactivating; the UI warns, and asks before clocking out any overdue shift. A token issued before the deactivation works again after a reactivation, until it expires (8 hours, D-059), since only the active flag is checked on each request (D-052); revoking tokens is a production-chapter item.
- **Not doing / limitations:** No audit entry for activation changes (the audit trail covers shifts, D-045); who deactivated or reactivated an employee, and when, isn't recorded. No reason field.
- **Challenged:** 2026-12-05, `code-review` at the milestone 6 close (Opus): keep with notes: reactivation lets an employee clock out a stale open shift at the provider's time; say so and guard it in the UI (done at the close: the edge case written here and in DATA.md, and a confirmation before clocking out an overdue shift).

## D-072: Rate limiting with the built-in limiter: login per email with a per-address ceiling, the clock endpoints per employee

- **Date:** 2026-12-05, login partition changed 2026-12-06
- **Context:** `security-standards` asks for rate-limited clock endpoints, and D-063 counts on login being limited, since it has no lockout and its timing can reveal which emails have accounts. Nothing was limited through milestone 6.
- **Options considered:**
  1. ASP.NET Core's built-in rate limiter: login per client IP address, the clock endpoints per employee from the token; `429` as a `ProblemDetails` with `Retry-After`; limits in configuration.
  2. Only login, per IP address.
  3. None in the app; a gateway or reverse proxy does it.
  4. (At the close's review) as option 1, but login per email, with a high per-address ceiling against floods.
- **Decision:** Option 1, with login changed to option 4 at the milestone 7 close (both the user's choice, as recommended).
- **Why:** It covers both places the standards and D-063 name, with no package. Partitioning the clock endpoints by the token's employee can't be dodged by changing address, and one employee's limit never blocks another's or another company's. The review showed that login per address alone breaks that promise: a whole office shares one address, every page reload is a new login (D-060), and 10 logins a minute would delay clock-ins, a payroll error. Per email is what slows guessing one account's password.
- **Consequences:** The clock policy sits on clock-in and clock-out only, the reads aren't limited; the per-address policy sits on the login endpoint; the per-email limit is checked in the login endpoint before the password, since a policy can't read the body. Fixed windows, limits under `RateLimiting` (`LoginPerAddress` 100, `LoginPerEmail` 5, `Clock` 10 per 60 seconds), validated at startup, so tests can set them low and the other tests high. The per-address ceiling is a flood guard sized for an office: a site where more than 100 people log in within a minute behind one address needs it raised. A refused request checks and writes nothing. The windows use the server clock, which the time rule allows: they aren't record times.
- **Edge cases:** Behind a proxy, every client shares the proxy's address unless forwarded headers are configured, so the per-address ceiling would be shared (production chapter). The email is keyed trimmed and in lower case, like the stored one, so case can't dodge it; an unknown email is limited the same way, so the answer reveals nothing. Someone guessing at one email can delay that one person's logins for a minute. A double click on the clock stays a `409` (D-016), well under the limit.
- **Not doing / limitations:** The counters live in one instance's memory, so several instances each allow the limit (production chapter: a shared store or the gateway). No account lockout, no limit on the admin endpoints.
- **Challenged:** 2026-12-06, change: partition login per email, not per IP only (shared office addresses). Done the same day. 2026-12-06 re-run, keep with notes: strict limit per (email, address), looser per email; ceiling is a flood guard.

## D-073: Structured logging with Serilog, enriched with the tenant, the employee and the correlation id

- **Date:** 2026-12-05
- **Context:** `backend-standards` and `ARCHITECTURE.md` promise structured logs with the tenant id and a correlation id; through milestone 6 the API logged plain text through the default `ILogger` console. A payroll dispute or a support call needs a log line tied to a company and a request.
- **Options considered:**
  1. The built-in `ILogger` with the JSON console formatter and a per-request logging scope.
  2. Serilog (`Serilog.AspNetCore`) with `LogContext` enrichment and its request logging.
- **Decision:** Option 2, Serilog (the user's choice after an in-depth comparison; Claude recommended option 1).
- **Why:** Flat properties on every event, one summary line per request with its status and timing, sinks added by configuration when logs are shipped, and the docs already said Serilog. Option 1 needed no package and less test setup, but gave nested scopes and no request summary.
- **Consequences:** A bootstrap logger logs failures before the host is built; events are written as compact JSON to the console; an enricher adds the company id, the employee id and the trace id (the same `traceId` every problem returns) to every event written during a request, including the exception handler's line for a `500` (changed from a log-context middleware at the close's review, which found that line without the ids). The request summary logs the method, the path without its query string, the status and the elapsed time, never headers. Tests read the events through a captured sink, so they check what production writes.
- **Edge cases:** A request with no token has no tenant: its events carry only the trace id. An exception's message could hold personal data, so messages we write never include emails, names or tokens, and a test scans the events for them.
- **Not doing / limitations:** Console only; shipping logs to a store, retention and alerting are production-chapter items.
- **Challenged:** 2026-12-06, keep with notes: enrich the 500 error line. 2026-12-06 re-run, keep.

## D-074: HTTPS redirection and HSTS outside Development and Testing; CORS from a configured allow-list

- **Date:** 2026-12-05
- **Context:** `security-standards` requires HTTPS and a strict CORS allow-list, never `AllowAnyOrigin` with credentials. Neither was set up; in development the UI reaches the API through the Vite proxy, so it needs no CORS (D-067).
- **Options considered:**
  1. Redirection and HSTS outside Development and Testing; CORS from `Cors:AllowedOrigins`, empty by default.
  2. CORS in the app; HTTPS left to the TLS-terminating host, documented.
  3. Neither until production.
- **Decision:** Option 1 (the user's choice, as recommended).
- **Why:** It meets the standard in code, and tests prove both. Development keeps plain `http://localhost:5168`, and Testing runs on the test server's `http`.
- **Consequences:** An `http` request in Production is redirected to `https`, and responses carry `Strict-Transport-Security`. A browser on an origin in the list may call the API with the `Authorization` header; any other origin gets no CORS headers. No credentials mode, since the token is a header, not a cookie.
- **Edge cases:** Behind a proxy that terminates TLS, the app sees `http` and would redirect forever unless the forwarded headers are configured (production chapter). An empty allow-list means no cross-origin browser calls at all, which is right while the UI goes through the proxy or the same origin.
- **Not doing / limitations:** No forwarded-headers setup, no certificate handling: both depend on the hosting, a production-chapter question.
- **Challenged:** 2026-12-06, keep with notes: TLS proxy, forwarded headers and /health over http in the production chapter. 2026-12-06 re-run, keep with notes: same as before.

## D-075: Durations are whole seconds, truncated, and a month's total is the sum of its rows

- **Date:** 2026-12-05
- **Context:** `durationSeconds` is the clock-out minus the clock-in, truncated to whole seconds, while the instants carry fractions of a second; the month total (D-069) adds those truncated values. Two review findings asked for a choice.
- **Options considered:**
  1. Keep the per-shift truncation, and the total as the sum of the shown durations; document both.
  2. Truncate per shift, but compute the total from the exact instants and truncate once.
  3. Send durations in milliseconds.
- **Decision:** Option 1 (the user's choice, as recommended).
- **Why:** An admin checking a payroll total adds up the rows; the total must match that sum. The loss is under a second per shift. Option 3 changes the contract for no gain in a time clock.
- **Consequences:** `API.md` states the truncation and that `totalSeconds` is the sum of the listed closed shifts' `durationSeconds`. The code already does this; nothing changes but the docs.
- **Edge cases:** A shift shorter than a second shows `0`. A month of many shifts can total a few seconds below the exact sum of its instants.
- **Not doing / limitations:** No rounding rules for pay (to the minute, to the quarter hour): those belong to a payroll export, not the time clock.
- **Challenged:** 2026-12-06, keep. 2026-12-06 re-run, keep.

## D-076: The production chapter is its own file, `documentation/PRODUCTION.md`

- **Date:** 2026-12-06
- **Context:** The brief asks for a short production chapter: what is still missing for paying customers, and what of it already exists in the code. Plans 00 to 07 deferred many items to it.
- **Options considered:**
  1. A new `documentation/PRODUCTION.md`, linked from the top of the README.
  2. A section at the end of the README.
  3. A section in `DECISIONS.md`.
- **Decision:** Option 1 (the user's choice, as recommended).
- **Why:** The README stays a run guide, the chapter is one link to point to in the interview, and it can be grouped (security, data, operations, product) without crowding other docs.
- **Consequences:** Two parts: what's missing, each with why it matters for paying customers, and what exists, each with the file or decision to look at. Every item the plans deferred to it is cross-checked in milestone 8, step 2.
- **Edge cases:** An item that is half built (for example a failover-ready time source with one provider) appears in both parts, saying which half is which.
- **Not doing / limitations:** No estimates or a roadmap order; the chapter states what is missing and why, not when.
- **Challenged:** 2026-12-06, code-review at the milestone 8 close (Opus): keep.

## D-077: The process decisions are rewritten in full, keeping their ids

- **Date:** 2026-12-06
- **Context:** D-002 to D-010 and D-021 to D-029 were recorded briefly in milestone 0, with the promise that milestone 8 rewrites them in the full format (D-026). The brief asks DECISIONS.md for alternatives, edge cases, what we chose not to do and known limitations.
- **Options considered:**
  1. Rewrite each in the full format, keeping its id, and remove the "Recorded briefly" section.
  2. Merge related ones into fewer full entries, leaving the old ids as one-line pointers.
- **Decision:** Option 1 (the user's choice, as recommended).
- **Why:** It keeps the promise of D-026, meets `complete-mvp` check 6 (no brief entries), and every id that plans and docs cite still leads to its decision.
- **Consequences:** 18 short full entries, each saying what the process really did, including where a later decision changed it (for example D-026 dropping the devil's advocate step from D-005).
- **Edge cases:** A decision later replaced keeps its entry and points to the one that replaced it.
- **Not doing / limitations:** No new process decisions are made by the rewrite; it records what was decided and practised.
- **Challenged:** 2026-12-06, code-review at the milestone 8 close (Opus): keep with notes: D-026 named the wrong `/devil-advocate` run and D-003 the wrong milestone; D-022 and D-025 described checks no rule holds; D-062 and D-068 lacked pointers to D-071 and D-079. All fixed before the merge.

## D-078: The notes on working with Claude Code are one page, `documentation/CLAUDE_CODE_NOTES.md`

- **Date:** 2026-12-06
- **Context:** The brief asks for the Claude Code artifacts and for where the tool helped and where we had to correct it. Each plan logs its corrections, but no page reads across them.
- **Options considered:**
  1. A new `documentation/CLAUDE_CODE_NOTES.md`: where it helped, every correction grouped by kind with links to each plan's table, and what changed in the workflow because of them.
  2. A section in `AI_DEVELOPMENT_GUIDE.md`.
  3. Only the plans' tables, as they are.
- **Decision:** Option 1 (the user's choice, as recommended).
- **Why:** It answers the brief's question directly on one page, while the plans keep the raw log it links to.
- **Consequences:** The page must match the plans' tables; milestone 8, step 3 cross-checks it. The README links to it.
- **Edge cases:** A correction that led to a workflow change (for example a bite check on every test that must be able to fail) is listed with the change it caused.
- **Not doing / limitations:** It summarizes; the plans stay the source of record.
- **Challenged:** 2026-12-06, code-review at the milestone 8 close (Opus): keep with notes: the counts are written out, so they are re-counted after the final gates (step 7).

## D-079: No correction form in the UI: the forgotten clock-out's correction stays an API

- **Date:** 2026-12-06
- **Context:** D-068 left the correction of a forgotten clock-out (D-065) without a form, and plans 04 to 06 deferred the decision to milestone 8. A form must turn a local time in the company's zone into UTC, which is ambiguous on the autumn fall-back hour and impossible in the spring-forward gap.
- **Options considered:**
  1. No form: the correction stays `POST /api/admin/shifts/{id}/close`, with a curl example in the README; the production chapter lists the form.
  2. Build the form in the admin's overdue list, asking which hour on the fall-back and refusing the gap, with Vitest tests on both Zurich changes.
- **Decision:** Option 1 (the user's choice, as recommended).
- **Why:** The brief asks for a simple UI with the emphasis on the backend. The correction's rules, validation and audit are built and tested in the API, and the form's DST handling would be the riskiest UI code in the MVP.
- **Consequences:** An admin corrects a forgotten clock-out with the API, in UTC; the UI lists the overdue shifts and says to correct them. The README shows the call.
- **Edge cases:** The DST-ambiguous local hour never reaches the API: it takes a UTC instant with `Z`, so the ambiguity is the caller's, and the README example uses UTC.
- **Not doing / limitations:** No form, so correcting needs a tool that can send an authenticated request; listed in the production chapter.
- **Challenged:** 2026-12-06, code-review at the milestone 8 close (Opus): keep.

## D-080: The final gates run after milestone 8 closes, and the `grade-me` loop ends when no red flag is left

- **Date:** 2026-12-06
- **Context:** Before the repo is shared, `/complete-mvp` and the `grade-me` loop must pass (D-005, D-010). `complete-mvp` check 1 needs every milestone closed, and plan 00 asked for an end condition for the loop.
- **Options considered:**
  1. Close milestone 8 with `/complete-milestone` and merge; then `/complete-mvp` (with a whole-repo `code-review`) and `grade-me` on `main`, fixes on a short `submission` branch; the loop ends when `grade-me` reports no red flag.
  2. The same order, with a fixed number of `grade-me` runs.
- **Decision:** Option 1 (the user's choice, as recommended).
- **Why:** The order satisfies `complete-mvp` check 1, and a severity bar ends the loop on the quality that matters rather than on a count.
- **Consequences:** Findings below a red flag go into the production chapter or the known limitations. Each run's result is recorded in plan 08. The `submission` branch is merged after the user approves, like a milestone.
- **Edge cases:** A red flag that needs a product decision goes to the user as a choice, not a silent fix.
- **Not doing / limitations:** The gates' fixes land after milestone 8's close, on their own branch.
- **Challenged:** 2026-12-06, code-review at the milestone 8 close (Opus): keep with notes: the reviewer suggested a cutoff after which red flags left become known limitations; the user decides on one only if the loop needs it.
