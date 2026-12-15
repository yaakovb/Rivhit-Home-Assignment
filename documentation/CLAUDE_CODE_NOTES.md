# Working with Claude Code

This project was built with Claude Code from the first commit. This page answers the brief's question: where did the tool help, and where did it have to be corrected (D-078)? It summarizes. The source of record is the "Claude corrections" table at the end of each plan, written as each mistake happened. The setup itself (rules, skills, agents, the workflow) is described in the [AI development guide](AI_DEVELOPMENT_GUIDE.md).

## How the work was split

The user decided; Claude proposed and built. Every real choice was put to the user as a multiple-choice question with a recommendation, and recorded in [DECISIONS.md](../DECISIONS.md) with its alternatives and limits. Claude wrote the plans, the code, the tests and the docs, ran the builds, tests and searches, and logged its own mistakes. The user reviewed the judgment calls: each decision, each plan, the model for each agent run, and each merge.

## Where it helped

- **Turning the brief into a plan and decisions.** Nine plans (`plans/00` to `08`) and 80 decisions, each with the options considered, edge cases and what we chose not to do. Writing the alternatives down is what let the user overrule a recommendation, as with Serilog over the built-in logger (D-073).
- **Research before choosing.** The external time providers were compared on terms, limits and failure behaviour ([TIME_PROVIDERS.md](TIME_PROVIDERS.md)) before D-012. Facts about Claude Code itself were checked against its docs, which corrected Claude's own claims (rules load by path, plan 00 correction 1; Bash can't be narrowed, plan 00 correction 11).
- **Tests for the hard cases.** Integration tests against a real SQL Server cover the brief's risks: a shift across both Zurich DST changes, a time provider that is slow, wrong or down, two devices racing to clock in or out (with an interceptor that stages the race), and one company trying to read another's data. See [TESTING.md](TESTING.md).
- **Bite checks.** A test that must catch a bug was checked by planting the bug and watching it fail. This caught tests that could never fail (plan 04 correction 4) and showed which proposed tests couldn't be written as asked (recorded in plan 07's verification rows).
- **Reviews that found real bugs.** The `code-review` agent at each milestone's close found, among others: a clock-out race that turned a `409` into a `500` (plan 04 correction 7), a page number that overflowed into a `500` (plan 04 correction 6), provider errors that escaped the failover so the second provider was never tried (plan 02 correction 4), and control bytes hidden in the README's commands (plan 05 correction 7). It also changed a decision: login limited per address alone would have delayed whole offices behind one address, so login is limited per email (D-072).
- **Keeping the docs in step with the code.** `API.md`'s examples are real responses captured by a test, not written by hand (plan 04 correction 5).

## Where it had to be corrected

56 corrections are logged across the nine plans: 18 in plan 00, 8 in plan 01, 4 in plan 02, 2 in plan 03, 8 in plan 04, 8 in plan 05, 1 in plan 06, 2 in plan 07 and 5 in plan 08. Grouped by kind (an id like `04-7` means plan 04, correction 7):

| Kind | Count | Corrections | Typical example |
|------|-------|-------------|-----------------|
| Misreading the brief or the domain | 4 | 00-3, 00-4, 01-8, 02-1 | The brief bans the server clock *for the record*; Claude read it as a ban on all server-clock use and built an analyzer and a CI search on it. The user caught it in milestone 2, and both were removed (D-031 revised). 01-8 is plan 01's pointer to the same mistake |
| Wrong assumptions about a tool or library | 8 | 00-1, 00-9, 00-11, 01-5, 03-1, 03-2, 07-1, 08-5 | Claude said giving an agent Bash still keeps it "read-only, enforced"; Bash can run anything, so read-only is now stated as an instruction, not a guarantee (D-022) |
| Deciding something the user hadn't decided | 5 | 00-8, 00-10, 00-12, 04-1, 05-1 | While writing D-059, D-062 and D-063, Claude wrote three rules nobody had chosen as if they were settled. Caught before reporting; the user decided each |
| Skipping or misreporting a gate | 6 | 00-5, 00-15, 01-1, 01-3, 02-3, 05-6 | After fixing a failed close, Claude posted its own "ready to merge" table without running the gate again. Pushing four steps without checking CI hid a red build (05-6) |
| Docs, plans or decisions left inconsistent | 16 | 00-2, 00-6, 00-7, 00-13, 00-14, 00-16, 00-17, 00-18, 01-2, 01-4, 04-5, 04-8, 05-3, 07-2, 08-1, 08-3 | A plan's status line or a doc stayed stale while the work moved on; "MVP N" and "milestone N" were mixed until D-028 |
| A test that couldn't fail, or tested the wrong thing | 4 | 04-4, 05-2, 05-4, 06-1 | A test of "the stand-in headers are ignored in Production" used made-up ids, so it passed even with the headers on. The bite check caught it |
| Bugs and gaps in code or checks | 10 | 01-6, 01-7, 02-2, 02-4, 04-2, 04-3, 04-6, 04-7, 05-5, 08-4 | The clock-out race and the page overflow above; a type guarantee for `TimeReading` that didn't hold inside its own assembly (02-2) |
| Text written through a script | 3 | 05-7, 05-8, 08-2 | README commands written through a Python string turned `\1` into a control byte, which broke them. The fix of that row repeated the mistake once, and so did a README example in milestone 8; the byte scan caught it before the commit |

**Who caught them.** The user caught most of the design mistakes (the server-clock misreading, the hard-coded Zurich zone, the time offset per record, the naming). The `code-review` agent caught most of the bugs and the stale docs at the closes. CI caught a locale-dependent test (06-1) and the removed SQL Server image (05-6). Bite checks and Claude's own re-reading caught the rest.

## What changed in the workflow because of them

| Correction | What changed |
|------------|--------------|
| 00-8 | A decision and a correction are told apart by substance, not by which file changes (`CLAUDE.md`, D-006) |
| 00-12 | The user picks the model for every agent run, and Claude doesn't raise effort unasked (D-025) |
| 00-16 | One word for each thing: "milestone" for a stage, "the MVP" for the product (D-028) |
| 00-15, 02-3 | A failed `/complete-milestone` is run again in full after the fixes; Claude never writes an "after the fixes" verdict itself. A pass with comments needs no re-run (recorded in plan 02, correction 3) |
| 01-3 | Agents run every check that needs no judgment (builds, tests, searches, CI, a fresh clone); the user reviews only decisions, plans and merges |
| 02-1 | The time rule is enforced by code review at each close and before submission, not by tooling (D-031 revised) |
| 04-4 | Every test that must catch a bug gets a bite check, and its result is recorded in the plan |
| 04-5 | Each endpoint is documented in `API.md` from real responses |
| 05-6 | CI is checked after every push |
| 05-7, 05-8 | Every changed file gets a byte scan for control characters after it is written; text with backslashes goes through the editor, not a script |
| 00-14, 00-15 | `complete-milestone`'s checks were rewritten so each can pass, and the close includes a `code-review` run, not a summary from memory (D-005) |

Most of these rules live in the plans where the mistake happened and in the way the work was done, not in a skill or a hook (D-027: CI is the only enforcement).
