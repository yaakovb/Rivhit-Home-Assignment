# AI Development Guide

How we use Claude Code on this project: the **rules** it always follows, the **skills** we invoke for repeated workflows, and the **agents** we use for independent review.

Status: **built** in milestone 0 (`plans/00-setup.md`). Every rule, skill and agent below exists, and each section links to its file.

| Type | Lives in | Loaded |
|------|----------|--------|
| General rules | `CLAUDE.md` (repo root) | Always, in every session. Holds the rules that apply to all work: the time rule, the workflow (including which model an agent runs on), `plan-standard` and `git-standard` |
| Scoped rules | `.claude/rules/*.md` | Loaded by Claude Code automatically. A `paths:` header limits each one to matching files, so it loads only when Claude reads or edits those files: `backend-standards`, `security-standards`, `frontend-standards` |
| Skills | `.claude/skills/<name>/SKILL.md` | When invoked (`/<name>`) or when the task matches |
| Agents | `.claude/agents/<name>.md` | When delegated to. Each runs in its own context, so it reviews without the bias of the session that wrote the code |

---

## Workflow

How the rules, skills and agents fit together. **Rules** apply at every step. **Skills** and **agents** are used at specific points.

```
 Each milestone
   1. Plan                    plan-standard
        │
   2. Identify decisions      listed in the plan's Decisions section
        │
   3. Record                  decision-document
        │
   4. Build → Test → Commit   test, git-standard      (repeat for each step)
        │
   5. Close                   complete-milestone (code-review checks the code and critiques the decisions)

 Before submission
   6. MVP gate                complete-mvp
        │
   7. Outside view            grade-me ──► red flags? ──► fix, then back to 6 or to a milestone
        │ no red flags left
   8. Share                   give the reviewer access to the repo and submit
```

### Each milestone
1. **Plan:** Write `plans/NN-short-name.md` following `plan-standard`. No code until it exists.
2. **Identify decisions:** List the decisions this milestone makes in the plan's **Decisions** section.
3. **Record:** Run `decision-document` for each decision, so `DECISIONS.md` grows as we go.
4. **Build → Test → Commit:** For each step, write the code following the scoped rules, run its verification (`test` and anything else the plan lists), and commit following `git-standard`. Repeat until every step is done.
5. **Close:** Run `complete-milestone`. Its `code-review` run also critiques the milestone's decisions. The milestone closes and merges only when its checklist passes.

`devil-advocate` is no longer a workflow step. Decisions are critiqued manually by the user when they're proposed and approved, and `code-review` checks them again at the close. It was dropped in milestone 0 to save time for the product, and is kept for a deep challenge of a single decision when the user asks for one.

### Before submission
6. **MVP gate:** Run `complete-mvp`. Every check passes or is recorded as a known limitation.
7. **Outside view:** Run `grade-me`. Fix its red flags, then run the gate again, or go back to a milestone if one needs more work. Repeat until no red flags are left: that is the loop's end (D-080). Findings below a red flag go into the production chapter or the known limitations, fixes go on a short `submission` branch merged after the user's approval, and each run's result is recorded in the last milestone's plan.
8. **Share:** Only now give the reviewer access to the repo and submit.

`grade-me` can also run mid-project, for a quick check on how the work looks from the outside.

---

## Rules

### `backend-standards`
Scoped to `**/*.cs`. The external-time rule, UTC everywhere, thin endpoints, async with cancellation, `ProblemDetails` errors, migrations and database-enforced invariants. Full rule: [.claude/rules/backend-standards.md](../.claude/rules/backend-standards.md).

### `security-standards`
Scoped to `**/*.cs`, `**/appsettings*.json`, `**/docker-compose*.y*ml`, `**/launchSettings.json` and `**/.env.example`. Tenant from the token only, server-side authorization, no hard deletes plus an audit trail, no secrets in the repo, validated input and a locked-down attack surface. Full rule: [.claude/rules/security-standards.md](../.claude/rules/security-standards.md).

### `frontend-standards`
Scoped to `web/**` (D-036). No browser clock in any request, times shown in the company's zone, the single clock button's `409` and `503` handling, and the token kept out of browser storage. Full rule: [.claude/rules/frontend-standards.md](../.claude/rules/frontend-standards.md).

### `plan-standard`
No milestone starts without a written plan (`plans/NN-short-name.md`), and every step in it states how it's verified. Full standard: [CLAUDE.md](../CLAUDE.md#plan-standard).

### `git-standard`
One logical change per commit, one branch per milestone, merged only after `complete-milestone` passes and the user approves. Full standard: [CLAUDE.md](../CLAUDE.md#git-standard).

---

## Skills

### `devil-advocate`
Optional, not a workflow step. Argues against one decision in depth, and gives a verdict: keep, keep with notes, change or drop. A change or drop needs the user's approval. Full skill: [.claude/skills/devil-advocate/SKILL.md](../.claude/skills/devil-advocate/SKILL.md).

### `decision-document`
Writes a decision into `DECISIONS.md` in the standard format, including whether it was challenged. It proposes edits to contradicting docs instead of making them silently. Full skill: [.claude/skills/decision-document/SKILL.md](../.claude/skills/decision-document/SKILL.md).

### `test`
Runs the backend and frontend tests, explains failures, and reports any of the 5 required test categories that are missing (tagged with `[Trait("Category", ...)]`; the list is in [TESTING.md](TESTING.md)). Full skill: [.claude/skills/test/SKILL.md](../.claude/skills/test/SKILL.md).

### `complete-milestone`
The 7-item checklist for closing a milestone, including `/test` and a `code-review` run. It only reports. Merging waits for the user's approval. Full skill: [.claude/skills/complete-milestone/SKILL.md](../.claude/skills/complete-milestone/SKILL.md).

### `complete-mvp`
The 10-item final gate after the last milestone, run before `grade-me`: a fresh clone works, there's no server clock in clock records, and every deliverable is present. It only reports. Full skill: [.claude/skills/complete-mvp/SKILL.md](../.claude/skills/complete-mvp/SKILL.md).

---

## Agents

Before every agent run, Claude asks whether to use Claude Fable 5.2 (stronger, paid separately) or Opus 5.5 (the default). For `code-review` it recommends one based on the milestone's scope, and the user decides (`CLAUDE.md`, "Agent model"). Both can use Read, Grep, Glob and Bash. **Read-only is stated in their instructions, not enforced:** Bash can't be limited to specific commands in an agent's tool list, so an agent could still write. This is a known limitation (plan 00, decision 2).

### `code-review`
Reviews a diff, a branch or the whole repo for correctness, security, the standards (above all the time rule and tenant isolation) and whether the docs match the code. It also critiques the decisions in its scope. Findings are ranked by severity, each with a concrete failure scenario. Full agent: [.claude/agents/code-review.md](../.claude/agents/code-review.md).

### `grade-me`
Grades the repo the way the Rivhit interviewer will see it: each deliverable in the brief plus the senior-level signals, with red flags, likely Teams questions and the 3 fixes that would raise the grade most. Full agent: [.claude/agents/grade-me.md](../.claude/agents/grade-me.md).
