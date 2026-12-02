# Project Documentation

Status: **planning** — this document is the working plan and will be updated as the project evolves.

## Goal

Ship a production-minded, multi-tenant time-clock SaaS (ASP.NET Core + SQL Server + React) where every clock event is timestamped by an external `Europe/Zurich` time API. See [../ASSIGNMENT.md](../ASSIGNMENT.md).

## Deliverables checklist

- [ ] Backend API (ASP.NET Core)
- [ ] SQL Server schema + migrations + seed data
- [ ] Simple React UI (login, clock in/out, my shifts, admin employee list)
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
| 2 | Time source | `ITimeProvider` over external Zurich API, timeouts/retry/fallback, tests |
| 3 | Domain + data | Tenants, employees, shifts, audit log; migrations; tenant isolation |
| 4 | Clock in/out API | Endpoints, validation, idempotency, concurrency safety |
| 5 | Auth | Login, roles (CompanyAdmin / Employee), tenant from token |
| 6 | Frontend | Minimal React UI over the API |
| 7 | Hardening | Edge-case tests, logging, error handling (ProblemDetails) |
| 8 | Docs & submission | README, DECISIONS.md, production chapter, final review |

Deadline: **Sunday 2026-12-06 10:00**.

## Working agreements

- Every milestone starts with a written plan in `plans/` (deliverable: shows how we worked with Claude Code).
- Small, focused commits with clear messages.
- Record decisions in `DECISIONS.md` as they are made, not at the end.
- Log notable Claude Code corrections (where it got something wrong and we fixed it) for the final write-up.

## Open questions

- Which external time API is primary, and do we add a second provider as failover?
- Policy when the time API is down: reject the clock event, or accept it as "pending" and stamp it once the API recovers?
- How to handle forgotten clock-outs (auto-close? flag for manager?)
- Manual corrections by a manager: in scope, or only documented as a production gap?
