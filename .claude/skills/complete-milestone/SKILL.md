---
name: complete-milestone
description: Check everything that must be true before a milestone is closed and its branch merged, including a code-review agent run. Use at the end of every milestone.
argument-hint: "[milestone number; defaults to the current milestone-N branch]"
---

# Complete milestone

Go through the checklist for the milestone in `$ARGUMENTS`, or the one named by the current `milestone-N` branch. Gather evidence for every item. **Report only.** Don't tick boxes, merge or fix anything. The user decides what happens next.

## Steps

1. Find the plan: `plans/NN-*.md`, where `NN` is the milestone number.
2. Check each item below and record its evidence.
3. Run the `/test` skill.
4. Run the `code-review` agent on the milestone's changes (`git diff main...HEAD`). First ask the user whether to run it on Fable or Opus, with a recommendation based on the milestone's scope (see "Agent model" in `CLAUDE.md`). Never choose yourself.
5. Report the results. For each decision the review critiqued, propose a one-line update to its **Challenged** field in `DECISIONS.md` (date, verdict, short note). Write it only after the user approves. Before the merge, write the minor findings into the plan's "Deferred to later milestones" table, so they don't live only in this report.

## Checklist

A check fails only on something that matters: a step not done, failing tests, an important review finding left open, a missing decision entry, or work not committed and pushed. Minor findings and nits never fail a check on their own. List them under "Minor findings" and carry them into the next milestone's plan (D-029).

1. **Steps done:** every step in the plan is done, and each step's verification passed and is recorded in the plan. The step that closes the milestone (running this skill and merging) is excluded, since it can't be done before this check.
2. **Build and tests:** the build is clean and `/test` passes. Before any code exists, mark this "not applicable".
3. **Code review:** `code-review` found no important issue, or each finding is fixed or recorded as a known limitation.
4. **Decisions recorded:** every decision in the plan's Decisions section has an entry in `DECISIONS.md`.
5. **Docs match:** the README, `CLAUDE.md` and everything in `documentation/` (`PROJECT.md`, `ARCHITECTURE.md`, `DATA.md`, `AI_DEVELOPMENT_GUIDE.md`) match what was built.
6. **Plan up to date:** done criteria ticked, except the ones about this check passing and the merge, "Claude corrections" filled in, any drift from the original plan noted, every deferred check recorded with the milestone it moves to, and every item that earlier plans deferred to this milestone either done or re-deferred.
7. **Git:** commits follow the git standard in `CLAUDE.md`, and the branch is pushed with nothing uncommitted.

## Output

```
## Complete milestone NN

| # | Check | Status | Evidence |
|---|-------|--------|----------|

Status is one of: pass | fail | accepted limitation | not applicable

**Minor findings (carried to the next milestone's plan):** <one line each, or "none">

**Verdict:** ready to merge | not ready (<what's missing>)
```

If the verdict is "ready to merge", ask the user for approval. Merge `milestone-N` into `main` only after the user says so.
