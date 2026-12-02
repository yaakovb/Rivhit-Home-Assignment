# Plan MVP 00: Setup

- **Milestone:** MVP 0, "Setup" (milestone 0 in `documentation/PROJECT.md`: repo, docs, `CLAUDE.md`, AI development guide)
- **Branch:** `mvp-0`
- **Status:** in progress. Steps 1–4 done
- **Date:** 2026-12-02

## Goal

Finish the project setup, so that every later milestone can follow the standard workflow. What's left of the setup is the Claude Code tooling described in `documentation/AI_DEVELOPMENT_GUIDE.md`: `CLAUDE.md`, the scoped rules, the skills and the agents. Once they exist, we use them on the decisions made so far.

### Exception to the standard workflow

The workflow is plan → identify decisions → devil's advocate → record → build. MVP 0 can't follow that order, for two reasons:

- **Part of the setup was done before this plan.** The repo, `ASSIGNMENT.md`, the `documentation/` folder (project, architecture, data, AI development guide) and `DECISIONS.md` (D-001 to D-018) were created during planning, before any plan existed. This plan doesn't redo them. It covers what's left of the setup and brings that earlier work under the workflow (steps 6–7).
- **The workflow depends on tools this milestone builds.** `devil-advocate`, `decision-document` and `complete-milestone` don't exist yet.

So MVP 0 runs in this order:

1. **Finish the repo setup and build the AI tools first** (steps 1–5).
2. **Then go back** and run the workflow on the decisions already made: devil's advocate on D-001 to D-018, then rewrite them in the full format (steps 6–7).
3. **Then continue as normal:** settle the open enforcement question and close the milestone (steps 8–9).

## Scope

**In scope**
- `CLAUDE.md` at the repo root.
- A hardened `.gitignore`, so the git standard's "never commit secrets" is backed by the repo itself, not just by the rule.
- `.claude/rules/`: the backend and security standards, each scoped to file paths.
- `.claude/skills/`: devil-advocate, decision-document, test, complete-milestone, complete-MVP.
- `.claude/agents/`: code-review and grade-me.
- Devil's advocate review of D-001 to D-018, then a full-format rewrite.
- A decision on the open question: how much of the workflow to enforce with tools.

**Out of scope**
- Any application code, solution structure or CI. CI belongs to MVP 1 ("Skeleton") if the enforcement decision keeps it.
- `.claude/settings.json` (permissions). It was suggested but not decided. It can be added later without affecting anything here.
- The threshold for flagging a forgotten clock-out. That belongs to the plan for the clock-in/out milestone.

## Decisions

These are made in this milestone. Each goes through `devil-advocate`, then `decision-document`, once those skills exist (steps 6–7).

1. **File naming (agreed).** No `-skill`, `-agent` or `-rule` suffix in file or folder names, because the folder already says what each file is (`.claude/skills/`, `.claude/agents/`, `.claude/rules/`). So we get `/devil-advocate`, `code-review` and `backend-standards.md`. The guide is updated to the same names.
2. **Read-only agents (agreed).** Both agents can only use read-only tools: Read, Grep, Glob, plus Bash for `git log` / `git diff` and running tests. That way "read-only" is enforced, not just stated.
3. **What `CLAUDE.md` contains (proposal).** `CLAUDE.md` usually also lists the project's commands, such as how to build, run and test (`dotnet build`, `dotnet test`), so Claude doesn't have to guess them. There's no code yet, so there are no commands to list. In MVP 0 it holds a short project summary, the hard time rule, the two general rules (plan and git), a 5-line workflow summary and links to the docs. The commands section is added in MVP 1, when the solution exists.
4. **Plan header format (agreed).** Plan files are named `plans/NN-short-name.md` with no milestone prefix, since the number already identifies the milestone. Inside, the title is `Plan MVP NN: <name>`. Added to `plan-standard` in the guide.
5. **Workflow enforcement** (the open item in `DECISIONS.md`). Settled in step 8, after the devil's advocate review.
6. **Test categories stay in the `test` skill (agreed, D-020).** The list of required test categories is development content and probably belongs in `documentation/`, but moving it now adds a document to maintain before any test exists. Kept in the skill to avoid scope creep. Recorded in full format, since `decision-document` now exists.

## Steps

| # | Step | Output |
|---|------|--------|
| 1 | Write `CLAUDE.md` | `CLAUDE.md` |
| 2 | Harden `.gitignore` against secrets | `.gitignore` also covering certificates and keys (`*.pfx`, `*.pem`, `*.key`), `secrets.json`, `CLAUDE.local.md`, local database files (`*.mdf`, `*.ldf`) and publish profiles |
| 3 | Write the scoped rules | `.claude/rules/backend-standards.md`, `.claude/rules/security-standards.md` with `paths:` headers |
| 4 | Write the skills | `.claude/skills/<name>/SKILL.md` for devil-advocate, decision-document, test, complete-milestone and complete-mvp |
| 5 | Write the agents | `.claude/agents/code-review.md`, `.claude/agents/grade-me.md` |
| 6 | Run devil's advocate on D-001 to D-020 (D-019 and D-020 were added during MVP 0) | A verdict per decision. Where the verdict is "change", update the docs and the decision, and iterate |
| 7 | Rewrite D-002 to D-019 in full format | `DECISIONS.md` with every entry in the standard format |
| 8 | Decide workflow enforcement | A new entry in `DECISIONS.md`. Any agreed enforcement work is added to the MVP 1 plan |
| 9 | Close the milestone | `complete-milestone` passes, then merge `mvp-0` into `main` after your approval |

One commit per step at least, following the git standard. Steps 1–5 are committed per file group, so the history shows each tool being added.

## Verification

Performance tests are out of scope (D-001). Unit and integration tests don't apply, because there's no application code.

| # | What is checked | How | Why this method |
|---|-----------------|-----|-----------------|
| 1 | `CLAUDE.md` is loaded and says what we intend | **Manual test:** start a new Claude Code session in the repo and ask it about a rule that only `CLAUDE.md` contains. It must answer correctly without calling any tool. Then confirm from that session's transcript that `CLAUDE.md` was added at startup. **Manual review:** you read the file. **Result (2026-12-02): passed.** Session `07d0d12a` listed all 7 git-standard rules with no tool calls, and both new sessions' transcripts show `CLAUDE.md` loaded before the first reply | Loading can only be checked in a real session. The content is a judgment call. `/memory` in the VS Code panel didn't list `CLAUDE.md`, so it isn't used as the check |
| 2 | Secret files are ignored, and nothing secret is already tracked | **Manual test:** `git check-ignore -v` on a sample path of each kind (`.env`, `x.pfx`, `secrets.json`, `CLAUDE.local.md`, `appsettings.Production.local.json`) must name the matching rule. `git ls-files` must list no such file. Files we want committed (`.env.example`, `CLAUDE.md`, `.claude/settings.json`, `.claude/rules/*`, `appsettings.json`, `appsettings.Development.json`) must **not** be ignored. **Result (2026-12-02): passed.** All 14 secret sample paths are matched by a rule, none of the 7 wanted files is ignored, and no tracked file matches a secret pattern | Proves the patterns actually match, and aren't so broad that they hide files we need |
| 3 | Each rule loads only for matching files | **Manual test:** create throwaway `RuleCheck.cs` and `appsettings.json` files, ask a new session to read them, then check its transcript: no rule at startup, and both rules loaded after the reads. **Manual review:** you read both rules. **Result (2026-12-02): passed.** Session `f55c6126` started with `CLAUDE.md` only, and both rules were added only after the files were read. **Deferred to MVP 1:** the session read both files together, so `appsettings*.json` triggering the security rule *on its own* isn't isolated. It will be checked the first time a real `appsettings.json` is opened alone | Planned as fully deferred, because no matching files existed. Throwaway files made a real test possible now. Only the isolated `appsettings` case is left |
| 4a | `devil-advocate` works | **Manual test:** run it on D-017 (UTC only). Expect a verdict, the alternatives, the failure modes and likely interview questions. **Manual review:** you read the skill. **Result (2026-12-03): passed.** Verdict "keep with notes", with every section of the template. It found real risks: the repeated hour when clocks fall back, EF Core returning `Kind=Unspecified`, and changes to the company's zone | A real decision with a known answer shows whether the output is useful |
| 4b | `decision-document` works | **Manual test:** use it to record a decision, and check the entry matches the standard format. **Manual review:** you read the skill. **Result (2026-12-03): passed (partial).** Reviewed and approved. D-020 was written in the skill's format and accepted. That tested the format, but it was written in this session rather than by calling `/decision-document`, so the full skill run happens at step 7 | This is the format the rest of `DECISIONS.md` will copy |
| 4c | `test` works with nothing to test | **Manual test:** run it now. Expect "no test projects found" plus a list of all five required test categories as missing. **Manual review:** you read the skill. **Result (2026-12-03): passed.** Reviewed and approved. The run reported "No test projects found" and listed all 5 categories as missing. Its verdict is "not ready", because the skill has no "not applicable" option. **Exception for MVP 0:** MVP 0 has no code, so the "not ready" verdict doesn't block its commits. The skill is left unchanged | Its job includes reporting missing categories, so an empty repo is a valid test |
| 4d | `complete-milestone` works | **Manual test:** step 9 runs it on MVP 0 itself. **Manual review:** you read the skill. **Result (2026-12-03): reviewed and approved. Run at step 9** | Real use is the best check |
| 4e | `complete-mvp` works | **Manual test:** a dry run now. Expect most checks to fail with clear reasons (no code, no README). **Manual review:** you read the skill. **Result (2026-12-03): passed.** Reviewed and approved. The dry run failed 9 of 10 checks, each with a clear reason (no code, README, tests, production chapter or agents). Check 4 passed only because there's no code yet, and the evidence said so | Shows it reports failures clearly, not that it passes |
| 5a | `code-review` agent works | **Manual test:** run it on the `mvp-0` branch. Docs-only changes are still a real test of the documentation-alignment check | Its doc-alignment check is exactly what MVP 0 needs |
| 5b | `grade-me` agent works | **Manual test:** run it now to get a baseline grade. Expect a low score and a list of likely interview questions | A baseline is useful later, to show progress |
| 5c | Agents are really read-only | **Manual review:** each agent file's `tools:` list contains no Edit or Write tools | The tool list is what enforces read-only |
| 6–7 | Decisions hold up, and entries follow the format | **Agent review:** devil-advocate output per decision. **Manual review:** you approve each verdict that changes something | Changes to decisions are yours to accept |
| 9 | The milestone is complete | `complete-milestone` checklist, including a `code-review` agent run on the whole branch | This is the standard gate for every milestone |

## Risks

- **Time.** The deadline is Sunday 6 Dec at 10:00, and building the tools takes time away from the product. *Mitigation:* keep each skill and agent short (one screen). MVP 0 should take hours, not a day.
- **Claude reviewing its own tools.** The agents and skills are written by Claude and tested by Claude. *Mitigation:* your manual review of every file (steps 1–5) is the real check. The agent runs only show that the tools work.
- **Devil's advocate reopens settled decisions.** *Mitigation:* a "change" verdict needs your approval. A "keep with notes" verdict changes nothing; its note goes in the one-line memo in the decision's "Challenged" field.
- **Skills don't trigger, or trigger at the wrong time.** *Mitigation:* we invoke skills explicitly with `/name` in this project, so we don't depend on Claude matching them automatically.
- **Path-scoped rules can't be verified yet.** *Mitigation:* recorded as a deferred check in MVP 1 (see Verification, step 3).

## Done criteria

- [ ] `CLAUDE.md`, the hardened `.gitignore`, 2 rules, 5 skills and 2 agents exist, each reviewed by you.
- [ ] Each verification in the table above has passed, or is recorded as deferred with a reason.
- [ ] D-001 to D-020 have been through devil's advocate, and every entry in `DECISIONS.md` is in the full format.
- [ ] The workflow-enforcement decision is recorded.
- [ ] `AI_DEVELOPMENT_GUIDE.md` matches what was built, including the final names.
- [ ] `complete-milestone` passes, and `mvp-0` is merged into `main` after your approval.

## Claude corrections

This is where corrections are stored. Every plan has its own "Claude corrections" section (`plan-standard`), and the final write-up collects them from all the plans. Corrections from the setup phase, before this plan, are recorded here so they aren't lost. Each one also led to a decision in `DECISIONS.md`.

| # | What Claude got wrong | How it was caught and fixed |
|---|----------------------|-----------------------------|
| 1 | Said rules in `.claude/rules/` are "imported from `CLAUDE.md`" | The user asked whether rules are documented. Checking the official docs showed they load automatically and can be scoped to paths. Guide fixed (D-003) |
| 2 | Put roles (Employee/Manager/Admin) in the security standard, which also contradicted `ARCHITECTURE.md` (`CompanyAdmin`/`Employee`) | The user flagged that roles are product design, not a security standard. Moved out (D-009) |
| 3 | Named the time interface `IZurichClock` and hard-coded the zone | The user asked "what happens when the customer is in London?" Zone moved to the company, interface renamed `ITimeSource` (D-011) |
| 4 | Designed storage with a time offset per record, then with `datetimeoffset` plus a UTC column | The user pointed out the offset adds nothing when the company zone is known. Switched to UTC only (D-017) |
| 5 | Designed `complete-mvp` as the per-milestone gate, and had sharing the repo happen before the grade-me loop | The user split it into `complete-milestone` (per milestone) and `complete-mvp` (final), with the repo shared only after grade-me (D-005, D-010) |

**During MVP 0**

| # | What Claude got wrong | How it was caught and fixed |
|---|----------------------|-----------------------------|
| 6 | The first draft of this plan scoped MVP 0 as "AI tooling" only, which didn't match milestone 0 in `PROJECT.md` (repo, docs, `CLAUDE.md`, guide). It also named the file `00-mvp-0-ai-tooling.md`, repeating the milestone number | Caught in the user's plan review. The plan is now titled "Setup", says the repo and docs were done before the plan, and is named `00-setup.md` |
| 7 | The plan had no step to back the git standard's "never commit secrets" with a hardened `.gitignore`. Claude wrote the rule but didn't plan the change that enforces it | Caught by the user during step 1. Added as step 2, with `git check-ignore` as its verification |
| 8 | Defined "decision vs. correction" purely by where the change lands (docs or plan = decision, code = correction), turning the user's rule of thumb into a hard rule | The user clarified it's an indicator, not a rule. Adding the `.gitignore` step edits the plan but is a correction. The definition was reworded in `CLAUDE.md`, the guide and `DECISIONS.md` |
| 9 | Specified `/memory` as the check that `CLAUDE.md` is loaded, without knowing how `/memory` behaves in the VS Code panel. It didn't list the file even though the file was loaded | The user ran the check and reported it failing. The session transcripts showed the file was loaded. The check was replaced with a behavioral test plus a transcript check |
| 10 | When writing the guide, put "clock events are append-only, never an update" in the security standard. That contradicted `DATA.md`, where clock-out updates the shift row (`rowversion`, `ShiftAuditEntry`). Then, in step 3, reworded it in the rule file without asking first | Claude found the contradiction while writing the rule. The user asked for a full explanation of the unexplained change, then chose to keep the current model (D-019) and the new wording: no hard deletes, and every change writes an audit entry |
