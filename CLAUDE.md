# CLAUDE.md

## Project

A multi-tenant time-clock SaaS where employees clock in and out of shifts. Each company manages its own employees, and payroll is calculated from the data we store, so it must be accurate and traceable. The stack is mandatory: **ASP.NET Core, SQL Server and React** (a simple UI; the focus is the backend).

- Brief: [ASSIGNMENT.md](ASSIGNMENT.md). Deadline: **Sunday 2026-12-06 10:00**.
- Status: milestone 8 (Docs & submission) in progress ([plan](plans/08-docs-submission.md)): the process decisions rewritten in full, the production chapter (`documentation/PRODUCTION.md`), the notes on Claude Code (`documentation/CLAUDE_CODE_NOTES.md`) and the README's correction example are done; the close, then the final gates (`/complete-mvp`, `grade-me` until no red flag, D-080), remain. Milestones 0–7 are closed and merged: hardening (a `500` `ProblemDetails`, Serilog, rate limits, HTTPS and CORS), the React UI in `web/`, and before them the solution, local SQL Server, `/health`, the test harness, CI, `ITimeSource` over time.now, the data model, the clock API, login with JWT, the admin endpoints, the forgotten clock-out correction (D-065) and the Development seed.

## Commands

Run from the repo root. Needs the .NET 10 SDK (`global.json`), Docker running, and Node.js 24 for `web/`. Full setup: [README.md](README.md).

| What | Command |
|------|---------|
| Build | `dotnet build TimeClock.slnx` (warnings are errors) |
| Test, all | `dotnet test` (integration tests start their own SQL Server with Testcontainers) |
| Test, one category | `dotnet test --filter-trait "Category=Dst"` (the Microsoft.Testing.Platform runner, not VSTest's `--filter`). Categories, and the five required ones: [documentation/TESTING.md](documentation/TESTING.md) |
| Test, one project | `dotnet test --project tests/TimeClock.UnitTests` |
| Start the local database | `docker compose up -d` (needs `.env`, copied from `.env.example`) |
| Stop the local database | `docker compose down` |
| Run the API | `dotnet run --project src/TimeClock.Api --launch-profile http`, then `http://localhost:5168/health`. It migrates the database at startup (D-044) and stops if it can't reach it |
| Run the UI | `cd web && npm ci && npm run dev`, then `http://localhost:5173` (proxies `/api` to the API, D-067) |
| Test the UI | `cd web && npm test` (also `npm run typecheck`, `npm run lint`) |
| Set the connection string | `dotnet user-secrets set "ConnectionStrings:TimeClock" "<connection string>" --project src/TimeClock.Api` (use `Server=127.0.0.1,1433`, not `localhost`) |
| Set the token signing key | `dotnet user-secrets set "Jwt:SigningKey" "$(openssl rand -base64 48)" --project src/TimeClock.Api` (at least 32 bytes; the API won't start without it, D-059) |
| Set the demo password | `dotnet user-secrets set "DevSeed:Password" "<at least 10 characters>" --project src/TimeClock.Api`: in Development the API then seeds `admin@demo.example` and `employee@demo.example` (D-061) |
| Add a migration | `dotnet tool restore`, then `dotnet ef migrations add <Name> --project src/TimeClock.Infrastructure --output-dir Persistence/Migrations` |

## The time rule (the brief's hard constraint)

- Every clock-in and clock-out time comes **only** from the external time API, through `ITimeSource`, for the company's time zone (`Company.TimeZone`; the first customer uses `Europe/Zurich`).
- **Never** use the server clock (`DateTime.UtcNow`, `TimeProvider`, a SQL clock function such as `SYSUTCDATETIME()`), a SQL default, a client-sent time or the browser's clock for a clock-in or clock-out time. There is no fallback to the server clock. If the time provider fails (every configured provider, D-012), the action is rejected.
- **The one exception (D-065):** a company admin's correction of a forgotten clock-out (`POST /api/admin/shifts/{id}/close`) records the `clockOutUtc` the admin states, with a required reason. Only an open shift, only after its clock-in and at least a minute before now (server clock); the source is `correction`, and a `Corrected` audit entry keeps the admin, the reason, and the before and after values. Nothing else may take a record time from a person.
- **Everything else may and should use the server clock:** logs, health, token expiry, rate limiting, `Company.CreatedAtUtc`, `ShiftAuditEntry.AtUtc` (D-045). Inject `TimeProvider` so tests can fake it.
- Enforced by code review only (D-031): `code-review` at every milestone close and `complete-mvp` before submission check that record times come only from `ITimeSource`. No analyzer or other tooling.
- Store and send every instant in **UTC**. Convert to the company's time zone only when presenting.

## Workflow

Full version: [documentation/AI_DEVELOPMENT_GUIDE.md](documentation/AI_DEVELOPMENT_GUIDE.md).

1. **Each milestone:** plan → identify decisions → `/decision-document` → build, test, commit, repeated for each step → close with `/complete-milestone`, which includes the `code-review` agent. The user critiques each decision when approving it, and `code-review` checks the milestone's decisions again at the close. `/devil-advocate` is optional, for a deep challenge of one decision when the user asks.
2. **Before submission:** `/complete-mvp` → `grade-me` agent, repeated until no red flags are left → only then share the repo.
3. **The user decides.** Propose options with a recommendation. Don't make decisions on your own, and don't move on to the next step or phase until the user approves.
4. **Agent model:** Before running any agent (`code-review`, `grade-me`), ask the user whether to run it on Fable or Opus. Fable costs extra, and the user decides whether to pay for it. For `code-review`, recommend one based on the milestone and its scope, but never choose yourself. Pass the choice as the agent's model. The agent files default to Opus.
5. **Decision vs. correction:** A decision is a real choice between alternatives that shapes the product or how we work. It's recorded in `DECISIONS.md`. A correction fixes something Claude got wrong or missed, and it's logged in the plan's "Claude corrections" section. **Where the change lands is a hint, not a rule.** A change to the core docs or a plan *usually* means a decision, and a change only in code *usually* means a correction. Judge by substance: adding a missing `.gitignore` step to a plan is a correction, even though it edits a plan.

## Plan standard

No milestone starts without a written plan. Plans are a graded deliverable.

- File: `plans/NN-short-name.md`, where `NN` is the milestone number. Title: `Plan Milestone NN: <name>`.
- Sections: **Goal**, **Scope / out of scope**, **Decisions**, **Steps**, **Verification**, **Risks**, **Done criteria**, **Deferred to later milestones**, **Claude corrections**.
- **Verification:** For every step, state what is checked, how, and why that method fits: unit tests, integration tests (against a real SQL Server), agent review, manual review, or a manual test. Performance tests are out of scope (D-001). A step isn't done until its verification has passed, and the result is recorded in the plan.
- **Claude corrections:** Log, as it happens, every time Claude got something wrong and how it was fixed. The brief asks for this explicitly.
- **Deferred items:** a new plan takes into its scope every item that earlier plans deferred to its milestone, or re-defers it with a reason. Items this milestone defers go in its own "Deferred to later milestones" table, with the milestone each moves to.
- Keep the plan up to date. If the work changes, the plan changes with it.

## Git standard

The commit history is a graded deliverable, so it must read as a clear record of the work.

- One logical change per commit. Every commit builds and passes tests.
- Commit as you go. Never save work up for one big commit.
- Message: a short imperative summary line (72 characters at most), plus a body explaining *why* when that isn't obvious.
- Docs travel with code: when a change affects the README, `DECISIONS.md` or `documentation/`, update them in the same commit.
- AI-assisted commits end with a `Co-Authored-By: Claude` trailer.
- One branch per milestone (`milestone-N`), merged into `main` only after `/complete-milestone` passes **and the user approves**.
- Never commit secrets, `.env` files, build output or local settings files.

## Where things are

| Path | What |
|------|------|
| `ASSIGNMENT.md` | The brief, in English |
| `documentation/PROJECT.md` | Deliverables, milestones, open questions |
| `documentation/ARCHITECTURE.md` | Components, the clock flow, the time-handling rules, roles |
| `documentation/DATA.md` | Schema, constraints, edge cases |
| `documentation/API.md` | Each endpoint: auth, request, responses, examples |
| `documentation/TESTING.md` | Test strategy and the required test categories (D-020) |
| `documentation/TIME_PROVIDERS.md` | Research on the external time providers (milestone 2, P1) |
| `documentation/PRODUCTION.md` | The production chapter: what's missing for paying customers, and what exists (D-076) |
| `documentation/CLAUDE_CODE_NOTES.md` | Where Claude Code helped and where it was corrected, across every plan (D-078) |
| `documentation/AI_DEVELOPMENT_GUIDE.md` | Rules, skills, agents and the workflow |
| `DECISIONS.md` | Every decision, with alternatives and limitations |
| `plans/` | One plan per milestone |
| `.claude/rules/` | Backend, security and frontend standards, loaded for matching files |
| `.claude/skills/` | devil-advocate, decision-document, test, complete-milestone, complete-mvp |
| `.claude/agents/` | code-review, grade-me |
