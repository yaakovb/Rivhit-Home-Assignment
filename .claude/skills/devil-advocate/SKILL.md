---
name: devil-advocate
description: Challenge one decision or design in depth. Optional and not part of the standard workflow (the code-review agent critiques decisions). Use only when the user asks to stress-test a choice.
argument-hint: "[decision id (e.g. D-017), plan path, or the decision in words]"
---

# Devil's advocate

Argue honestly **against** the decision in `$ARGUMENTS`, so that weak decisions are caught before they're built on. Don't edit any file. The output is a verdict that the user accepts or rejects.

This is a working tool, not a deliverable. The full output isn't saved anywhere. Only a one-line memo goes into the decision's **Challenged** field.

## Steps

1. **Find the decision.** It's a `D-NNN` entry in `DECISIONS.md`, an item in a plan's Decisions section, or text given in the arguments. If it's unclear what's being challenged, ask.
2. **Read its context:** `ASSIGNMENT.md` and the docs the decision touches (`documentation/ARCHITECTURE.md`, `DATA.md`, `PROJECT.md`, or the plan).
3. **Build the strongest case against it.** Steelman the alternatives. Don't argue against a straw man. Test it against:
   - **The brief:** clock-in and clock-out record times from an external API only (never the server or browser clock), multi-tenant, payroll-grade accuracy, a Zurich customer, the mandatory stack.
   - **Edge cases:** DST changes, a time API that is down, slow or returns a bad value, double clicks and concurrent requests, tenant data leaks, forgotten clock-outs, an employee deactivated mid-shift.
   - **Cost:** the deadline is Sunday 2026-12-06 10:00. Is this worth its time?
   - **Explainability:** can it be explained, and changed live, in the Teams interview?
4. **Give a verdict.** Don't reopen a decision just to have something to say. If it holds, say so.

## Output

```
## Devil's advocate: <decision id and title>

**Verdict:** keep | keep with notes | change | drop

**Strongest case against:** <2–4 sentences>

**Alternatives:**
| Option | Better at | Worse at |
|--------|-----------|----------|

**Failure modes and edge cases:** <bullets: what breaks, and whether the decision handles it>

**Questions an interviewer would ask:** <2–4 questions>

**Memo:** <one line for the Challenged field, e.g. "2026-12-03, keep with notes: document the 503 retry advice">
```

## Rules

- A **change** or **drop** verdict needs the user's approval before anything changes. Then the plan is updated and the decision is challenged again.
- **Keep with notes** changes nothing in the decision. The note goes in the memo only.
- Be blunt and short. One screen per decision.
