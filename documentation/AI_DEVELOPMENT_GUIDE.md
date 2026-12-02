# AI Development Guide

How we use Claude Code on this project: the **rules** it always follows, the **skills** we invoke for repeated workflows, and the **agents** we use for independent review.

Status: **planned**. None of these files exist yet.

| Type | Lives in | Loaded |
|------|----------|--------|
| General rules | `CLAUDE.md` (repo root) | Always, in every session. Holds the rules that apply to all work: `plan-standard-rule` and `git-standard-rule` |
| Scoped rules | `.claude/rules/*.md` | Loaded by Claude Code automatically. A `paths:` header limits each one to matching files, so it loads only when Claude reads or edits those files: `backend-standards-rule`, `security-standards-rule` |
| Skills | `.claude/skills/<name>/SKILL.md` | When invoked (`/<name>`) or when the task matches |
| Agents | `.claude/agents/<name>.md` | When delegated to. Each runs in its own context, so it reviews without the bias of the session that wrote the code |

---

## Workflow

How the rules, skills and agents fit together. **Rules** apply at every step. **Skills** and **agents** are used at specific points.

```
 Each milestone
   1. Plan                    plan-standard-rule
        │
   2. Identify decisions      listed in the plan's Decisions section
        │
   3. Challenge               devil-advocate-skill ──► a decision changes? ──► back to 1
        │ decisions hold
   4. Record                  decision-document-skill
        │
   5. Build → Test → Commit   test-skill, git-standard-rule      (repeat for each step)
        │
   6. Close                   complete-milestone-skill (includes code-review-agent)

 Before submission
   7. MVP gate                complete-MVP-skill
        │
   8. Outside view            grade-me-agent ──► red flags? ──► fix, then back to 7 or to a milestone
        │ no red flags left
   9. Share                   give the reviewer access to the repo and submit
```

### Each milestone
1. **Plan:** Write `plans/NN-short-name.md` following `plan-standard-rule`. No code until it exists.
2. **Identify decisions:** List the decisions this milestone makes in the plan's **Decisions** section.
3. **Challenge:** Run `devil-advocate-skill` on each decision. If one changes, update the plan and challenge it again. Iterate until the decisions hold.
4. **Record:** Run `decision-document-skill` for each decision, so `DECISIONS.md` grows as we go.
5. **Build → Test → Commit:** For each step, write the code following the scoped rules, run its verification (`test-skill` and anything else the plan lists), and commit following `git-standard-rule`. Repeat until every step is done.
6. **Close:** Run `complete-milestone-skill`. The milestone closes and merges only when its checklist passes.

### Before submission
7. **MVP gate:** Run `complete-MVP-skill`. Every check passes or is recorded as a known limitation.
8. **Outside view:** Run `grade-me-agent`. Fix its red flags, then run the gate again, or go back to a milestone if one needs more work. Repeat until no red flags are left.
9. **Share:** Only now give the reviewer access to the repo and submit.

`grade-me-agent` can also run mid-project, for a quick check on how the work looks from the outside.

---

## Rules

### `backend-standards-rule`
*Location: `.claude/rules/`, scoped to `**/*.cs`. Final globs are set once the folder layout exists.*

Conventions for all ASP.NET Core and SQL Server code.

- **Time:** Clock records get their time only from the external time provider (`ITimeSource`), never from `DateTime.Now`, `DateTime.UtcNow` or the browser. Store and send every instant in UTC. Convert to the company's time zone (`Company.TimeZone`) only when presenting. Never hard-code a zone. Compute durations from instants, never from local wall-clock times.
- **Structure:** Thin controllers or endpoints, logic in services, data access through EF Core. Don't add a layer the code doesn't need.
- **Async:** Async all the way down, and pass a `CancellationToken` through every call.
- **Errors:** Return `ProblemDetails` with correct status codes. Never return a 200 with an error inside it.
- **Data:** Every schema change goes through a migration. Constraints such as one open shift per employee are enforced in the database, not just in code.
- **Logging:** Structured logs that include the tenant id and a correlation id.

### `security-standards-rule`
*Location: `.claude/rules/`, scoped to `**/*.cs` and `**/appsettings*.json`.*

Rules for every change to backend code and configuration.

- **Tenant isolation:** Take the tenant from the authenticated identity, never from the request body or query string. Every tenant-owned entity has a global query filter, and a test proves company A can't read or write company B's data.
- **Authorization:** Check authorization on the server for every endpoint, following the role model in `ARCHITECTURE.md`. A user can only act within their own role and their own company.
- **Integrity:** Clock events are append-only. A correction is a new event with an audit trail, never an update or a delete.
- **Secrets:** Keep secrets in user-secrets or environment variables. Nothing secret in `appsettings.json` or the repo.
- **Input:** Validate every request DTO. Use EF and parameterized queries only.
- **Surface:** Rate-limit the clock endpoints, use a strict CORS allow-list, enforce HTTPS, and keep PII and tokens out of logs.

### `plan-standard-rule`
*Location: `CLAUDE.md`. Applies to all work.*

No milestone starts without a written plan. Plans are a required deliverable.

- Each plan goes in `plans/NN-short-name.md`, where `NN` is the milestone number, with no milestone prefix in the name. Its title is `Plan MVP NN: <name>`, and it has these sections: **Goal**, **Scope / out of scope**, **Decisions**, **Steps**, **Verification**, **Risks**, **Done criteria**, **Claude corrections**.
- **Decisions:** List the decisions this milestone makes. Each one goes through `devil-advocate-skill`, then `decision-document-skill`.
- **Verification:** For every step, state *what* is checked and *how*, and why that method fits. Choose from:
  - **Unit tests:** logic in isolation, such as shift duration across a DST change.
  - **Integration tests:** API plus a real database, such as tenant isolation or the constraint that allows only one open shift.
  - **Agent review:** `code-review-agent`, or `devil-advocate-skill` for design steps.
  - **Manual review:** you read the diff, the design or the doc.
  - **Manual (human) test:** clicking through the UI, or calling the API by hand.

  Performance tests are out of scope (see `DECISIONS.md`). A step isn't done until its verification has passed. Record the result in the plan.
- Fill in "Claude corrections" during the work, logging where Claude was wrong and how it was fixed. The brief asks for this explicitly.
- If the plan changes during the work, update it. Don't let it drift from what was actually built.

### `git-standard-rule`
*Location: `CLAUDE.md`. Applies to all work.*

The commit history is a graded deliverable, so it has to read as a clear record of the work.

- **One logical change per commit.** Every commit builds and passes tests.
- **Commit as you go.** Never save work up for one big commit at the end.
- **Message format:** a short imperative summary line (72 characters at most). If the reason isn't obvious, add a body explaining why.
- **Docs travel with code.** When a change affects the README, `DECISIONS.md`, `ARCHITECTURE.md` or `DATA.md`, update them in the same commit.
- **AI attribution:** Commits written with Claude carry a `Co-Authored-By: Claude` trailer, so the history shows where the AI was used.
- **Branches:** One branch per milestone, merged into `main` once `complete-milestone-skill` passes.
- **Never commit** secrets, `.env` files, build output or local settings files.

---

## Skills

### `devil-advocate-skill`
Challenges a proposed decision before we commit to it.

- **Input:** a decision from the plan's Decisions section, or any design (text or a file path).
- **Does:** argues against it, lists the strongest alternatives, failure modes and edge cases (DST, time API outage, concurrency, tenant leaks), and the questions an interviewer would push on.
- **Output:** a short verdict (keep, change or drop) with reasons. If the verdict is change or drop, we go back to the plan. If it's keep, the decision goes to `decision-document-skill`.

### `decision-document-skill`
Adds an entry to `DECISIONS.md` in a fixed format, during the work rather than from memory at the end.

- **What counts as a decision:** any new entry in, or change to, the core documentation (`PROJECT.md`, `ARCHITECTURE.md`, `DATA.md`, this guide) or a plan. A change made only in code is a **correction**, not a decision. It goes in the plan's "Claude corrections" section, not in `DECISIONS.md`.
- **Entry format:** Context, Options considered, Decision, Why, Consequences, Edge cases, Not doing / limitations.
- Checks the entry doesn't contradict the core documentation, and updates those files if it does.

### `test-skill`
Runs the backend and frontend test suites and summarizes failures with their likely cause.

- These categories must exist: tenant isolation, time API failure or timeout, a shift that crosses a DST change, double clock-in or clock-out, and concurrent clock events.
- Reports any required category that is missing.

### `complete-milestone-skill`
The checklist we pass before closing a milestone and merging its branch. Each check must pass or be recorded as a known limitation.

1. Every step in the plan is done, and each step's verification passed and is recorded in the plan.
2. The build is clean and `test-skill` passes.
3. `code-review-agent` has reviewed the milestone's changes, and each finding is fixed or recorded as a known limitation.
4. Every decision in the plan has an entry in `DECISIONS.md`.
5. The core docs (README, `ARCHITECTURE.md`, `DATA.md`) match what was built.
6. The plan is up to date: done criteria ticked, "Claude corrections" filled in, and any drift from the original plan noted.
7. Commits follow `git-standard-rule`, and the branch is pushed and merged into `main`.

### `complete-MVP-skill`
The gate we pass before calling the MVP done. It runs after the last milestone closes. Each check must pass or be recorded as a known limitation.

1. Every milestone was closed with `complete-milestone-skill`.
2. The build is clean and `test-skill` passes.
3. A fresh clone plus the README steps, including database setup, runs end to end.
4. A search for `DateTime.Now` / `UtcNow` finds no use in any clock-record path.
5. A tenant isolation test exists and passes.
6. `DECISIONS.md` is complete: decisions, alternatives, edge cases, what we chose not to do, known limitations.
7. The production chapter is written: what's missing for paying customers, and what already exists in the code.
8. Claude artifacts are present: `CLAUDE.md`, `.claude/`, and every plan in `plans/`.
9. `code-review-agent` has reviewed the whole repo, and no important findings are open.
10. The git history is many meaningful commits, and everything is pushed.

`grade-me-agent` runs after this gate, and the repo is shared only once that loop is done (see Workflow).

---

## Agents

### `code-review-agent`
A read-only reviewer for a diff, a branch or the whole repo.

- **Correctness:** bugs, race conditions, broken edge cases.
- **Security:** checks against `security-standards-rule`, with tenant isolation first.
- **Standards:** checks against `backend-standards-rule`, especially the external-time rule.
- **Documentation alignment:** README, `DECISIONS.md`, `ARCHITECTURE.md`, `DATA.md` and the plans match what the code actually does.
- **Anything else:** dead code, missing tests, unclear naming, things that would be hard to explain or change live.
- **Output:** findings ranked by severity, each with its file and line and a concrete failure scenario. It doesn't fix anything.

### `grade-me-agent`
Reviews the repo the way the interviewer will see it.

- **Reads:** `ASSIGNMENT.md`, the code, the git log, the docs and the `.claude/` folder.
- **Scores:** each deliverable in the brief (code, commit history, README, `DECISIONS.md`, production chapter, Claude artifacts) and the senior-level signals (production thinking, multi-tenancy, handling of the time constraint).
- **Output:** a grade per area, the top strengths, the red flags, the questions likely to come up in the Teams meeting, and how ready the code is for live changes.
- Read-only and blunt. It's useful at any stage, not just at the end.
