# Handover: milestone 4 close, from the local session to the cloud session

Written 2026-12-04. Delete this file once you've picked the work up and the user agrees (the last handover was deleted at the user's request).

## Where things stand

- **Branch:** `milestone-4`, pushed, nothing uncommitted. HEAD `0ffe0a8` (this handover is the next commit). `main` is at milestone 3's merge. Don't merge until the close passes **and the user approves**.
- **Milestone 4 (Clock in/out API):** steps 0–6 done; see `plans/04-clock-api.md` (every step's verification result is recorded there). Decisions P1–P11 are D-014, D-015, D-016, D-020 and D-050–D-056 in `DECISIONS.md`, all in full format, and every Challenged field holds the review's verdict.
- **Tests:** 157/157 locally (`dotnet test`, Docker needed for Testcontainers). CI was green through `c14a521`; `0ffe0a8` was still running when this was written, so check it: `gh run list --branch milestone-4`.
- **Step 7 (the close):** the first `/complete-milestone` run **failed** on check 6 (plan bookkeeping). The `code-review` agent (Opus) found no important issues and 6 minor + 3 nits. All were handled with the user's choices:
  - #1 (provider skew on clock-in): the user chose to **extend D-051**. A clock-in time not after the last clock-out now gets `503` (`3b2b5e0`).
  - #2 (page overflow) and #3 (clock-out race re-read): fixed with tests, corrections 6 and 7 (`c14a521`).
  - #4 (a deactivated employee's open shift can never be closed): the user chose **keep as is**. It's a known limitation recorded in D-052 and D-015.
  - #5–#9 (stale plan and doc statements): fixed, correction 8 (`0ffe0a8`).

## What to do next

1. **Re-run `/complete-milestone 4` in full**: the checklist, `/test`, and the `code-review` agent. That's the user's rule for a failed close. Never write an "after the fixes" checklist yourself.
2. **Before running `code-review`, ask the user: Fable or Opus.** Never choose yourself. They chose Opus for every close so far.
3. Post the agent's **full report first**, then the checklist table, then your summary and recommendations.
4. If it passes: record the step 7 result in plan 04 (verification row 7, the last done criterion, the Status line). Carry any minor findings into the "Deferred to later milestones" table. Ask the user to approve the merge, then merge `milestone-4` into `main` (`--no-ff`, like earlier milestones) and push.
5. Then milestone 5 (Auth) starts with a plan, `plans/05-auth.md`, per the plan standard in `CLAUDE.md`. It must take in every item earlier plans deferred to milestone 5. The stand-in auth (D-050) is replaced by JWT with the same `company_id` / `employee_id` claims. D-056 says milestone 5 decides how the first company and users are created.

## How this user works (from the local session's memory, which the cloud session doesn't have)

- **The user decides.** Present choices as multiple-choice questions with a recommendation. Stop and ask when a decision is needed; don't move to the next step or phase without approval. When asked to run several steps, stop only for decisions, and then say briefly what's done, what's left, and the question.
- **Decision vs. correction:** log every mistake Claude made in the plan's "Claude corrections" table as it happens. The user reminds you if you forget. A real choice between alternatives is a decision and goes in `DECISIONS.md`.
- **Explain every change; never change things silently.** Stick to the request: no unrequested extras. Propose them instead.
- **Agent work vs. user work:** builds, tests, searches and CI checks are your job, so record their results in the plan. The user reviews only judgment calls. For step 6 (docs) of this milestone they delegated their doc review to `code-review`.
- **Words:** say "milestone N" for a stage and "the MVP" for the product. Never call a milestone an MVP. "Defer to a later MVP" means after the MVP (the production chapter), not to a later milestone.
- **The time rule** (`CLAUDE.md`): only clock-in and clock-out record times come from `ITimeSource`. The server clock (`TimeProvider`) is fine and expected everywhere else. It's enforced by code review only (D-031): no analyzer, no CI grep.
- **Bite checks:** for tests that must be able to fail (races, atomicity, the Production check), break the code on purpose once and confirm the test fails. One test in this milestone couldn't fail until that check caught it (correction 4).
- **Deadline:** Sunday 2026-12-06 10:00. Milestones 5–8 remain: auth, UI, hardening, docs and submission.
- **Never** commit secrets or `.env`, share the repo before the `grade-me` loop, or put the user's personal details in anything sent outside.

## Local-only facts

- The local folder keeps the old "Revhit" name; the GitHub repo is `yaakovb/Rivhit-Home-Assignment` (private).
- The local SQL Server container `timeclock-sqlserver` runs on `127.0.0.1:1433` with image `mcr.microsoft.com/mssql/server:2022-CU28-ubuntu-22.04`. The cloud session only needs Docker for the tests, which start their own container.
