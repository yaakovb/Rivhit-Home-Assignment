# Claude Code Skills — Planned

A short list of project skills to create in `.claude/skills/`. Each one covers a repeated workflow in this assignment. **Not created yet.**

| # | Skill | What it does | Why we need it |
|---|-------|--------------|----------------|
| 1 | `run-local` | Starts SQL Server (Docker), applies migrations and seed data, runs the API and the React dev server, then checks `/health` | Covers the README "run locally" path. Used constantly, and we demo it in the interview |
| 2 | `ef-migration` | Adds an EF Core migration with a given name, reviews the generated SQL, applies it, and checks that tenant filters and indexes still hold | Schema changes are frequent and easy to get subtly wrong |
| 3 | `test` | Runs unit and integration tests (including DST, concurrency and time-API-failure cases) and summarizes failures | Gives a quick, consistent check before every commit |
| 4 | `plan` | Writes a milestone work plan to `plans/NN-name.md` (goal, steps, risks, done-criteria) before coding | Work plans are a required deliverable |
| 5 | `decision` | Appends an entry to `DECISIONS.md` in a fixed format (context, options, choice, consequences), plus edge cases and Claude-correction notes | Keeps DECISIONS.md current as we go instead of written from memory at the end |
