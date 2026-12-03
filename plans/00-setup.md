# Plan Milestone 00: Setup

- **Milestone:** 0, "Setup" (milestone 0 in `documentation/PROJECT.md`: repo, docs, `CLAUDE.md`, AI development guide)
- **Branch:** `milestone-0`
- **Status:** done (2026-12-03). Steps 1–5 and 7–9 done, step 6 cancelled (D-026). Merged into `main` after the fifth closing review
- **Date:** 2026-12-02

## Goal

Finish the project setup, so that every later milestone can follow the standard workflow. What's left of the setup is the Claude Code tooling described in `documentation/AI_DEVELOPMENT_GUIDE.md`: `CLAUDE.md`, the scoped rules, the skills and the agents. Once they exist, we use them on the decisions made so far.

### Exception to the standard workflow

When this plan was written, the workflow was plan → identify decisions → devil's advocate → record → build (the devil's advocate step was later dropped, D-026). Milestone 0 couldn't follow that order, for two reasons:

- **Part of the setup was done before this plan.** The repo, `ASSIGNMENT.md`, the `documentation/` folder (project, architecture, data, AI development guide) and `DECISIONS.md` (D-001 to D-018) were created during planning, before any plan existed. This plan doesn't redo them. It covers what's left of the setup and brings that earlier work under the workflow (steps 6–7).
- **The workflow depends on tools this milestone builds.** `devil-advocate`, `decision-document` and `complete-milestone` don't exist yet.

So milestone 0 runs in this order:

1. **Finish the repo setup and build the AI tools first** (steps 1–5).
2. **Then go back** and bring the earlier decisions under the workflow (steps 6–7). *Changed after step 5 (D-026):* the devil's advocate review is dropped and the full-format rewrites move to the milestones that build each decision, so step 6 is cancelled and step 7 shrinks to short entries and name fixes.
3. **Then continue as normal:** settle the open enforcement question and close the milestone (steps 8–9).

## Scope

**In scope**
- `CLAUDE.md` at the repo root.
- A hardened `.gitignore`, so the git standard's "never commit secrets" is backed by the repo itself, not just by the rule.
- `.claude/rules/`: the backend and security standards, each scoped to file paths.
- `.claude/skills/`: devil-advocate, decision-document, test, complete-milestone, complete-mvp.
- `.claude/agents/`: code-review and grade-me.
- A short `DECISIONS.md` entry for each of this plan's decisions (D-020 to D-029), and current tool names throughout. *Originally:* a devil's advocate review and a full-format rewrite of every decision, moved out by D-026.
- A decision on the open question: how much of the workflow to enforce with tools.

**Out of scope**
- Any application code, solution structure or CI. CI belongs to milestone 1 ("Skeleton") if the enforcement decision keeps it.
- `.claude/settings.json` (permissions). It was suggested but not decided. It can be added later without affecting anything here.
- The threshold for flagging a forgotten clock-out. That belongs to the plan for the clock-in/out milestone.
- The full-format rewrite of `DECISIONS.md`: each decision in the milestone that builds it, the process decisions in milestone 8 (D-026).

## Decisions

These are made in this milestone, and each has an entry in `DECISIONS.md`: decisions 1–4 and 7 are D-021 to D-025 (short entries, step 7), decision 5 is D-027 (step 8), decision 6 is D-020, decision 8 is D-026, decision 9 is D-028, and decision 10 is D-029. The `code-review` run that closes the milestone critiques them all.

1. **File naming (agreed).** No `-skill`, `-agent` or `-rule` suffix in file or folder names, because the folder already says what each file is (`.claude/skills/`, `.claude/agents/`, `.claude/rules/`). So we get `/devil-advocate`, `code-review` and `backend-standards.md`. The guide is updated to the same names.
2. **Read-only agents (agreed, revised in step 5).** Both agents get Read, Grep, Glob and Bash, so they can run `git log`, `git diff` and the tests themselves. Read-only is **stated in each agent's instructions, not enforced**: Bash can't be limited to specific commands in an agent's `tools:` list, so an agent could still write. Alternatives rejected: no Bash (the caller would pass in the diff and the log), project deny rules in `.claude/settings.json` (they also block the main session and can't cover every way to write), and a per-agent allowlist hook (an extra script to maintain). Known limitation.
3. **What `CLAUDE.md` contains (agreed, built in step 1).** `CLAUDE.md` usually also lists the project's commands, such as how to build, run and test (`dotnet build`, `dotnet test`), so Claude doesn't have to guess them. There's no code yet, so there are no commands to list. In milestone 0 it holds a short project summary, the hard time rule, the two general rules (plan and git), a 5-line workflow summary and links to the docs. The commands section is added in milestone 1, when the solution exists.
4. **Plan header format (agreed).** Plan files are named `plans/NN-short-name.md` with no milestone prefix, since the number already identifies the milestone. Inside, the title is `Plan Milestone NN: <name>`. Added to the plan standard in `CLAUDE.md`.
5. **Workflow enforcement (agreed in step 8, D-027).** CI only: a GitHub Actions run builds and tests every push, set up in milestone 1. No hooks or analyzers forcing workflow steps.
6. **Test categories stay in the `test` skill (agreed, D-020).** The list of required test categories is development content and probably belongs in `documentation/`, but moving it now adds a document to maintain before any test exists. Kept in the skill to avoid scope creep. Recorded in full format, since `decision-document` now exists.
7. **The user chooses each agent run's model (agreed).** Before every agent run, Claude asks whether to use Claude Fable 5.2 or Opus 5.5. Fable is more capable but isn't in the user's plan; it can be paid for separately, and the user decides each time whether it's worth it. For `code-review`, Claude recommends a model based on the milestone and its scope, but never chooses. The agent files default to Opus 5.5 (`model: opus`, default effort), and the choice is passed as the model when the agent runs. The rule is in `CLAUDE.md` ("Agent model") and in `complete-milestone`. Alternatives: always Opus (no extra cost, but weaker reviews where they matter most), or always Fable (best reviews, paid on every run). A faster model such as Sonnet would review less thoroughly.
8. **Ship the product before polishing the process (agreed after step 5, D-026).** The `grade-me` baseline scored 2 of 5: strong process, no code with 2.5 days left. So the devil's advocate is dropped as a workflow step. Decisions are still critiqued manually by you when they're proposed and approved, and the `code-review` agent checks them again at each milestone's close, and `/devil-advocate` stays available on request. The full-format rewrites move out of milestone 0: each decision is rewritten in the milestone that builds it, while the context is fresh, and the process decisions in milestone 8. New decisions from milestone 1 on are written in the full format straight away. Steps 6 and 7 change accordingly.
9. **Milestone vs. MVP (agreed at step 9, D-028).** A milestone is a project stage, and the MVP is the delivered product. The docs and the branch used "MVP N" for milestones, which confused the user. Everything now says "milestone N", the plan title is `Plan Milestone 00`, and the branch is renamed from `mvp-0` to `milestone-0`. Commits made before this still say "MVP 0"; history isn't rewritten.
10. **Minor findings don't block the gate (agreed at step 9, D-029).** After four closing reviews, each finding only smaller wording issues, `/complete-milestone` now fails a check only on something that matters. Minor findings and nits are carried into the next milestone's plan.

## Steps

| # | Step | Output |
|---|------|--------|
| 1 | Write `CLAUDE.md` | `CLAUDE.md` |
| 2 | Harden `.gitignore` against secrets | `.gitignore` also covering certificates and keys (`*.pfx`, `*.pem`, `*.key`), `secrets.json`, `CLAUDE.local.md`, local database files (`*.mdf`, `*.ldf`) and publish profiles |
| 3 | Write the scoped rules | `.claude/rules/backend-standards.md`, `.claude/rules/security-standards.md` with `paths:` headers |
| 4 | Write the skills | `.claude/skills/<name>/SKILL.md` for devil-advocate, decision-document, test, complete-milestone and complete-mvp |
| 5 | Write the agents | `.claude/agents/code-review.md`, `.claude/agents/grade-me.md` |
| 6 | ~~Run devil's advocate on D-001 to D-020 and on plan decisions 1–4 and 7~~ **Cancelled (D-026).** The `code-review` run in step 9 critiques the decisions instead | — |
| 7 | Record plan decisions 1–4, 7 and 8 as short entries D-021 to D-026, and replace the old suffixed names (`test-skill`, `grade-me-agent`…) everywhere in `DECISIONS.md`. *Originally* also a full-format rewrite of D-002 to D-019, moved to the milestones that build each decision (D-026) | `DECISIONS.md` with an entry for every decision and the current names |
| 8 | Decide workflow enforcement | D-027 in `DECISIONS.md`: CI only. The CI work is in the deferred table for milestone 1 |
| 9 | Close the milestone | `complete-milestone` passes, then merge `milestone-0` into `main` after your approval |

One commit per step at least, following the git standard. Steps 1–5 are committed per file group, so the history shows each tool being added.

## Verification

Performance tests are out of scope (D-001). Unit and integration tests don't apply, because there's no application code.

| # | What is checked | How | Why this method |
|---|-----------------|-----|-----------------|
| 1 | `CLAUDE.md` is loaded and says what we intend | **Manual test:** start a new Claude Code session in the repo and ask it about a rule that only `CLAUDE.md` contains. It must answer correctly without calling any tool. Then confirm from that session's transcript that `CLAUDE.md` was added at startup. **Manual review:** you read the file. **Result (2026-12-02): passed.** Session `07d0d12a` listed all 7 git-standard rules with no tool calls, and both new sessions' transcripts show `CLAUDE.md` loaded before the first reply | Loading can only be checked in a real session. The content is a judgment call. `/memory` in the VS Code panel didn't list `CLAUDE.md`, so it isn't used as the check |
| 2 | Secret files are ignored, and nothing secret is already tracked | **Manual test:** `git check-ignore -v` on a sample path of each kind (`.env`, `x.pfx`, `secrets.json`, `CLAUDE.local.md`, `appsettings.Production.local.json`) must name the matching rule. `git ls-files` must list no such file. Files we want committed (`.env.example`, `CLAUDE.md`, `.claude/settings.json`, `.claude/rules/*`, `appsettings.json`, `appsettings.Development.json`) must **not** be ignored. **Result (2026-12-02): passed.** All 14 secret sample paths are matched by a rule, none of the 7 wanted files is ignored, and no tracked file matches a secret pattern | Proves the patterns actually match, and aren't so broad that they hide files we need |
| 3 | Each rule loads only for matching files | **Manual test:** create throwaway `RuleCheck.cs` and `appsettings.json` files, ask a new session to read them, then check its transcript: no rule at startup, and both rules loaded after the reads. **Manual review:** you read both rules. **Result (2026-12-02): passed.** Session `f55c6126` started with `CLAUDE.md` only, and both rules were added only after the files were read. **Deferred to milestone 1:** the session read both files together, so `appsettings*.json` triggering the security rule *on its own* isn't isolated. It will be checked the first time a real `appsettings.json` is opened alone | Planned as fully deferred, because no matching files existed. Throwaway files made a real test possible now. Only the isolated `appsettings` case is left |
| 4a | `devil-advocate` works | **Manual test:** run it on D-017 (UTC only). Expect a verdict, the alternatives, the failure modes and likely interview questions. **Manual review:** you read the skill. **Result (2026-12-03): passed.** Verdict "keep with notes", with every section of the template. It found real risks: the repeated hour when clocks fall back, EF Core returning `Kind=Unspecified`, and changes to the company's zone | A real decision with a known answer shows whether the output is useful |
| 4b | `decision-document` works | **Manual test:** use it to record a decision, and check the entry matches the standard format. **Manual review:** you read the skill. **Result (2026-12-03): deferred.** Reviewed and approved, and D-020 was written in the skill's format. But `/decision-document` itself was never run: step 7 only wrote short entries (D-026). The full run moves to the first full-format entry, milestone 1 or 2 (see "Deferred to later milestones") | This is the format the rest of `DECISIONS.md` will copy |
| 4c | `test` works with nothing to test | **Manual test:** run it now. Expect "no test projects found" plus a list of all five required test categories as missing. **Manual review:** you read the skill. **Result (2026-12-03): passed.** Reviewed and approved. The run reported "No test projects found" and listed all 5 categories as missing. Its verdict is "not ready", because the skill has no "not applicable" option. **Exception for milestone 0:** milestone 0 has no code, so the "not ready" verdict doesn't block its commits. The skill is left unchanged | Its job includes reporting missing categories, so an empty repo is a valid test |
| 4d | `complete-milestone` works | **Manual test:** step 9 runs it on milestone 0 itself. **Manual review:** you read the skill. **Result (2026-12-03): reviewed and approved. Run at step 9** | Real use is the best check |
| 4e | `complete-mvp` works | **Manual test:** a dry run now. Expect most checks to fail with clear reasons (no code, no README). **Manual review:** you read the skill. **Result (2026-12-03): passed.** Reviewed and approved. The dry run failed 9 of 10 checks, each with a clear reason (no code, README, tests, production chapter or agents). Check 4 passed only because there's no code yet, and the evidence said so | Shows it reports failures clearly, not that it passes |
| 5a | `code-review` agent works | **Manual test:** run it on the `milestone-0` branch. Docs-only changes are still a real test of the documentation-alignment check. **Manual review:** you read the agent file. **Result (2026-12-03): passed.** Ran on Opus (your choice, after the recommendation). It used the template and found 2 important and 14 minor findings, including a `complete-milestone` gate that could never pass. No files were changed | Its doc-alignment check is exactly what milestone 0 needs |
| 5b | `grade-me` agent works | **Manual test:** run it now to get a baseline grade. Expect a low score and a list of likely interview questions. **Result (2026-12-03): passed.** Ran on Opus (your choice). Overall 2 of 5: Claude artifacts 4, commit history 3, code, README, production chapter and live-change readiness 1. Its top red flag, no code with 2.5 days left and process outweighing product, led to dropping the devil's advocate from the workflow and deferring the `DECISIONS.md` rewrite to milestone 8 | A baseline is useful later, to show progress |
| 5c | Agents are as read-only as the tools allow | **Manual review:** each agent file's `tools:` list is exactly Read, Grep, Glob, Bash (no Edit, Write, Agent or Skill), and its instructions state the Bash limits and that read-only isn't enforced. **Manual test:** the transcripts of the 5a and 5b runs show Claude asked which model to use first, and the agent ran on the model the user chose (decision 7). **Result (2026-12-03): passed.** Both files list exactly Read, Grep, Glob, Bash and state the limitation. You reviewed both files (and caught a formatting bug in `grade-me`). Claude asked before 5a and 5b, and both ran on Opus as chosen. Neither run changed a file | The tool list removes the editing tools. Bash can still write, so the instructions and the stated limitation are the rest of the check (decision 2) |
| 7 | Every plan decision has an entry, and no old names are left | **Manual test:** search `DECISIONS.md` for `-skill`, `-agent`, `-rule` and the old spelling `complete-MVP` (no hits expected), and check D-020 to D-026 exist. **Manual review:** you read the new entries. Whether the decisions *hold up* is checked by the `code-review` run in step 9 (D-026) | A search proves the names are gone. The critique belongs to the review that closes the milestone. **Result (2026-12-03): search passed.** The only hits are D-021 and D-022, which use the words on purpose (D-021 names the suffixes, D-022 says "per-agent"). D-020 to D-026 exist (and D-027 from step 8). **Manual review passed:** you reviewed and approved D-021 to D-027 |
| 8 | The enforcement decision is recorded and consistent | **Manual review:** you approve D-027. **Manual test:** `DECISIONS.md` has no "Open, not yet decided" item left, and `PROJECT.md` lists enforcement as answered. **Result (2026-12-03): passed.** You approved D-027 (commit `fe06bb0`), the open section is gone, and `PROJECT.md` lists it as answered | A decision is yours to approve. The search shows no doc still treats it as open |
| 9 | The milestone is complete | `complete-milestone` checklist, including a `code-review` agent run on the whole branch | This is the standard gate for every milestone |

## Risks

- **Time.** The deadline is Sunday 6 Dec at 10:00, and building the tools takes time away from the product. *Mitigation:* keep each skill and agent short (one screen). Milestone 0 should take hours, not a day.
- **Claude reviewing its own tools.** The agents and skills are written by Claude and tested by Claude. *Mitigation:* your manual review of every file (steps 1–5) is the real check. The agent runs only show that the tools work.
- **Decisions are no longer challenged by the devil's advocate** (D-026). *Mitigation:* you critique every decision manually when it's proposed and approved, the `code-review` run that closes each milestone checks them again, and `/devil-advocate` is still available for one that needs a deep challenge.
- **Skills don't trigger, or trigger at the wrong time.** *Mitigation:* we invoke skills explicitly with `/name` in this project, so we don't depend on Claude matching them automatically.
- **Path-scoped rules are only partly verified.** Verification 3 passed, except that `appsettings*.json` triggering the security rule on its own isn't isolated yet. *Mitigation:* recorded as a deferred check in milestone 1 (see Verification, step 3).

## Done criteria

- [x] `CLAUDE.md`, the hardened `.gitignore`, 2 rules, 5 skills and 2 agents exist, each reviewed by you.
- [x] Each verification in the table above has passed, or is recorded as deferred with a reason.
- [x] Every decision in this plan has an entry in `DECISIONS.md` (D-020 to D-029), with the current tool names. The full-format rewrites are spread over the milestones that build each decision (D-026).
- [x] The workflow-enforcement decision is recorded (D-027).
- [x] `AI_DEVELOPMENT_GUIDE.md` matches what was built, including the final names.
- [x] `complete-milestone` passes, and `milestone-0` is merged into `main` after your approval.

## Closing review (step 9)

`/complete-milestone` ran five times on 2026-12-03, each time with `code-review` on Opus (your choice).

**First run:** 2 important and 10 minor findings. Fixed: the unticked done criteria, 4b recorded as deferred, and step 8's verification row. The `/test` gate failing on missing categories is accepted as a limitation and carried into later plans (deferred table). The other minor findings were superseded by the second run, which re-reported the ones that still applied.

**Second run:** no important findings, 9 minor and 5 nits. Each one is handled:

| # | Finding | Outcome |
|---|---------|---------|
| 1, 2 | The banned-clock list misses `DateTime.Today`, `TimeProvider.System` and SQL clock defaults, and nothing enforces it at build time | Deferred to milestone 1 |
| 3 | A forgotten clock-out can only be closed "now", which leaves a wrong payroll record that can't be corrected | Deferred to milestone 4 |
| 4 | No plausibility check on the time value, and the two providers can disagree by seconds | Deferred to milestone 2 |
| 5 | The `/test` limitation wasn't carried into later plans | Fixed: deferred row for milestone 1–3 |
| 6 | D-020's trigger (move the test categories to `documentation/`) has fired, and forgotten clock-outs have no test category | Deferred to milestone 8; the category question goes with #3 to milestone 4 |
| 7 | Decisions are only critiqued after they're built on | Rejected: every decision is critiqued manually by you when it's proposed and approved. The `code-review` run at the close is a second check (D-026) |
| 8 | The `grade-me` loop has no exit before the deadline | Deferred to milestone 8 |
| 9 | `decision-document` still says "after /devil-advocate", and nothing writes the critique back into "Challenged" | Fixed after the fourth run: the description no longer mentions devil's advocate, and `complete-milestone` writes the review's critique into each decision's "Challenged" line |
| 10–12 | Wrong recorded search result, the old spelling `complete-MVP` in the scope, and finding counts that didn't add up | Fixed |
| 13 | The dismissed findings weren't listed | Fixed: this table |
| 14 | Agents may run tests but are told never to create a file (test output does) | Deferred to milestone 1, when tests exist |

**Third run** (after the milestone/MVP rename, D-028): no important findings, 5 minor and 2 nits. Fixed: the rename had turned the old spelling `complete-MVP` into the correct name in two lines that describe the old spelling (#1); the missing Claude correction for the "MVP N" naming (#3); the plan's decision map stopping at D-026 (#6); the workflow description in the opening (#7). Recommendations accepted: full-format rewrites spread over the milestones that build each decision (#2); provider retry deferred to milestone 2 (#4); audit timestamp source deferred to milestone 3 (#5).

**Fourth run:** no important findings, 4 minor and 1 nit. Check 6 failed because the third run's fix left four plan lines saying the rewrites happen in milestone 8. Fixed: those lines (#1); the `decision-document` description and the missing write-back of critiques into "Challenged", now needed from milestone 1 on (#2); `PROJECT.md` reading as if code analyzers were rejected (#3); the D-017 notes split between milestones 2 and 3 (#4); the run count here (#5). After this run you decided that minor findings no longer block the gate (D-029).

**Fifth run:** no important findings, 3 minor and 4 nits, so the gate passed under D-029 and you approved the merge. The 7 findings are fixed on a separate branch, `milestone-0-review-fixes`, for your review.

## Deferred to later milestones

Findings from reviews (`code-review`, `grade-me`, devil's advocate) and decisions that belong to a later milestone. Each must appear in that milestone's plan.

| Finding | Moves to | What to do there |
|---------|----------|------------------|
| D-017 notes, provider side (devil's advocate, 2026-12-03) | Milestone 2, Time source | Use a provider answer with an offset or a Unix timestamp, because a bare local time is ambiguous in the repeated October hour. Log the provider's raw answer. Extend the `Dst` test category to cover the repeated hour, not only durations |
| D-017 notes, database side | Milestone 3, Domain + data | Set `Kind=Utc` when reading times from the database. Decide whether to block company zone changes or snapshot the zone on each shift |
| `Idempotency-Key` vs `409` on a double click (ARCHITECTURE vs D-016) | Milestone 4, Clock in/out API | Decide whether a repeat with the same key replays the first response or returns `409`, and how long keys are kept. Align ARCHITECTURE, D-016 and the `DoubleClock` test category |
| Login when the same email exists in two companies | Milestone 5, Auth | Decide how login finds the company before a token exists, and how `Employee` links to the Identity user, without bypassing tenant isolation |
| No rule loads for `web/**`, `docker-compose*.yml` or `launchSettings.json` | Milestone 1, Skeleton | Extend the rules' `paths:` to cover them, so the browser-clock ban, CORS, token storage and the SQL Server SA password are covered |
| The `test` skill checks "SQL Server running" | Milestone 1, Skeleton | With Testcontainers, check that Docker is running instead |
| Isolated `appsettings*.json` rule-loading check | Milestone 1, Skeleton | See Verification, step 3 |
| CI build and test (D-027) | Milestone 1, Skeleton | A GitHub Actions workflow that builds the solution and runs the tests on every push |
| Tenant isolation relies only on EF global query filters (`grade-me` baseline) | Milestone 3, Domain + data | Filters can be skipped with `IgnoreQueryFilters()` or raw SQL, and don't apply to inserts. Decide on a second layer, such as a `SaveChanges` check that sets and verifies `CompanyId`, or SQL Server row-level security, and cover cross-tenant writes in the `TenantIsolation` tests |
| Full-format rewrite of the product decisions, in the milestone that builds each (D-026) | Milestone 2: D-011, D-012, D-013, D-017. Milestone 3: D-019. Milestone 4: D-014, D-015, D-016. Milestone 6: D-018 | Rewrite each with `/decision-document` while building it. New decisions from milestone 1 on are written in the full format straight away |
| Full-format rewrite of the process decisions (D-026) | Milestone 8, Docs & submission | Rewrite D-002 to D-010 and D-021 to D-029 with `/decision-document` |
| Verification 4b: a real `/decision-document` run | First full-format entry, milestone 1 or 2 | Run the skill and check the entry matches the standard format |
| No decision on retrying a time provider (third closing review #4) | Milestone 2, Time source | "Limited retry" was dropped from `ARCHITECTURE.md` without a decision. Decide whether each provider is retried within a time budget, or failover replaces retry, and record it |
| Time source of audit timestamps (third closing review #5) | Milestone 3, Domain + data | Decide where `ShiftAuditEntry.AtUtc` comes from. Recommended: the audit entry for a clock action uses the same `ITimeSource` instant as the shift. State it in `DATA.md` and the rule |
| `/test` fails while required test categories are missing | Milestone 1–3 | The categories arrive in milestone 2–4. Each plan states which are expected to be missing, as an exception, so `/test` and `complete-milestone` aren't failed by structure alone |
| Banned-clock list incomplete and not enforced at build time (closing review #1, #2) | Milestone 1, Skeleton | Add `DateTime.Today`, `TimeProvider.System` and SQL clock defaults (`SYSUTCDATETIME()`, `GETUTCDATE()`) to the rule, `CLAUDE.md`, `code-review` and `complete-mvp`. Decide on `Microsoft.CodeAnalysis.BannedApiAnalyzers` with warnings as errors in CI |
| Agents run tests but are told never to create a file (closing review #14) | Milestone 1, Skeleton | Reword both agents: build output and test artefacts are allowed |
| Time value plausibility and skew between providers (closing review #4) | Milestone 2, Time source | Decide on a plausibility bound (for example against the other provider), and how clock-out handles a provider whose time is a few seconds behind clock-in's |
| Forgotten clock-out can't be corrected (closing review #3, #6) | Milestone 4, Clock in/out API | Decide between a minimal audited admin "close shift at time X" and recording it as a payroll-accuracy limitation. Decide whether forgotten clock-outs need a required test category |
| D-020's trigger has fired (closing review #6) | Milestone 1, Skeleton | Move the required test categories to `documentation/` before milestones 2–4 build and reference them, so the copies can't drift (moved up from milestone 8 after the fifth review) |
| `grade-me` loop has no exit (closing review #8) | Milestone 8, Docs & submission | Set a time limit or a severity bar for ending the loop before the deadline |

## Claude corrections

This is where corrections are stored. Every plan has its own "Claude corrections" section (`plan-standard`), and the final write-up collects them from all the plans. Corrections from the setup phase, before this plan, are recorded here so they aren't lost. Each one also led to a decision in `DECISIONS.md`.

| # | What Claude got wrong | How it was caught and fixed |
|---|----------------------|-----------------------------|
| 1 | Said rules in `.claude/rules/` are "imported from `CLAUDE.md`" | The user asked whether rules are documented. Checking the official docs showed they load automatically and can be scoped to paths. Guide fixed (D-003) |
| 2 | Put roles (Employee/Manager/Admin) in the security standard, which also contradicted `ARCHITECTURE.md` (`CompanyAdmin`/`Employee`) | The user flagged that roles are product design, not a security standard. Moved out (D-009) |
| 3 | Named the time interface `IZurichClock` and hard-coded the zone | The user asked "what happens when the customer is in London?" Zone moved to the company, interface renamed `ITimeSource` (D-011) |
| 4 | Designed storage with a time offset per record, then with `datetimeoffset` plus a UTC column | The user pointed out the offset adds nothing when the company zone is known. Switched to UTC only (D-017) |
| 5 | Designed `complete-mvp` as the per-milestone gate, and had sharing the repo happen before the grade-me loop | The user split it into `complete-milestone` (per milestone) and `complete-mvp` (final), with the repo shared only after grade-me (D-005, D-010) |

**During milestone 0**

| # | What Claude got wrong | How it was caught and fixed |
|---|----------------------|-----------------------------|
| 6 | The first draft of this plan scoped milestone 0 as "AI tooling" only, which didn't match milestone 0 in `PROJECT.md` (repo, docs, `CLAUDE.md`, guide). It also named the file `00-mvp-0-ai-tooling.md`, repeating the milestone number | Caught in the user's plan review. The plan is now titled "Setup", says the repo and docs were done before the plan, and is named `00-setup.md` |
| 7 | The plan had no step to back the git standard's "never commit secrets" with a hardened `.gitignore`. Claude wrote the rule but didn't plan the change that enforces it | Caught by the user during step 1. Added as step 2, with `git check-ignore` as its verification |
| 8 | Defined "decision vs. correction" purely by where the change lands (docs or plan = decision, code = correction), turning the user's rule of thumb into a hard rule | The user clarified it's an indicator, not a rule. Adding the `.gitignore` step edits the plan but is a correction. The definition was reworded in `CLAUDE.md`, the guide and `DECISIONS.md` |
| 9 | Specified `/memory` as the check that `CLAUDE.md` is loaded, without knowing how `/memory` behaves in the VS Code panel. It didn't list the file even though the file was loaded | The user ran the check and reported it failing. The session transcripts showed the file was loaded. The check was replaced with a behavioral test plus a transcript check |
| 10 | When writing the guide, put "clock events are append-only, never an update" in the security standard. That contradicted `DATA.md`, where clock-out updates the shift row (`rowversion`, `ShiftAuditEntry`). Then, in step 3, reworded it in the rule file without asking first | Claude found the contradiction while writing the rule. The user asked for a full explanation of the unexplained change, then chose to keep the current model (D-019) and the new wording: no hard deletes, and every change writes an audit entry |
| 11 | Decision 2 claimed that giving the agents "read-only tools" including Bash would make read-only "enforced, not just stated". Bash can run any command, and an agent's `tools:` list can't narrow it | Claude checked the official sub-agent docs while writing the agents. The user chose to keep Bash and state the limitation clearly. Decision 2 and verification 5c were reworded |
| 12 | Asked for "the strongest model available in my tier", Claude set the agents to Claude Fable 5.2 without considering that not every model is open to every subscription level. Then it raised the effort to `xhigh`, which the user hadn't asked for | The user said Fable isn't available on their plan and that no higher effort is needed. The agents now use Opus 5.5 at its default effort (decision 7) |
| 13 | In `grade-me.md`, put the "Senior-level signals" list (numbered from 7) straight under its bold heading. A Markdown list that doesn't start at 1 can't follow a line of text directly, so items 7–10 rendered as one paragraph | The user saw the broken formatting in the editor preview. Fixed with a blank line after both list headings |
| 14 | Wrote a `complete-milestone` gate that could never pass (it required its own closing step to be done), and planned no step to record plan decisions 1–4 in `DECISIONS.md`. Also left the banned-clock lists inconsistent, "manager" where the role is `CompanyAdmin`, and stale lines in `PROJECT.md`, `CLAUDE.md` and this plan | Caught by the `code-review` agent's first run (5a), not by Claude while writing. The user approved fixing 10 findings in milestone 0, deferring 5 (see "Deferred to later milestones"), and the repo rename (the 16th) |
| 15 | Declared milestone 0 "ready to merge" by filling in the `complete-milestone` table from memory of its own fixes, without running the checklist or a new `code-review` | The user asked how Claude decided the milestone was complete, and had the skill run again. The second run found two recording gaps (check 6 failed) |
| 16 | Introduced "MVP N" for project stages (commit `5b5ecde`, "Add MVP 0 plan") and spread it to `CLAUDE.md`, the skills and the branch name, although `PROJECT.md` already called them milestones. "MVP 1" ended up meaning both the product and milestone 1 | The user said they kept getting confused. Everything was renamed to "milestone N" (D-028), and the third `code-review` run pointed out this was also a Claude correction |
| 17 | The D-028 rename replaced every `complete-MVP` with `complete-mvp`, including two lines that describe the old wrong spelling, which made verification 7's recorded result false | Caught by the third `code-review` run. The two lines now say "the old spelling `complete-MVP`" |
| 18 | Moved the full-format rewrites out of milestone 8 (commit `4bce5d8`) but updated only the deferred table, decision 8 and the done criterion. Four other plan lines still said milestone 8, so the plan contradicted itself | Caught by the fourth `code-review` run. All four lines fixed |
