# Project Documentation

Status: **in progress**, milestones 0–7 closed and milestone 8 (Docs & submission) in progress: the production chapter ([PRODUCTION.md](PRODUCTION.md)) and the notes on Claude Code ([CLAUDE_CODE_NOTES.md](CLAUDE_CODE_NOTES.md)) are written; the final gates and sharing the repo remain. This is the working plan and is updated as the project evolves.

## Goal

Ship a production-minded, multi-tenant time-clock SaaS (ASP.NET Core + SQL Server + React) where every clock event is timestamped by an external time API, for the company's time zone (the first customer is in `Europe/Zurich`). See [../ASSIGNMENT.md](../ASSIGNMENT.md).

## Deliverables checklist

- [x] Backend API (ASP.NET Core)
- [x] SQL Server schema + migrations + seed data
- [x] Simple React UI (login, a single clock in/out button driven by the current shift, my shifts, admin employee list)
- [x] Automated tests (unit + integration, incl. time/DST edge cases)
- [x] `README.md` — local run instructions incl. DB setup
- [x] `DECISIONS.md` — decisions, alternatives, edge cases, non-goals, limitations
- [x] Production chapter — what's missing for paying customers vs. what exists
- [x] `CLAUDE.md`, `.claude/` folder, work plans (`plans/`)
- [x] Notes on where Claude Code helped and where it needed correcting
- [x] Full, meaningful commit history
- [ ] Repo access granted to `tamirh@rivhit.com`

## Milestones

| # | Milestone | Outcome |
|---|-----------|---------|
| 0 | Setup | Repo, docs, CLAUDE.md, AI development guide (rules, skills, agents) |
| 1 | Skeleton | Solution structure, Docker SQL Server, EF Core, health check, CI build |
| 2 | Time source | `ITimeSource` over one external provider (time.now), failover-ready, using the company's time zone; reject when it fails; tests |
| 3 | Domain + data | Tenants, employees, shifts, audit log; migrations; tenant isolation |
| 4 | Clock in/out API | Endpoints, validation, double-click safety (`409`), concurrency safety |
| 5 | Auth | Login, roles (CompanyAdmin / Employee), tenant from token |
| 6 | Frontend | Minimal React UI over the API |
| 7 | Hardening | Error handling (a `500` `ProblemDetails`), structured logging (Serilog), rate limits, HTTPS and CORS, and the fixes deferred by earlier milestones |
| 8 | Docs & submission | README, DECISIONS.md (process decisions rewritten in the full format; product decisions are rewritten in the milestones that build them, D-026), the production chapter, the notes on Claude Code, the final gates (D-080) |

Deadline: **Sunday 2026-12-06 10:00**.

## Working agreements

- Every milestone starts with a written plan in `plans/` (deliverable: shows how we worked with Claude Code).
- Small, focused commits with clear messages.
- Record decisions in `DECISIONS.md` as they are made, not at the end.
- Log notable Claude Code corrections (where it got something wrong and we fixed it) for the final write-up.

## Answered questions

See `DECISIONS.md` for each one.

- **Time providers:** one provider, time.now, failover-ready (D-012). A second provider is a production-chapter item.
- **Time API down:** if the provider fails, the clock action is rejected (D-013).
- **Forgotten clock-outs:** flagged for the company admin (`CompanyAdmin`) after 12 hours (D-014).
- **Manual corrections:** only the company admin's closing of a forgotten open shift, at a stated time with a reason, built in milestone 5 (D-015, D-065). Closed shifts and clock-in times are never edited.
- **Workflow enforcement:** CI build and test only, set up in milestone 1. No hooks that force workflow steps. The time rule (record times only from the provider) is enforced by code review, not by tooling (D-031, revised in milestone 2).

## Open questions

None. The last one, the threshold for flagging a forgotten clock-out, was settled in milestone 4 (12 hours, D-014).
