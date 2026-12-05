# Data Model

Status: **built** in milestone 3, with login added in milestone 5. The migrations (`src/TimeClock.Infrastructure/Persistence/Migrations`: `InitialSchema`, then `AddLogin`) create exactly this, and the app applies them at startup (D-044).

## Entities

```mermaid
erDiagram
    Company ||--o{ Employee : employs
    Employee ||--o{ Shift : works
    Shift ||--o{ ShiftAuditEntry : "history of"

    Company {
        int Id PK
        string Name
        string TimeZone "IANA name, e.g. Europe/Zurich; fixed at creation (D-046)"
        datetime2 CreatedAtUtc "server clock"
    }
    Employee {
        int Id PK
        int CompanyId FK
        string Email "lower-case, unique across all companies"
        string FullName
        string Role "Employee | CompanyAdmin"
        bool IsActive
        string PasswordHash "nullable, PBKDF2 (PasswordHasher); null means no login"
    }
    Shift {
        int Id PK
        int CompanyId FK
        int EmployeeId FK
        datetime2 ClockInUtc "UTC instant, from the external API"
        string ClockInSource "time provider id"
        datetime2 ClockOutUtc "nullable"
        string ClockOutSource "nullable"
        rowversion RowVersion
    }
    ShiftAuditEntry {
        int Id PK
        int CompanyId FK
        int ShiftId FK
        string Action "ClockIn | ClockOut | Corrected"
        int ActorEmployeeId FK
        string Before "json, null for a clock-in"
        string After "json, with the provider's raw answer for a clock action"
        datetime2 AtUtc "server clock"
    }
```

Keys are `int` identity (D-049). Every `DateTime` is stored as `datetime2` and read back as UTC (D-017). Deletes are `Restrict` everywhere: shifts are never hard-deleted.

### Audit entry JSON

Written by the clock service in milestone 4, in the same transaction as the shift change. `Before` and `After` hold the shift's state; a clock action's `After` adds the provider and its raw answer (D-048), without the caller's IP. A clock-out entry:

```json
// Before
{"clockInUtc":"2026-12-07T07:02:11Z","clockInSource":"time.now","clockOutUtc":null,"clockOutSource":null}
// After
{"clockInUtc":"2026-12-07T07:02:11Z","clockInSource":"time.now","clockOutUtc":"2026-12-07T15:31:40.120481Z","clockOutSource":"time.now",
 "provider":"time.now","providerAnswer":{"abbreviation":"CET","datetime":"2026-12-07T16:31:40.120481+01:00","timezone":"Europe/Zurich","utc_datetime":"2026-12-07T15:31:40.120481Z","...":"..."}}
```

A clock-in has `Before = null`. `AtUtc` is when the entry was written, from the server clock (D-045); the record times are the ones inside the JSON, from the provider.

A correction (D-065) has `Action = Corrected`, the admin as `ActorEmployeeId`, and an `After` with the stated time, `"clockOutSource":"correction"` and the admin's `"reason"`, with no provider answer.

## Constraints & indexes

| Table | Constraint / Index | Purpose |
|-------|--------------------|---------|
| Employee | Unique `Email` | One address, one employee, in any company, so login can find the employee by email alone (D-058); stored lower-case, so case can't dodge it. One person can't belong to two companies |
| Shift | Filtered unique `(EmployeeId) WHERE ClockOutUtc IS NULL` | At most one open shift per employee, enforced by the database under concurrency |
| Shift | Check `ClockOutUtc IS NULL OR ClockOutUtc > ClockInUtc` | No zero or negative shifts |
| Shift | Index `(CompanyId, EmployeeId, ClockInUtc)` | Shift history and payroll queries |
| Shift | `rowversion` | Optimistic concurrency: a stale update is a conflict, not a lost write (D-019) |
| ShiftAuditEntry | Index `(ShiftId)` | A shift's history |
| All tables | `CompanyId` (or `Id` for `Company`) + EF global query filter on the current tenant | Tenant isolation for reads, updates and deletes (D-042, D-043) |

The `Schema` and `TenantIsolation` integration tests prove the unique indexes, the check constraint, `rowversion` and the filters on a real SQL Server. The two non-unique indexes (payroll, `ShiftId`) are for performance and aren't tested (D-001).

## Data rules

- **Clock timestamps come only from the external time API** (`ClockInUtc`, `ClockOutUtc`). The server and client clocks are never used for these fields, and they have no SQL default. Code review checks it (D-031). The one exception is an admin's correction of a forgotten clock-out, recorded with `ClockOutSource = "correction"` and a `Corrected` audit entry (D-065).
- **Other timestamps use the server clock:** `Company.CreatedAtUtc` and `ShiftAuditEntry.AtUtc` (D-045). An audit entry's time can differ from the shift's provider time by the length of the request; the shift row is the payroll record.
- **Provenance:** each shift stores which provider gave each time (`ClockInSource`, `ClockOutSource`); the provider's raw answer, without the caller's IP, is kept in the audit entry's `After` JSON (D-048).
- Shifts are **not hard-deleted**. Every change to a shift writes an audit entry (D-019).
- A company's time zone is set at creation and can't be changed (D-046).
- Swiss labour law (ArGV 1, Art. 73) requires working-time records to be kept for **5 years**. This is documented as a retention requirement.
- Personal data is subject to the Swiss revised FADP (nDSG). Hosting region and data-residency concerns are noted for the production chapter.
- **Known limitations (D-043):** the query filters don't block an insert with another company's `CompanyId`; the code sets it from `ITenantContext`. The foreign keys are on single ids, so the schema also accepts a shift pointing at another company's employee, or an audit entry pointing at another company's shift. A write check, row-level security and composite foreign keys come after the MVP.

## Edge cases the model must support

- Clock in while a shift is already open, or clock out with no open shift.
- Two concurrent clock-in requests (double click, two devices).
- Shift crossing midnight or a DST change (last Sunday of March / October).
- A shift in a month's payroll (D-069). It belongs to the month of its clock-in, in the company's zone: 00:30 on 1 November in Zurich is November, though its UTC instant is in October, and a night shift that starts on the last evening counts entirely in that month, never split at midnight. A month's total adds the closed shifts' durations, from the UTC instants, so a month with a DST change totals the real hours; an open shift is listed but not counted.
- Forgotten clock-out (a shift open longer than 12 hours). It's flagged for the company admin (`CompanyAdmin`) with `isOverdue` (D-014), listed by `GET /api/admin/shifts/overdue`, and closed by the admin at a stated time with a reason (D-065).
- External time API down, slow, or returning an unexpected value. One retry, then the action is rejected (D-012, D-037).
- Employee deactivated while a shift is open. They get `403` on every shift endpoint, so the shift stays open and is flagged as overdue (D-052) until the admin closes it with a correction (D-065). If the admin reactivates them first (D-071), they can clock out themselves, which records the shift as ending at the provider's current time; the UI warns and asks before clocking out an overdue shift, since a closed shift is never edited.
