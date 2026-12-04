---
paths:
  - "**/*.cs"
  - "**/appsettings*.json"
  - "**/docker-compose*.y*ml"
  - "**/launchSettings.json"
  - "**/.env.example"
---

# Security standards

Rules for every change to backend code and configuration. If a task would break one of these, stop and ask the user instead of working around it.

## Tenant isolation

- Take the tenant (`CompanyId`) **only** from the authenticated identity. Never from the request body, route or query string.
- Every tenant-owned entity has an EF Core global query filter on `CompanyId`.
- An integration test must prove that company A can't read, update or delete company B's data. Blocking a cross-tenant insert is deferred to a version after the MVP (D-043).

## Authorization

- Check authorization on the server for every endpoint. The UI hiding a button is not a check.
- Follow the role model in `documentation/ARCHITECTURE.md`. Roles are defined there, not here. A user can only act within their own role and their own company.

## Integrity

- Shifts are never hard-deleted. Payroll data must stay traceable.
- Every change to a shift, including clock-out, writes a `ShiftAuditEntry` (see `documentation/DATA.md`).

## Secrets

- Secrets go in .NET user-secrets (development) or environment variables. Never in `appsettings*.json` or anywhere in the repo.
- The SQL Server SA password in `docker-compose*.yml` must be read from the git-ignored `.env`. `.env.example` must hold placeholder values only, and `launchSettings.json` must hold no connection string with a password.
- `.gitignore` already covers the usual secret files. Don't weaken it.

## Input

- Validate every request DTO.
- Data access through EF Core or parameterized queries only. Never build SQL from strings.

## Attack surface

- Rate-limit the clock endpoints.
- Use a strict CORS allow-list, never `AllowAnyOrigin` with credentials.
- Enforce HTTPS.
- Keep personal data (names, emails) and tokens out of logs and error responses.
