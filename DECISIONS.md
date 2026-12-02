# Decisions

The main decisions made in this project: the alternatives we considered, why we chose what we chose, edge cases, what we chose not to do, and known limitations.

A **decision** is any new entry in, or change to, the core documentation or a plan. Changes made only in code are corrections and are logged in each plan's "Claude corrections" section.

---

## Recorded briefly (setup phase, before MVP 0 planning)

These were made before `decision-document-skill` existed. They'll be rewritten in the full format once the skill is created.

- **D-002, AI setup structure:** We work with Claude Code through rules, skills and agents, all described in `documentation/AI_DEVELOPMENT_GUIDE.md`, which replaced the earlier `SKILLS.md`. Skills for running the app locally and for migrations are dropped for now.
- **D-003, Where rules live:** General rules (`plan-standard-rule`, `git-standard-rule`) go in `CLAUDE.md`. Code-specific rules (`backend-standards-rule`, `security-standards-rule`) go in `.claude/rules/`, each scoped to matching file paths.
- **D-004, `CLAUDE.md` over `AGENTS.md`:** The brief names `CLAUDE.md`, and it's the file Claude Code reads first. `AGENTS.md` only matters if other AI tools are used, and they aren't.
- **D-005, Workflow:** Each milestone goes plan → identify decisions → devil's advocate → record → build/test/commit → `complete-milestone-skill`. Before submission: `complete-MVP-skill` → `grade-me-agent`, repeated until no red flags are left.
- **D-006, Decision vs. correction:** A change to the core docs or a plan is a decision and goes in this file. A change made only in code is a correction and goes in the plan's "Claude corrections" section.
- **D-007, Verification for every step:** Each plan step states what is checked and how: unit tests, integration tests, agent review, manual review or a manual test.
- **D-008, Git standard:** One logical change per commit, one branch per milestone, docs updated in the same commit as the code they describe, and a `Co-Authored-By: Claude` trailer on AI-assisted commits.
- **D-009, Roles belong to the architecture:** The role model is defined in `ARCHITECTURE.md`, not in the security standard. The standard only requires that every endpoint checks authorization on the server.
- **D-010, Private repo:** The repo stays private and is shared with the reviewer only after the `grade-me-agent` loop is done.

**Open, not yet decided:**
- How much of the workflow to enforce with tools (CI, hooks, analyzers) rather than leaving it to `CLAUDE.md` and the checklists.

---

## D-001: Performance testing is out of scope

- **Date:** 2026-12-02
- **Context:** The verification options in `plan-standard-rule` included performance tests. The deadline is 6 Dec 2026, and the brief focuses on correct, trustworthy data, multi-tenancy and the external-time constraint, not on throughput.
- **Options considered:**
  1. Load-test the clock endpoints (e.g. with k6 or NBomber).
  2. A single smoke load test.
  3. No performance tests.
- **Decision:** Option 3. Performance tests are out of scope.
- **Why:** For a time clock, the main risk under load is wrong data when requests arrive at the same moment, such as a double clock-in. That's a correctness problem, and the integration tests for concurrent clock events cover it. Throughput and latency numbers wouldn't change any design choice at this stage, and the time is better spent on correctness and documentation.
- **Consequences:** We have no measured throughput or latency. This includes the extra time each clock event takes while it waits for the external time API.
- **Edge cases:** Concurrent clock-ins for the same employee are still tested, as a correctness test in `test-skill`, not as a performance test.
- **Not doing / limitations:** No load tests, benchmarks or capacity numbers. This gap goes in the production chapter.
