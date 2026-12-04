---
name: test
description: Run the backend and frontend test suites, summarize failures with their likely cause, and report any required test category that is missing. Use before every commit and when closing a milestone.
argument-hint: "[optional: a test project or filter]"
---

# Test

Run the tests and report the results. Don't change any code. Fixing is a separate step that the user decides on.

## Steps

1. **Find the tests.**
   - Backend: test projects matching `**/*Tests*.csproj`.
   - Frontend: a `test` script in `web/package.json`.
   - If none exist, say **"No test projects found"**, list all the required categories as missing, and stop.
2. **Check the environment.** Integration tests start their own SQL Server through Testcontainers (D-032), so they need Docker, not a running SQL Server. Run `docker info`; if it fails, report an **environment problem** (Docker isn't running), not test failures.
3. **Run them.**
   - Backend: `dotnet test --nologo`. If `$ARGUMENTS` names a category, filter with `--filter-trait "Category=<name>"`; for a project, use `--project <path>`. The runner is Microsoft.Testing.Platform, so VSTest's `--filter` doesn't work.
   - Frontend: `npm test` in `web/`, in non-watch mode.
4. **Check the required categories.** The list is in [documentation/TESTING.md](../../../documentation/TESTING.md), "Required categories" (D-020). Each must have at least one test, marked with `[Trait("Category", "<name>")]`.

## Output

```
## Test results

**Backend:** <passed>/<total> passed, <failed> failed, <skipped> skipped
**Frontend:** <same, or "no frontend tests">

**Failures:**
- `<test name>` (<file>:<line>): <one-line likely cause>

**Required categories:**
| Category | Tests | Status |
|----------|-------|--------|

**Verdict:** ready to commit | not ready (<reason>)
```
