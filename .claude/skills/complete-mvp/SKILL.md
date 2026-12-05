---
name: complete-mvp
description: The final gate before calling the MVP done, run after the last milestone closes and before the grade-me agent. Checks the brief's deliverables end to end.
---

# Complete MVP

Run the final checklist. Gather evidence for every item. **Report only.** Don't fix anything, and never share the repo. Sharing happens only after the `grade-me` loop, and only when the user decides.

## Checklist

1. **Milestones closed:** every plan in `plans/` was closed with `/complete-milestone`.
2. **Build and tests:** the build is clean and `/test` passes, with all required categories in `documentation/TESTING.md` present.
3. **Fresh clone works:** clone the repo into a temporary folder and follow the README exactly, including database setup. Report the first step that fails, if any.
4. **No server clock in clock records:** search the source (not the tests) for `DateTime.Now`, `DateTime.UtcNow`, `DateTime.Today`, `DateTimeOffset.Now`, `DateTimeOffset.UtcNow`, `TimeProvider.System`, `TimeProvider.GetUtcNow()`, `TimeProvider.GetLocalNow()` and the SQL clock functions (`SYSUTCDATETIME()`, `GETUTCDATE()`, `GETDATE()`, `SYSDATETIME()`, `SYSDATETIMEOFFSET()`, `CURRENT_TIMESTAMP`) (D-031). Server-clock use is allowed outside clock records; every hit must be outside any clock-record path, and every record time must come from `ITimeSource`, except the one allowed exception, the admin's correction of a forgotten clock-out (D-065, `AdminService.CloseShiftAsync`, `ClockOutSource = "correction"`). List each hit and say why it's acceptable.
5. **Tenant isolation:** a `TenantIsolation` test exists and passes.
6. **`DECISIONS.md` complete:** every entry is in the full format and covers decisions, alternatives, edge cases, what we chose not to do, and known limitations. No brief entries remain.
7. **Production chapter:** written, covering what's missing for paying customers and what already exists in the code.
8. **Claude artifacts:** `CLAUDE.md`, `.claude/` (rules, skills, agents) and every plan in `plans/`, each with its "Claude corrections" section.
9. **Whole-repo review:** run the `code-review` agent on the whole repo. First ask the user whether to run it on Fable or Opus, with a recommendation (see "Agent model" in `CLAUDE.md`). Never choose yourself. Passes when no important finding is open.
10. **Git history:** many meaningful commits following the git standard, and everything is pushed.

## Output

```
## Complete MVP

| # | Check | Status | Evidence |
|---|-------|--------|----------|

Status is one of: pass | fail | accepted limitation

**Verdict:** ready for grade-me | not ready (<what's missing>)
```
