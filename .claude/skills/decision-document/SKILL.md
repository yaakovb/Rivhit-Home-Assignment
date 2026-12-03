---
name: decision-document
description: Record a decision in DECISIONS.md in the standard format, or rewrite an existing brief entry in full. Use for every decision a milestone makes (step 3 of the workflow), or when the user asks to record a decision.
argument-hint: "[decision id to rewrite (e.g. D-002), or the new decision in words]"
---

# Decision document

Write the decision in `$ARGUMENTS` into `DECISIONS.md`, in the standard format, while the work is happening rather than from memory at the end.

## Steps

1. **Decision or correction?** A decision is a real choice between alternatives that shapes the product or how we work. A correction fixes something Claude got wrong or missed. Where the change lands (docs, plan or code) is only a hint (see `CLAUDE.md`). If it's a correction, don't write it here. Log it in the current plan's "Claude corrections" section and tell the user.
2. **Pick the id.** Rewriting an entry keeps its id. A new decision gets the next free `D-NNN`.
3. **Gather the content:** the plan, the docs it touches, and the `/devil-advocate` output for this decision if there is one. Its alternatives can feed "Options considered". Its memo goes in "Challenged" as is.
4. **Write the entry** in the format below. Full entries go in id order, after the "Recorded briefly" section. When rewriting a brief entry, remove its one-liner from that section.
5. **Check consistency** against `CLAUDE.md`, `documentation/` and the current plan. If the entry contradicts any of them, **don't fix it silently.** List each contradiction, propose the edit, and apply it only after the user approves.
6. Don't commit. The entry is committed together with the work it belongs to (git standard: docs travel with code).

## Format

```
## D-NNN: <short title stating the decision>

- **Date:** YYYY-MM-DD
- **Context:** <the problem, and why a decision was needed>
- **Options considered:**
  1. <option>
  2. <option>
- **Decision:** <which option, stated plainly>
- **Why:** <the reasons that decided it>
- **Consequences:** <what this makes easier or harder>
- **Edge cases:** <the edge cases it touches, and how they're handled>
- **Not doing / limitations:** <what we chose not to do, known limits, production-chapter items>
- **Challenged:** <one line: the code-review critique or devil's advocate memo (date, verdict, short note), or "not challenged yet">
```

Use `D-001` in `DECISIONS.md` as the reference example. Keep each field to 1–3 sentences.
