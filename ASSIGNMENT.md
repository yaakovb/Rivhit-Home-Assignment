# Home Assignment — Backend Senior (Rivhit)

> Source: `משימת בית Backend Senior.docx` (original, in Hebrew). This file is an English explanation of it.

## What we are building

A **time-and-attendance system** (שעון נוכחות) that lets employees **clock in** and **clock out** of shifts.

It must be treated as a **real product going to production**:

- It is sold **as a service (SaaS) to companies**. Each company manages **its own employees** → the system is **multi-tenant**.
- The **first customer is in Zurich, Switzerland**.
- **Payroll will be calculated from the data the system stores** — we do *not* implement payroll, but the data must be accurate, complete and trustworthy enough to pay people from.

## Tech stack (mandatory)

| Layer    | Technology           |
|----------|----------------------|
| Backend  | ASP.NET Core         |
| Database | Microsoft SQL Server |
| Frontend | ReactJS              |

- A **simple UI is enough** — the emphasis is on the **backend**.
- Development must be done **with Claude Code throughout the whole process**.

## The hard constraint

> Every Clock In / Clock Out record **must be based on a time received from an external API service** (our choice) for the **`Europe/Zurich`** time zone.
> **Do not** use the browser clock or the server's local clock for the record.

Implications:
- The server needs an abstraction over an external time provider (e.g. timeapi.io), with timeouts, retries and a clear failure policy.
- If the time provider is unavailable, we cannot silently fall back to `DateTime.Now`. We have to decide what happens (reject, retry, or fail over to a second external provider).
- Zurich observes DST (CET/CEST), so shifts can cross DST transitions. Durations must be computed from absolute instants, not local wall-clock times.

## Deliverables

Submit a **GitHub repo** link by email reply. **Grant access to `tamirh@rivhit.com`.**

1. **The code**, with **full commit history** (many meaningful commits, not one big dump).
2. **README** with local run instructions, **including database setup**.
3. **DECISIONS.md** containing:
   - the main decisions,
   - alternatives considered and why we chose what we chose,
   - edge cases identified and how they were handled,
   - what we chose **not** to do,
   - known limitations.
4. **A short production chapter**: what is still missing for the system to run for **paying customers**, and which of that **already exists in the code**.
5. **Claude Code work artifacts**: `CLAUDE.md`, the `.claude/` folder, and **work plans**. Anything that shows how we worked with the tool, where it helped, and where we had to correct it.

## Deadline

**Sunday 6 December 2026, 10:00.**

## What happens next

If the submission is selected, there will be a **Teams meeting**:
1. Present the project and explain the system structure and the decisions made.
2. Make live changes to the project together, **both by hand-written code and with AI**.

→ The codebase must be easy to explain and easy to modify live. Keep it clean, conventional and well-documented.
