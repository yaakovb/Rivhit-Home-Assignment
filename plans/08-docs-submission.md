# Plan Milestone 08: Docs & submission

- **Milestone:** 8, "Docs & submission" (`documentation/PROJECT.md`: README, DECISIONS.md with the process decisions rewritten in full format (D-026), the production chapter, the final review)
- **Branch:** `milestone-8`, from `main` after milestone 7 was merged (`dada214`)
- **Status:** P1–P5 decided by you (2026-12-06), all as recommended (P1 and P3 asked together). Step 0 done: D-076 to D-080 written. Plan and D-076 to D-080 approved by you (2026-12-06), with Opus for the close's review and for the final gates; steps 1 to 5 done. Step 6: `/complete-milestone` passed with comments, merged into `main` with your approval (`14a6e6d`). Step 7 done: `/complete-mvp` passed and the first `grade-me` run found no red flag, so the loop ended (D-080); the `submission` branch was merged into `main` with your approval. Sharing the repo is your action
- **Date:** 2026-12-06

## Goal

Make the repository complete as a submission: every deliverable in the brief is present, accurate and easy to find, and the repo passes the final gates (`/complete-mvp`, then `grade-me` until no red flag is left) before it is shared. No new product features unless a decision below adds one.

## Scope

**In scope**
- `DECISIONS.md`: the process decisions still recorded briefly (D-002 to D-010, D-021 to D-029) rewritten in the full format, so no brief entry remains (D-026, `complete-mvp` check 6).
- The production chapter: what is missing for paying customers, and what of it already exists in the code (deliverable 4). It gathers every production-chapter item plans 00 to 07 deferred here.
- Notes on where Claude Code helped and where it had to be corrected, drawn from every plan's "Claude corrections" table (deliverable 5).
- A final pass over the README, `PROJECT.md` (deliverables checklist, status), `CLAUDE.md` and `AI_DEVELOPMENT_GUIDE.md`.
- The final gates: `/complete-milestone` for this milestone, `/complete-mvp`, and the `grade-me` loop (P5).
- The correction form, only if P4 chooses it.

**Out of scope**
- Building the production-chapter items themselves (a second time provider, lockout, a write layer for tenant isolation, and the rest): they are listed, not built.
- Performance tests (D-001).
- Sharing the repo with the reviewer: your action after the `grade-me` loop (D-010). I don't send the reviewer's address to GitHub unless you ask me to.

## Items deferred to this milestone

| Item | Source | Where in this plan |
|------|--------|--------------------|
| Full-format rewrite of the process decisions (D-026) | Plan 00 | Step 1 |
| The `grade-me` loop needs an end condition | Plan 00 (closing review #8) | P5, step 7 |
| Move the required test categories to `documentation/` (D-020) | Plan 01 | **Already done:** they live in `documentation/TESTING.md` (D-020); only `complete-mvp` names them, as its check list. Nothing left to do |
| A second, independent time provider (D-012) | Plan 02 | Step 2, production chapter |
| The time limit doesn't cover a slow response body (D-041) | Plan 02 | Step 2, production chapter |
| A write layer for tenant isolation; composite foreign keys | Plan 03 | Step 2, production chapter |
| A zone alias gets `503` and can flip `/health` | Plan 03 | Step 2, production chapter |
| Migrations run by the app in every environment (D-044) | Plan 03 | Step 2, production chapter |
| The correction form (D-068), with the DST-ambiguous local hour | Plans 04, 05, 06 | P4 |
| `Idempotency-Key` replay; a forgotten-clock-out threshold per company | Plan 04 | Step 2, production chapter |
| Password reset, lockout, two-factor login, refresh tokens and revocation, key rotation and a key vault, an external identity provider | Plan 05 | Step 2, production chapter |
| Onboarding a new customer company; one person in two companies; restoring a company's last admin; the last-admin race | Plan 05 | Step 2, production chapter |
| Login timing reveals whether an email has an account (D-063); the admin's create reveals it too (D-058) | Plans 05, 07 | Step 2, production chapter |
| An admin can correct their own open shift; a stated clock-out has no upper bound after the clock-in (D-065 notes) | Plan 05 | Step 2, production chapter |
| Any 5xx without a problem body reads as "the server can't be reached" (D-067 note) | Plan 06 | Step 2, production chapter |
| The race tests' static hooks | Plans 05, 07 | Step 2, production chapter (test harness) |
| A TLS-terminating proxy: forwarded headers, the https port, `/health` over http (D-074 review) | Plan 07 | Step 2, production chapter |
| Login per email can be held refused by someone who knows the email (milestone 7 re-run, finding 1, left as is by you) | Plan 07 | Step 2, production chapter, as a known limitation |

## Decisions

Decided by you on 2026-12-06 (multiple-choice questions), all as recommended. Each is recorded with `/decision-document` in step 0: P1 is D-076, P2 D-077, P3 D-078, P4 D-079, P5 D-080.

**P1. Where the production chapter lives. Decided: option 1, as recommended.**
1. **A new `documentation/PRODUCTION.md`**, linked from the top of the README, in two parts: what's missing for paying customers (grouped: security, data, operations, product), and what already exists in the code, each with a file or decision to look at.
2. A section at the end of the README.
3. A section in `DECISIONS.md`.

*Recommendation: option 1.* The brief asks for a "short chapter"; a file of its own keeps the README a run guide and is easy to point to in the interview. *What we give up:* one more file to find, which the README link solves.

**P2. How to rewrite the 18 brief process decisions. Decided: option 1, as recommended.**
1. **Each in the full format, keeping its id**, short (1–3 sentences a field), and remove the "Recorded briefly" section.
2. Merge related ones into fewer full entries (for example D-021 to D-025, the tooling conventions, into one), leaving the old ids as one-line pointers.

*Recommendation: option 1.* D-026 promised the full format, `complete-mvp` check 6 requires no brief entries, and other docs and plans cite these ids. *What we give up:* 18 entries of process detail; they stay short.

**P3. Where the notes on working with Claude Code go. Decided: option 1, as recommended.**
1. **A new `documentation/CLAUDE_CODE_NOTES.md`:** where Claude Code helped (with examples), every correction from the nine plans grouped by kind (wrong assumption, missed doc update, test that couldn't fail, and so on) with links to each plan's table, and what we changed in the workflow because of them.
2. A section in `AI_DEVELOPMENT_GUIDE.md`.
3. Only the plans' tables, as they are.

*Recommendation: option 1.* The brief asks explicitly where the tool helped and where we had to correct it; the plans hold the raw log, and one page that reads across them answers the question directly. *What we give up:* a summary that must match the plans, checked in step 3.

**P4. The correction form (D-068). Decided: option 1, no form, as recommended.**
1. **No form:** the correction stays an API (`POST /api/admin/shifts/{id}/close`, tested, with a curl example in the README); the production chapter lists the form.
2. Build the form in the admin's overdue list: a local time in the company's zone turned into UTC, asking which hour on the autumn fall-back and refusing the spring-forward gap, with Vitest tests on both Zurich changes.

*Recommendation: option 1.* The brief asks for a simple UI with the emphasis on the backend, the correction's rules and audit are built and tested in the API, and the form's DST handling is the riskiest UI code left. *What we give up:* an admin needs the API to correct a forgotten clock-out.

**P5. The final gates and when the `grade-me` loop ends. Decided: option 1, as recommended.**
1. **Close this milestone first, then the gates on `main`:** `/complete-milestone` (its `code-review` on this milestone's diff), merge after your approval; then `/complete-mvp` (with a whole-repo `code-review`) and `grade-me`. Fixes from either go on a short branch `submission`, merged after your approval. The loop ends when `grade-me` reports no red flag; findings below a red flag go into the production chapter or the known limitations, and each run's result is recorded in this plan.
2. The same, but the loop runs a fixed number of times.

*Recommendation: option 1.* `complete-mvp` check 1 needs every milestone closed, so this milestone closes before it; a severity bar ends the loop on the quality that matters, not on a count. *What we give up:* the gates' fixes land after the milestone's close, on their own branch.

## Steps

| # | Step | What |
|---|------|------|
| 0 | Decisions | P1–P5 recorded with `/decision-document` after your answers |
| 1 | Process decisions | D-002 to D-010 and D-021 to D-029 in full format (P2); the "Recorded briefly" section removed |
| 2 | Production chapter | Per P1: every item deferred to the production chapter by plans 00 to 07, grouped, each with why it matters for paying customers; and what exists in the code, each with where |
| 3 | Notes on Claude Code | Per P3, drawn from every plan's "Claude corrections" table and the reviews |
| 4 | The correction form | **Not built** (P4): the README gains a curl example for the correction API; the production chapter lists the form |
| 5 | Final docs pass | README (a short overview at the top, with links to every deliverable), `PROJECT.md` (deliverables ticked, status), `CLAUDE.md` (status), `AI_DEVELOPMENT_GUIDE.md` (the loop's end, P5) |
| 6 | Close | `/complete-milestone`, including `code-review` on the model you choose, and CI green on the last commit; merge after your approval |
| 7 | Final gates | Per P5: `/complete-mvp`, then `grade-me` on the model you choose, until no red flag is left; fixes on the `submission` branch. At the end: the status lines in the README, `CLAUDE.md` and `PROJECT.md` say what's final, and the notes on Claude Code are re-counted if the gates logged a correction (close review, finding 5) |

## Verification

| # | What is checked | How | Why this method |
|---|----------------|-----|-----------------|
| 0 | Each decision is in full format | **Agent review** of the entries against the plan; your review of the entries | The decisions are graded **Result (2026-12-06): written.** D-076 to D-080, each with every field, checked against this plan; no contradiction with `CLAUDE.md` or `documentation/` (`ARCHITECTURE.md`'s "no form yet" becomes D-079's wording in step 5). Your review of the entries: approved (2026-12-06) |
| 1 | No brief entry remains; each rewritten entry has every field and says what the process really does | **Agent search** (no "Recorded briefly" section, every `D-0NN` heading followed by all nine fields) and **agent review** of each entry against `CLAUDE.md`, the skills and the agents | `complete-mvp` check 6 and the brief's DECISIONS requirements **Result (2026-12-06): passed.** The 18 entries are rewritten in full, in id order (D-002 to D-010 after D-001, D-021 to D-029 after D-020), and the "Recorded briefly" section is gone. A script finds 80 entries, D-001 to D-080 in order, each with all nine fields, after D-001's missing Challenged field was added (correction 1). Each rewrite was checked against what the plans record: two of my own claims were wrong and fixed before the commit (`/devil-advocate` was used once more, on D-017; not every decision has a Challenged line from a close). The `decision-document` skill no longer mentions the removed section |
| 2 | Every deferred production-chapter item is in the chapter, and every "exists" claim points to real code | **Agent cross-check** of the chapter against the deferred tables of plans 00 to 07, and of each "exists" claim against the file it names | The chapter must be honest in both directions **Result (2026-12-06): passed.** `documentation/PRODUCTION.md` is written in two parts (missing, grouped as security, data, operations and product; and what exists, with a file or decision for each). Every row of this plan's deferred table maps to an item, and so does every item plans 00 to 07 deferred to the production chapter, re-read from their tables; the limitations in `DECISIONS.md` that name the production chapter are included too. Each file it links exists (a link check), and each "exists" claim was read against its code: three were corrected before the commit (the answer checks don't test a range, the 500 comes from `UseExceptionHandler`, not `Problems.cs`, and the key length check lives in `JwtOptions`), and an example zone alias was removed as unverified. Linked from the README's top and its layout table. **Shortened at your request (2026-12-06):** Part 1 had made the MVP look mostly missing, so related items are merged into 13 short bullets, four groups kept, each naming its decisions; the cross-check against this plan's deferred table was repeated, and every item is still there |
| 3 | Every plan's corrections are represented, and the counts match | **Agent cross-check** against the nine tables; your review of the wording | It is a summary of a graded log **Result (2026-12-06): agent cross-check passed; your review: you asked to continue with no change to the notes (2026-12-06), after approving the shortened production chapter.** `documentation/CLAUDE_CODE_NOTES.md` is written: how the work was split, where Claude helped (each example points to a plan row or a decision), the corrections grouped into eight kinds, and the workflow changes each caused. A script counted each plan's table: 18, 8, 4, 2, 8, 8, 1, 2 and 1, 52 in all, and every one of the 52 appears in exactly one group (group counts 4, 7, 5, 6, 15, 4, 9 and 2); after step 4 added correction 2, 53, with 08-2 in the "text written through a script" group; after step 5 added correction 3, 54, with 08-3 in the "docs left inconsistent" group. Each example and each workflow change was re-read against its row; one sentence claiming the rules held to the end was removed as unverifiable. Linked from `CLAUDE.md` and the README's layout table |
| 4 | The README's correction example works as written | **Agent check** of the curl example against `API.md` and the endpoint's validation | P4 keeps the correction as an API, so its example must be right **Result (2026-12-06): passed.** The README's "Try it" gains step 5: the employee clocks in, the admin closes the shift two minutes later at a stated UTC time, then a second close gets `409`. Checked against `API.md` and the endpoint's validation (UTC with a `Z`, a required reason, after the clock-in, at least a minute before now). Then **run live**: the bash blocks of steps 3 to 5 were extracted from the committed README and run against the local API and database: the correction returned `200` with `clockOutSource: correction`, and the repeat `409 Shift already closed`. (The local demo employee was deactivated from earlier UI testing; it was reactivated for the run and deactivated again after.) A byte scan of the README finds no control byte, after correction 2 |
| 5 | The docs describe what is built | **Agent review** of every changed doc against the code, then `code-review` at the close | The docs are graded **Result (2026-12-06): agent review passed; `code-review` follows at the close.** The README opens with what's built and a table pointing to each deliverable of the brief (every link checked to exist); its status line, stale since milestone 6, is replaced. `PROJECT.md` ticks every deliverable except granting the reviewer access (your action, D-010) and states the status; `CLAUDE.md`'s status is milestone 8's; the AI development guide states where the `grade-me` loop ends and where its findings and fixes go (D-080); `ARCHITECTURE.md` says the correction stays an API (D-079). A search of the docs for anything still pointing to the production chapter or milestone 8 as future work found `DATA.md`'s hosting region, missing from the chapter (correction 3). A byte scan of each changed file finds no control byte |
| 6 | The milestone is complete | `/complete-milestone`, including `code-review` on the model you choose, and CI green on the last commit | The standard gate **Result (2026-12-06): passed with comments**, see the close below |
| 7 | The submission is ready | `/complete-mvp` (a fresh clone following the README, the whole-repo review, the server-clock search) and `grade-me` until no red flag | The final gates in `CLAUDE.md` **`/complete-mvp` (2026-12-06): ready for grade-me.** All ten checks passed. Fresh clone from GitHub, following the README: the database, the API (migrated, seeded, `Healthy`), "Try it" steps 3 to 5 as written, and the UI with its proxy all worked; the secrets were passed as environment variables, which the README documents, so your user-secrets weren't overwritten. The server-clock search found 14 hits, none on a record path. The whole-repo `code-review` (Opus) found no important finding; you chose to fix findings 1 to 3 on the `submission` branch (stale status lines in plans 01, 07 and 08 and in `ARCHITECTURE.md`, and `correction` missing from `API.md`'s `clockOutSource`) and to list finding 4 (the UI's fixed "12 hours" text) in the production chapter. **`grade-me` (2026-12-06, Opus), run 1: no red flag**, overall 5 of 5 (every area 4 or 5). Its must-do was the final status lines (this step's last task, done). You chose to add its second suggestion, a grouped index at the top of `DECISIONS.md` (links built from the headings' GitHub anchors), and to leave the third, write-side tenant isolation, as D-043 deferred it. Its other lesser findings are documented limitations (the audit trail read through SQL only, enforcement of the time rule by review, D-031). No correction was logged by the gates, so the notes' count (54) stands |

## Risks

| Risk | Mitigation |
|------|-----------|
| The production chapter claims something exists that doesn't, or misses a deferred item | Step 2's cross-check against the plans and the code |
| The process rewrites describe the process as planned, not as practised (for example D-005's devil's advocate step, dropped by D-026) | Each entry is checked against what the plans record happened |
| A fresh clone fails on a step the README skips | `complete-mvp` check 3 follows the README exactly in a temporary folder |
| `grade-me` keeps finding something | P5's severity bar ends the loop |

## Done criteria

- [x] P1–P5 are decided (2026-12-06) and recorded in full format, approved by you.
- [x] No brief entry remains in `DECISIONS.md`.
- [x] The production chapter covers every item deferred to it, and every "exists" claim is checked against the code.
- [x] The notes on Claude Code are written and match the plans (reviewed by you, no change asked).
- [x] The README, `PROJECT.md`, `CLAUDE.md` and `AI_DEVELOPMENT_GUIDE.md` match what was built.
- [x] Each verification above has passed, or is recorded as deferred with a reason.
- [x] `/complete-milestone` passes, and `milestone-8` is merged into `main` after your approval.
- [x] `/complete-mvp` passes and `grade-me` reports no red flag.

`/complete-milestone` (2026-12-06, `code-review` on Opus): every check passed, with no important finding: a pass with comments, so no re-run. The build is clean, the backend passes 290/290 and the UI 64/64, every required category has tests, and CI is green. You chose to fix findings 1, 2, 3, 5, 6 and 7 before the merge, to decide on finding 4 only if the loop needs it, approved the Challenged lines of D-076 to D-080, and approved the merge after the fixes.

| # | Finding | Outcome |
|---|---------|---------|
| 1 (minor) | D-026 said `/devil-advocate` was used once more on D-017; that run was before D-026, and the later one was on D-060 | Fixed: D-026 names D-060 |
| 2 (minor) | D-003 said `frontend-standards` was added in milestone 6; it was milestone 1 | Fixed |
| 3 (minor) | D-022 and D-025 described checks no skill or rule holds (a working-tree check after each agent, skipping the model question) | Reworded to what happened: no skill checks the working tree; in milestones 7 and 8 you chose the model for the whole milestone in advance |
| 4 (minor) | D-080's loop has no cutoff time | **Left as it is, by your choice:** you decide on a cutoff only if the loop needs one. Recorded in D-080's Challenged line |
| 5 (minor) | Nothing in step 7 updates the status lines or re-counts the notes after the gates | Added to step 7 |
| 6 (minor) | D-068 and D-062 didn't point to the decisions that replaced parts of them (D-079, D-071) | Pointers added |
| 7 (nit) | The notes credited the EF Core migration-lock fact (03-2) to research; the close's review found it | The example is replaced with two facts Claude did check against the Claude Code docs (00-1, 00-11) |
| 8 (nit) | Two commits mixed changes (the notes' count one commit late; the hosting-region fix inside the docs pass) | Accepted: history isn't rewritten |

## Deferred to later milestones

| Finding | Moves to | What to do there |
|---------|----------|------------------|
| Every production-chapter item | After the MVP (a later version) | Listed in the production chapter; nothing is built for them here |

## Claude corrections

| # | What Claude got wrong | How it was caught and fixed |
|---|----------------------|-----------------------------|
| 1 | D-001, written in milestone 0, had no Challenged field, and no close noticed | Found by step 1's field check. Fixed: the field is added |
| 2 | Step 4: wrote the README's curl example through a Python string again, against the rule set by plan 05 corrections 7 and 8. The `sed` replacement `\1` became the control byte 0x01, and the line continuations and the `\n` of `-w` were lost | Caught by the byte scan right after the write, before any commit. Fixed in the editor, the byte replaced by number; the example was then run live from the committed file |
| 3 | Step 2's cross-check read the plans' deferred tables and `DECISIONS.md`, but not the other docs, so `DATA.md`'s "hosting region and data residency are noted for the production chapter" was missed, and row 2 recorded the chapter as complete | Found by step 5's search of the docs. The chapter's personal-data row now covers the hosting region, pointing to `DATA.md` |
| 4 | After the submission (2026-12-15): the end-to-end shift test (`ShiftEndpointTests`, from milestone 4) left the server clock at the real date while the fake provider starts at a fixed 2026-12-14 06:00 UTC. The overdue flag compares the two, so from 2026-12-14 18:00 the test's fresh clock-in read as overdue and the test failed | Found when the grade-me re-run's build failure was fixed and the full suite ran. Fixed: the test pins the server clock to the provider's time after its token is issued, as the overdue test already did. Full suite 290/290 |
| 5 | The first fix for correction 4 set the server clock for the whole test class before any token was issued. Tokens are minted with the server clock but checked against the real clock, so each was already expired and 12 tests got `401` | Caught by the next full test run, before any commit. Fixed as correction 4 says |
