# Project Documentation

Status: **planning** — this document is the working plan and will be updated as the project evolves.

## Goal

Ship a production-minded, multi-tenant time-clock SaaS (ASP.NET Core + SQL Server + React) where every clock event is timestamped by an external time API, for the company's time zone (the first customer is in `Europe/Zurich`). See [../ASSIGNMENT.md](../ASSIGNMENT.md).

## Deliverables checklist

- [ ] Backend API (ASP.NET Core)
- [ ] SQL Server schema + migrations + seed data
- [ ] Simple React UI (login, a single clock in/out button driven by the current shift, my shifts, admin employee list)
- [ ] Automated tests (unit + integration, incl. time/DST edge cases)
- [ ] `README.md` — local run instructions incl. DB setup
- [ ] `DECISIONS.md` — decisions, alternatives, edge cases, non-goals, limitations
- [ ] Production chapter — what's missing for paying customers vs. what exists
- [ ] `CLAUDE.md`, `.claude/` folder, work plans (`plans/`)
- [ ] Notes on where Claude Code helped and where it needed correcting
- [ ] Full, meaningful commit history
- [ ] Repo access granted to `tamirh@rivhit.com`

## Milestones

| # | Milestone | Outcome |
|---|-----------|---------|
| 0 | Setup | Repo, docs, CLAUDE.md, AI development guide (rules, skills, agents) |
| 1 | Skeleton | Solution structure, Docker SQL Server, EF Core, health check, CI build |
| 2 | Time source | `ITimeSource` over two external providers (primary + failover), using the company's time zone; reject when both fail; tests |
| 3 | Domain + data | Tenants, employees, shifts, audit log; migrations; tenant isolation |
| 4 | Clock in/out API | Endpoints, validation, idempotency, concurrency safety |
| 5 | Auth | Login, roles (CompanyAdmin / Employee), tenant from token |
| 6 | Frontend | Minimal React UI over the API |
| 7 | Hardening | Edge-case tests, logging, error handling (ProblemDetails) |
| 8 | Docs & submission | README, DECISIONS.md (process decisions rewritten in the full format; product decisions are rewritten in the milestones that build them, D-026), production chapter, final review |

Deadline: **Sunday 2026-12-06 10:00**.

## Working agreements

- Every milestone starts with a written plan in `plans/` (deliverable: shows how we worked with Claude Code).
- Small, focused commits with clear messages.
- Record decisions in `DECISIONS.md` as they are made, not at the end.
- Log notable Claude Code corrections (where it got something wrong and we fixed it) for the final write-up.

## Answered questions

See `DECISIONS.md` for each one.

- **Time providers:** two external providers, a primary and a failover. If a call fails, we switch to the other. The exact providers are chosen during development.
- **Time API down:** if both providers fail, the clock action is rejected.
- **Forgotten clock-outs:** flagged for the company admin (`CompanyAdmin`).
- **Manual corrections, including the API to fix a forgotten clock-out:** out of scope for now. A stretch goal if time allows.
- **Workflow enforcement:** CI build and test only, set up in milestone 1. No hooks that force workflow steps. The time rule is enforced at build time since milestone 1: a banned-API analyzer and a CI search for SQL clock functions (D-031).

## Open questions

- The threshold for flagging a forgotten clock-out (to decide in the plan).
