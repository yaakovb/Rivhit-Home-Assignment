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
   - If none exist, say **"No test projects found"**, list all the required categories (below) as missing, and stop.
2. **Check the environment.** Integration tests start their own SQL Server through Testcontainers (D-032), so they need Docker, not a running SQL Server. Run `docker info`; if it fails, report an **environment problem** (Docker isn't running), not test failures.
3. **Run them.**
   - Backend: `dotnet test --nologo`. If `$ARGUMENTS` names a category, filter with `--filter-trait "Category=<name>"`; for a project, use `--project <path>`. The runner is Microsoft.Testing.Platform, so VSTest's `--filter` doesn't work.
   - Frontend: `npm test` in `web/`, in non-watch mode.
4. **Check the required categories.** Each must have at least one test, marked with `[Trait("Category", "<name>")]`:
   | Category | What it proves |
   |----------|----------------|
   | `TenantIsolation` | Company A can't read, update or delete company B's data (blocking a cross-tenant insert comes after the MVP, D-043) |
   | `TimeSourceFailure` | Rejection when the provider fails; failover between configured providers (proven with stubs); slow or invalid responses |
   | `Dst` | A shift that crosses a DST change has the correct duration |
   | `DoubleClock` | Clocking in twice or out twice returns `409` |
   | `Concurrency` | Concurrent clock requests can't create two open shifts |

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
