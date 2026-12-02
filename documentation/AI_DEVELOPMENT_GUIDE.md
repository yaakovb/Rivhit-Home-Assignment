# AI Development Guide

How we use Claude Code on this project: the **rules** it always follows, the **skills** we invoke for repeated workflows, and the **agents** we use for independent review.

Status: **planned**. None of these files exist yet.

| Type | Lives in | Loaded |
|------|----------|--------|
| General rules | `CLAUDE.md` (repo root) | Always, in every session. Holds the rules that apply to all work: `plan-standard` and `git-standard` |
| Scoped rules | `.claude/rules/*.md` | Loaded by Claude Code automatically. A `paths:` header limits each one to matching files, so it loads only when Claude reads or edits those files: `backend-standards`, `security-standards` |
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
   3. Challenge               devil-advocate ──► a decision changes? ──► back to 1
        │ decisions hold
   4. Record                  decision-document
        │
   5. Build → Test → Commit   test, git-standard      (repeat for each step)
        │
   6. Close                   complete-milestone (includes code-review)

 Before submission
   7. MVP gate                complete-mvp
        │
   8. Outside view            grade-me ──► red flags? ──► fix, then back to 7 or to a milestone
        │ no red flags left
   9. Share                   give the reviewer access to the repo and submit
```

### Each milestone
1. **Plan:** Write `plans/NN-short-name.md` following `plan-standard`. No code until it exists.
2. **Identify decisions:** List the decisions this milestone makes in the plan's **Decisions** section.
3. **Challenge:** Run `devil-advocate` on each decision. If one changes, update the plan and challenge it again. Iterate until the decisions hold.
4. **Record:** Run `decision-document` for each decision, so `DECISIONS.md` grows as we go.
5. **Build → Test → Commit:** For each step, write the code following the scoped rules, run its verification (`test` and anything else the plan lists), and commit following `git-standard`. Repeat until every step is done.
6. **Close:** Run `complete-milestone`. The milestone closes and merges only when its checklist passes.

### Before submission
7. **MVP gate:** Run `complete-mvp`. Every check passes or is recorded as a known limitation.
8. **Outside view:** Run `grade-me`. Fix its red flags, then run the gate again, or go back to a milestone if one needs more work. Repeat until no red flags are left.
9. **Share:** Only now give the reviewer access to the repo and submit.

`grade-me` can also run mid-project, for a quick check on how the work looks from the outside.

---

## Rules

### `backend-standards`
Scoped to `**/*.cs`. The external-time rule, UTC everywhere, thin endpoints, async with cancellation, `ProblemDetails` errors, migrations and database-enforced invariants. Full rule: [.claude/rules/backend-standards.md](../.claude/rules/backend-standards.md).

### `security-standards`
Scoped to `**/*.cs` and `**/appsettings*.json`. Tenant from the token only, server-side authorization, no hard deletes plus an audit trail, no secrets in the repo, validated input and a locked-down attack surface. Full rule: [.claude/rules/security-standards.md](../.claude/rules/security-standards.md).

### `plan-standard`
No milestone starts without a written plan (`plans/NN-short-name.md`), and every step in it states how it's verified. Full standard: [CLAUDE.md](../CLAUDE.md#plan-standard).

### `git-standard`
One logical change per commit, one branch per milestone, merged only after `complete-milestone` passes and the user approves. Full standard: [CLAUDE.md](../CLAUDE.md#git-standard).

---

## Skills

### `devil-advocate`
Argues against a decision before we commit to it, and gives a verdict: keep, keep with notes, change or drop. A change or drop needs the user's approval. Full skill: [.claude/skills/devil-advocate/SKILL.md](../.claude/skills/devil-advocate/SKILL.md).

### `decision-document`
Writes a decision into `DECISIONS.md` in the standard format, including whether it was challenged. It proposes edits to contradicting docs instead of making them silently. Full skill: [.claude/skills/decision-document/SKILL.md](../.claude/skills/decision-document/SKILL.md).

### `test`
Runs the backend and frontend tests, explains failures, and reports any of the 5 required test categories that are missing (tagged with `[Trait("Category", ...)]`). Full skill: [.claude/skills/test/SKILL.md](../.claude/skills/test/SKILL.md).

### `complete-milestone`
The 7-item checklist for closing a milestone, including `/test` and a `code-review` run. It only reports. Merging waits for the user's approval. Full skill: [.claude/skills/complete-milestone/SKILL.md](../.claude/skills/complete-milestone/SKILL.md).

### `complete-mvp`
The 10-item final gate after the last milestone, run before `grade-me`: a fresh clone works, there's no server clock in clock records, and every deliverable is present. It only reports. Full skill: [.claude/skills/complete-mvp/SKILL.md](../.claude/skills/complete-mvp/SKILL.md).

---

## Agents

### `code-review`
A read-only reviewer for a diff, a branch or the whole repo.

- **Correctness:** bugs, race conditions, broken edge cases.
- **Security:** checks against `security-standards`, with tenant isolation first.
- **Standards:** checks against `backend-standards`, especially the external-time rule.
- **Documentation alignment:** README, `DECISIONS.md`, `ARCHITECTURE.md`, `DATA.md` and the plans match what the code actually does.
- **Anything else:** dead code, missing tests, unclear naming, things that would be hard to explain or change live.
- **Output:** findings ranked by severity, each with its file and line and a concrete failure scenario. It doesn't fix anything.

### `grade-me`
Reviews the repo the way the interviewer will see it.

- **Reads:** `ASSIGNMENT.md`, the code, the git log, the docs and the `.claude/` folder.
- **Scores:** each deliverable in the brief (code, commit history, README, `DECISIONS.md`, production chapter, Claude artifacts) and the senior-level signals (production thinking, multi-tenancy, handling of the time constraint).
- **Output:** a grade per area, the top strengths, the red flags, the questions likely to come up in the Teams meeting, and how ready the code is for live changes.
- Read-only and blunt. It's useful at any stage, not just at the end.
