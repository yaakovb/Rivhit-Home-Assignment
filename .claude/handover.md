# Handover: write the plan for milestone 1 (Skeleton)

Written 2026-12-03 at the close of milestone 0, for a Claude Code agent starting cold (for example in a cloud session). Read this file first, then `CLAUDE.md`.

## Your task

Write `plans/01-skeleton.md`: the plan for milestone 1, following the plan standard in `CLAUDE.md`. **Plan only.** Don't write application code, don't merge anything, and don't change other files except where the plan itself needs a small, explained doc fix.

1. Start from branch `milestone-0-review-fixes` (it holds the latest workflow fixes on top of `main`). Create branch `milestone-1` from it.
2. Read, in this order: `CLAUDE.md`, `ASSIGNMENT.md`, `documentation/PROJECT.md`, `documentation/ARCHITECTURE.md`, `documentation/DATA.md`, `DECISIONS.md`, and `plans/00-setup.md` (the model for a plan, and its "Deferred to later milestones" table).
3. Write the plan. Commit it with a message that follows the git standard in `CLAUDE.md` (including the `Co-Authored-By: Claude` trailer). Push `milestone-1`.
4. Stop. The user reviews the plan before anything is built.

## Who you work for, and how

- **The user decides.** You can't ask questions mid-task in a cloud session, so wherever a choice is needed, write it in the plan's **Decisions** section as a proposal with options and a recommendation, marked **(proposal)**. Don't treat any proposal as agreed.
- **Explain every change.** Never change a file silently. If you edit anything besides the plan, say what and why in the commit body and in your final message.
- **Do exactly what's asked.** Respect the constraints stated here. If an extra change seems useful, propose it in the plan instead of making it.
- **Terms:** a *milestone* is a project stage (milestone 0, Setup, to milestone 8, Docs & submission). *The MVP* is the product delivered at the end. Never call a milestone an "MVP" (D-028). Branches are `milestone-N`, plans are titled `Plan Milestone NN: <name>`.
- **Agents:** the `code-review` and `grade-me` agents run only after the user picks the model (Fable or Opus, `CLAUDE.md` "Agent model"). Don't run them in this task.
- **Privacy:** the repo is private. Don't send its content or the user's details to outside services.

## Where things stand

- **Deadline:** Sunday 2026-12-06 10:00. The `grade-me` baseline scored 2 of 5: strong process, no code yet. **Getting to working code is now the priority**, so keep the plan lean.
- **Milestone 0 (Setup)** is done and merged into `main`: `CLAUDE.md`, `.gitignore`, the scoped rules, 5 skills, 2 agents, `DECISIONS.md` (D-001 to D-029).
- **Milestone 1 (Skeleton)**, per `PROJECT.md`: solution structure, Docker SQL Server, EF Core, health check, CI build. The layout is in `ARCHITECTURE.md` (`TimeClock.Api`, `.Application`, `.Domain`, `.Infrastructure`, `web/`, `tests/TimeClock.UnitTests`, `tests/TimeClock.IntegrationTests` with Testcontainers).
- **Decisions:** new decisions are written in the full format (`/decision-document`) from milestone 1 on (D-026). The first real run of that skill is verification 4b, deferred to milestone 1 or 2.

## Items deferred to milestone 1

Each must be in the plan's scope or re-deferred with a reason (plan standard in `CLAUDE.md`). Source: the "Deferred to later milestones" table in `plans/00-setup.md`.

| Item | What to do |
|------|------------|
| CI build and test (D-027) | A GitHub Actions workflow that builds the solution and runs the tests on every push |
| Banned-clock list and build-time enforcement | Add `DateTime.Today`, `TimeProvider.System` and SQL clock defaults (`SYSUTCDATETIME()`, `GETUTCDATE()`) to the rule, `CLAUDE.md`, `code-review` and `complete-mvp`. Decide on `Microsoft.CodeAnalysis.BannedApiAnalyzers` with warnings as errors in CI (recommended) |
| Rule paths | Extend the rules' `paths:` to cover `web/**`, `docker-compose*.yml` and `launchSettings.json` (browser-clock ban, CORS, token storage, the SQL Server SA password) |
| `/test` skill | Check that Docker is running (Testcontainers), not "SQL Server running" |
| Missing test categories | The 5 required categories arrive in milestones 2–4. The plan states which are expected to be missing, as an exception |
| Test categories location (D-020) | Move the list from the `test` skill to `documentation/` |
| Agents and test output | Reword both agents: build output and test artefacts are allowed |
| Isolated `appsettings*.json` rule-loading check | See verification 3 in `plans/00-setup.md` |
| `CLAUDE.md` commands | Add build, run and test commands once the solution exists (D-023) |
| Verification 4b | A real `/decision-document` run, if milestone 1 makes a decision |

## What a good plan looks like here

- Every section from the plan standard, including **Verification** (what is checked, how, why that method, for every step) and **Deferred to later milestones**.
- Small steps, one commit each.
- Verification uses a real SQL Server for integration tests. Performance tests are out of scope (D-001).
- A **Claude corrections** section, empty for now.
- Open choices (for example the .NET version, the time-provider candidates if you mention them, the analyzer) as proposals with a recommendation.

## When you finish

Reply with: the branch name, the commit hash, a short summary of the plan, and the list of proposals the user must decide.
